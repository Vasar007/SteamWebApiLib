using System;
using System.Globalization;
using Newtonsoft.Json;
using SteamWebApiLib.Models.AppDetails;

namespace SteamWebApiLib.Models.Common
{
    // Steam sends integer cents, sometimes as a string.
    public class SteamPriceStringConverter : JsonConverter
    {
        private const string InvalidPrice = "A Steam price must be a nonnegative integer in cents.";

        public override bool CanRead => true;

        public override bool CanWrite => true;


        public SteamPriceStringConverter()
        {
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue,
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

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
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

        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(double) || objectType == typeof(double?);
        }
    }

    // Converts a string to a ControllerSupport enum
    public class ControllerSupportConverter : JsonConverter
    {
        public override bool CanRead => true;

        public override bool CanConvert(Type t) =>
            t == typeof(ControllerSupport) || t == typeof(ControllerSupport?);


        public ControllerSupportConverter()
        {
        }

        public override object ReadJson(JsonReader reader, Type t, object existingValue,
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

        public override void WriteJson(JsonWriter writer, object untypedValue,
            JsonSerializer serializer)
        {
            throw new NotImplementedException();
        }
    }

    // Converts an epoch string to a datetime object
    public class EpochToDateTimeConverter : JsonConverter
    {
        public override bool CanRead => true;


        public EpochToDateTimeConverter()
        {
        }

        public override object ReadJson(JsonReader reader, Type t, object existingValue,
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

        public override bool CanConvert(Type objectType)
        {
            throw new NotImplementedException();
        }

        public override void WriteJson(JsonWriter writer, object untypedValue,
            JsonSerializer serializer)
        {
            throw new NotImplementedException();
        }
    }

    // Returns a Requirements object if the provided data is valid, otherwise returns null
    public class RequirementsConverter : JsonConverter
    {
        public override bool CanRead => true;

        public override bool CanWrite => false;


        public RequirementsConverter()
        {
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue,
            JsonSerializer serializer)
        {
            if (reader.TokenType != JsonToken.StartObject) return null;
            return serializer.Deserialize<Requirements>(reader);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            throw new NotImplementedException();
        }

        public override bool CanConvert(Type objectType)
        {
            throw new NotImplementedException();
        }
    }

}
