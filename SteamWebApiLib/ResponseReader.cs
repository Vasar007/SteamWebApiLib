using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using SteamWebApiLib.Exceptions;

namespace SteamWebApiLib
{
    /// <summary>
    /// Reads models directly from a response body. Global Json.NET settings of the host do not apply.
    /// </summary>
    internal static class ResponseReader
    {
        internal static JsonTextReader Open(Stream stream, string? charset)
        {
            Encoding encoding;
            try
            {
                encoding = string.IsNullOrEmpty(charset) ? Encoding.UTF8 : Encoding.GetEncoding(charset.Trim('"'));
            }
            catch (Exception error) when (error is ArgumentException or NotSupportedException)
            {
                throw new SteamApiBadRequestException("Steam returned an unknown character set.");
            }

            // Keep text that looks like a date unchanged.
            return new JsonTextReader(new StreamReader(stream, encoding)) { DateParseHandling = DateParseHandling.None };
        }

        /// <summary>
        /// Reads a featured store page, or null if Steam reports a failure. The public model has no status.
        /// </summary>
        internal static T? ReadStorePage<T>(JsonReader reader) where T : class, new()
        {
            var serializer = CreateSerializer();
            var properties = ((JsonObjectContract)serializer.ContractResolver.ResolveContract(typeof(T))).Properties;
            var page = new T();
            var success = false;
            reader.Read();
            foreach (var field in JsonObjectFields.Read(reader, new HashSet<string>()))
            {
                if (field == "status")
                {
                    success = Convert.ToString(reader.Value, CultureInfo.InvariantCulture) == "1";
                    if (!success) return null;
                }
                else if (properties.GetClosestMatchProperty(field) is { ValueProvider: { } value } property)
                {
                    value.SetValue(page, serializer.Deserialize(reader, property.PropertyType));
                }
            }
            ReadToEnd(reader);
            return success ? page : null;
        }

        internal static T? ReadField<T>(JsonReader reader, string name) where T : class
        {
            T? value = null;
            reader.Read();
            foreach (var field in JsonObjectFields.Read(reader, new HashSet<string>()))
            {
                if (field == name) value = Deserialize<T>(reader);
            }
            ReadToEnd(reader);
            return value;
        }

        internal static T ReadDetails<T>(JsonReader reader, int id) where T : class
        {
            const string invalid = "Steam did not return details for the requested ID.";
            var key = id.ToString(CultureInfo.InvariantCulture);
            T? data = null;
            var success = false;
            reader.Read();
            foreach (var entry in JsonObjectFields.Read(reader, new HashSet<string>()))
            {
                if (entry != key) continue;

                foreach (var field in JsonObjectFields.Read(reader, new HashSet<string>()))
                {
                    if (field == "success")
                    {
                        success = reader.TokenType == JsonToken.Boolean && reader.Value is true;
                        if (!success) throw new SteamApiBadRequestException(invalid);
                    }
                    else if (field == "data")
                    {
                        data = Deserialize<T>(reader);
                    }
                }
            }
            ReadToEnd(reader);
            return success && data != null ? data : throw new SteamApiBadRequestException(invalid);
        }

        private static T? Deserialize<T>(JsonReader reader) where T : class
        {
            return reader.TokenType == JsonToken.StartObject ? CreateSerializer().Deserialize<T>(reader) : null;
        }

        private static JsonSerializer CreateSerializer()
        {
            return new JsonSerializer
            {
                ContractResolver = ResponseContractResolver.Instance,
                // The last value of a repeated field replaces the earlier one instead of a merge.
                ObjectCreationHandling = ObjectCreationHandling.Replace,
            };
        }

        /// <summary>
        /// The reader itself throws an exception for any content after the response object.
        /// </summary>
        private static void ReadToEnd(JsonReader reader)
        {
            while (reader.Read())
            {
            }
        }
    }
}
