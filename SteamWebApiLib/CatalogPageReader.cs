using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using SteamWebApiLib.Exceptions;
using SteamWebApiLib.Models.BriefInfo;

namespace SteamWebApiLib
{
    internal static class CatalogPageReader
    {
        private const string InvalidPage = "Steam returned an incomplete catalog page.";

        internal static int Read(Stream stream, string charset, List<SteamAppBriefInfo> apps, int cursor,
            CancellationToken token)
        {
            Encoding encoding;
            try
            {
                encoding = string.IsNullOrEmpty(charset) ? Encoding.UTF8 : Encoding.GetEncoding(charset.Trim('"'));
            }
            catch (System.ArgumentException)
            {
                throw new SteamApiBadRequestException(InvalidPage);
            }

            using (var input = new StreamReader(stream, encoding))
            using (var reader = new JsonTextReader(input) { DateParseHandling = DateParseHandling.None })
            {
                try
                {
                    int? next = null;
                    reader.Read();
                    foreach (var field in Fields(reader, new HashSet<string>()))
                    {
                        if (field == "error") throw new SteamApiBadRequestException(InvalidPage);
                        if (field == "response") next = ReadResponse(reader, apps, cursor, token);
                    }
                    if (!next.HasValue || reader.Read()) throw new SteamApiBadRequestException(InvalidPage);
                    return next.Value;
                }
                catch (JsonException)
                {
                    throw new SteamApiBadRequestException(InvalidPage);
                }
            }
        }

        private static int ReadResponse(JsonReader reader, List<SteamAppBriefInfo> apps, int cursor,
            CancellationToken token)
        {
            var start = apps.Count;
            var more = false;
            var last = 0;
            foreach (var field in Fields(reader, new HashSet<string>()))
            {
                switch (field)
                {
                    case "apps":
                        if (reader.TokenType != JsonToken.StartArray) throw new SteamApiBadRequestException(InvalidPage);
                        var names = new HashSet<string>();
                        while (reader.Read() && reader.TokenType != JsonToken.EndArray)
                        {
                            token.ThrowIfCancellationRequested();
                            var app = new SteamAppBriefInfo();
                            foreach (var property in Fields(reader, names))
                            {
                                if (property == "appid") app.AppId = ReadId(reader);
                                if (property == "name" && reader.TokenType == JsonToken.String)
                                {
                                    app.Name = (string)reader.Value;
                                }
                            }
                            if (app.AppId <= cursor || app.Name == null) throw new SteamApiBadRequestException(InvalidPage);
                            apps.Add(app);
                            cursor = app.AppId;
                        }
                        if (reader.TokenType != JsonToken.EndArray) throw new SteamApiBadRequestException(InvalidPage);
                        break;
                    case "have_more_results":
                        if (reader.TokenType != JsonToken.Boolean) throw new SteamApiBadRequestException(InvalidPage);
                        more = (bool)reader.Value;
                        break;
                    case "last_appid":
                        last = ReadId(reader);
                        break;
                    case "error":
                        throw new SteamApiBadRequestException(InvalidPage);
                }
            }

            if (apps.Count == start || (more && last != cursor))
            {
                throw new SteamApiBadRequestException(InvalidPage);
            }
            return more ? cursor : 0;
        }

        // Reuse the set for successive apps while rejecting duplicate fields within each object.
        private static IEnumerable<string> Fields(JsonReader reader, HashSet<string> names)
        {
            if (reader.TokenType != JsonToken.StartObject) throw new SteamApiBadRequestException(InvalidPage);
            names.Clear();
            while (reader.Read() && reader.TokenType != JsonToken.EndObject)
            {
                var name = reader.Value as string;
                if (reader.TokenType != JsonToken.PropertyName || !names.Add(name) || !reader.Read())
                {
                    throw new SteamApiBadRequestException(InvalidPage);
                }
                yield return name;
                reader.Skip();
            }
            if (reader.TokenType != JsonToken.EndObject) throw new SteamApiBadRequestException(InvalidPage);
        }

        private static int ReadId(JsonReader reader)
        {
            if (reader.TokenType == JsonToken.Integer && reader.Value is long id && id >= 0 && id <= int.MaxValue)
            {
                return (int)id;
            }
            throw new SteamApiBadRequestException("Steam returned an invalid catalog app ID.");
        }
    }
}
