using System.Collections.Generic;
using Newtonsoft.Json;
using SteamWebApiLib.Exceptions;

namespace SteamWebApiLib
{
    internal static class JsonObjectFields
    {
        private const string InvalidObject = "Steam returned an invalid response object.";

        // Reuse the set for successive apps while rejecting duplicate fields within each object.
        internal static IEnumerable<string> Read(JsonReader reader, HashSet<string> names)
        {
            if (reader.TokenType != JsonToken.StartObject) throw new SteamApiBadRequestException(InvalidObject);
            names.Clear();
            while (reader.Read() && reader.TokenType != JsonToken.EndObject)
            {
                var name = reader.Value as string;
                if (reader.TokenType != JsonToken.PropertyName || name == null || !names.Add(name) || !reader.Read())
                {
                    throw new SteamApiBadRequestException(InvalidObject);
                }
                yield return name;
                reader.Skip();
            }
            if (reader.TokenType != JsonToken.EndObject) throw new SteamApiBadRequestException(InvalidObject);
        }
    }
}
