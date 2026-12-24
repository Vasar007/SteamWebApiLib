using System;
using System.Globalization;
using Newtonsoft.Json;
using SteamWebApiLib.Models.AppDetails;

namespace SteamWebApiLib.Models.Common
{
    /// <summary>
    /// Converts integer cents or digit strings to currency units and writes integer cents.
    /// </summary>
    public class SteamPriceStringConverter : JsonConverter
    {
        private const string InvalidPrice = "A Steam price must be a nonnegative integer in cents.";

        /// <inheritdoc/>
        public override bool CanRead => true;

        /// <inheritdoc/>
        public override bool CanWrite => true;


        /// <summary>
        /// Creates a new instance of <see cref="SteamPriceStringConverter"/>.
        /// </summary>
        public SteamPriceStringConverter()
        {
        }

        /// <inheritdoc/>
        public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue,
            JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null && objectType == typeof(double?))
            {
                return null;
            }

            if (reader.TokenType == JsonToken.Integer && reader.Value is long cents && cents >= 0)
            {
                return cents / 100.0;
            }

            if (reader.TokenType == JsonToken.String || reader.TokenType == JsonToken.Integer)
            {
                var text = Convert.ToString(reader.Value, CultureInfo.InvariantCulture);
                if (long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out cents))
                {
                    return cents / 100.0;
                }
            }

            throw new JsonSerializationException(InvalidPrice);
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            var amount = (double)value;
            var cents = Math.Round(amount * 100);
            if (cents < 0 || cents >= long.MaxValue || cents / 100.0 != amount)
            {
                throw new JsonSerializationException(InvalidPrice);
            }

            writer.WriteValue((long)cents);
        }

        /// <inheritdoc/>
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(double) || objectType == typeof(double?);
        }
    }

    /// <summary>
    /// Reads and writes the controller support level as a Steam string.
    /// </summary>
    public class ControllerSupportConverter : JsonConverter
    {
        /// <inheritdoc/>
        public override bool CanRead => true;

        /// <inheritdoc/>
        public override bool CanConvert(Type t) =>
            t == typeof(ControllerSupport) || t == typeof(ControllerSupport?);


        /// <summary>
        /// Creates a new instance of <see cref="ControllerSupportConverter"/>.
        /// </summary>
        public ControllerSupportConverter()
        {
        }

        /// <inheritdoc/>
        public override object? ReadJson(JsonReader reader, Type t, object? existingValue,
            JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;
            var value = serializer.Deserialize<string>(reader);

            if (Enum.TryParse(value, true, out ControllerSupport convertedValue))
            {
                return convertedValue;
            }

            return null;
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, object? untypedValue,
            JsonSerializer serializer)
        {
            writer.WriteValue(untypedValue?.ToString()?.ToLowerInvariant());
        }
    }

    /// <summary>
    /// Converts Unix time in seconds to a UTC date and time and back.
    /// </summary>
    public class EpochToDateTimeConverter : JsonConverter
    {
        /// <inheritdoc/>
        public override bool CanRead => true;


        /// <summary>
        /// Creates a new instance of <see cref="EpochToDateTimeConverter"/>.
        /// </summary>
        public EpochToDateTimeConverter()
        {
        }

        /// <inheritdoc/>
        public override object? ReadJson(JsonReader reader, Type t, object? existingValue,
            JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;
            var value = serializer.Deserialize<string>(reader);

            if (long.TryParse(value, out long parsedValue))
            {
                return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(parsedValue);
            }

            return null;
        }

        /// <inheritdoc/>
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(DateTime) || objectType == typeof(DateTime?);
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, object? untypedValue,
            JsonSerializer serializer)
        {
            if (untypedValue is DateTime time)
            {
                writer.WriteValue(new DateTimeOffset(time).ToUnixTimeSeconds());
            }
            else
            {
                writer.WriteNull();
            }
        }
    }

    /// <summary>
    /// Reads system requirements from an object. Other JSON shapes return null.
    /// </summary>
    public class RequirementsConverter : JsonConverter
    {
        /// <inheritdoc/>
        public override bool CanRead => true;

        /// <inheritdoc/>
        public override bool CanWrite => false;


        /// <summary>
        /// Creates a new instance of <see cref="RequirementsConverter"/>.
        /// </summary>
        public RequirementsConverter()
        {
        }

        /// <inheritdoc/>
        public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue,
            JsonSerializer serializer)
        {
            if (reader.TokenType != JsonToken.StartObject)
            {
                // Steam sends an empty array for missing requirements.
                reader.Skip();
                return null;
            }

            // A call to Deserialize would choose this converter again if the serializer has it.
            var requirements = new Requirements();
            serializer.Populate(reader, requirements);
            return requirements;
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc/>
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(Requirements);
        }
    }

}
