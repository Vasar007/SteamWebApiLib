using System.Collections.Generic;
using Newtonsoft.Json;
using SteamWebApiLib.Exceptions;

namespace SteamWebApiLib
{
    /// <summary>
    /// Enumerates the fields of one JSON object and rejects duplicates.
    /// The catalog reads one object for each app, so the enumerator is a struct and does not allocate.
    /// </summary>
    internal struct JsonObjectFields
    {
        private const string InvalidObject = "Steam returned an invalid response object.";

        private readonly JsonReader _reader;
        private readonly HashSet<string> _names;

        public string Current { get; private set; }

        private JsonObjectFields(JsonReader reader, HashSet<string> names)
        {
            _reader = reader;
            _names = names;
            Current = string.Empty;
        }

        /// <summary>
        /// Starts at the current object. Callers can reuse the set after they finish the previous object.
        /// </summary>
        internal static JsonObjectFields Read(JsonReader reader, HashSet<string> names)
        {
            if (reader.TokenType != JsonToken.StartObject) throw new SteamApiBadRequestException(InvalidObject);
            names.Clear();
            return new JsonObjectFields(reader, names);
        }

        public readonly JsonObjectFields GetEnumerator() => this;

        public bool MoveNext()
        {
            // Skip a value that the caller did not read.
            if (_names.Count > 0) _reader.Skip();
            if (_reader.Read() && _reader.TokenType == JsonToken.EndObject) return false;

            if (_reader.TokenType != JsonToken.PropertyName || _reader.Value is not string name ||
                !_names.Add(name) || !_reader.Read())
            {
                throw new SteamApiBadRequestException(InvalidObject);
            }
            Current = name;
            return true;
        }
    }
}
