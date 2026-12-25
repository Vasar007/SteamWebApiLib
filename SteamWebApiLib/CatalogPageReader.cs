using System.Collections.Generic;
using System.Threading;
using Newtonsoft.Json;
using SteamWebApiLib.Exceptions;
using SteamWebApiLib.Models.BriefInfo;

namespace SteamWebApiLib
{
    internal static class CatalogPageReader
    {
        private const string InvalidPage = "Steam returned an incomplete catalog page.";

        private static readonly DefaultJsonNameTable FieldNames = CreateFieldNames();

        internal static int Read(JsonTextReader reader, List<SteamAppBriefInfo> apps, int cursor, CancellationToken token)
        {
            reader.PropertyNameTable = FieldNames;
            try
            {
                int? next = null;
                reader.Read();
                foreach (var field in JsonObjectFields.Read(reader, new HashSet<string>()))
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

        private static int ReadResponse(JsonReader reader, List<SteamAppBriefInfo> apps, int cursor,
            CancellationToken token)
        {
            var start = apps.Count;
            var more = false;
            var last = 0;
            foreach (var field in JsonObjectFields.Read(reader, new HashSet<string>()))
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
                            foreach (var property in JsonObjectFields.Read(reader, names))
                            {
                                if (property == "appid") app.AppId = ReadId(reader);
                                if (property == "name" && reader.TokenType == JsonToken.String)
                                {
                                    app.Name = reader.Value as string;
                                }
                            }
                            // Steam sends the apps in the order of their IDs.
                            // https://partner.steamgames.com/doc/webapi/IStoreService#GetAppList
                            if (app.AppId <= cursor || app.Name == null) throw new SteamApiBadRequestException(InvalidPage);
                            apps.Add(app);
                            cursor = app.AppId;
                        }
                        if (reader.TokenType != JsonToken.EndArray) throw new SteamApiBadRequestException(InvalidPage);
                        break;
                    case "have_more_results":
                        if (reader.TokenType != JsonToken.Boolean || reader.Value is not bool hasMore)
                        {
                            throw new SteamApiBadRequestException(InvalidPage);
                        }
                        more = hasMore;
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

        private static DefaultJsonNameTable CreateFieldNames()
        {
            // Every app repeats these names, so the reader reuses one string for each.
            var names = new DefaultJsonNameTable();
            foreach (var name in new[] { "appid", "name", "last_modified", "price_change_number" })
            {
                names.Add(name);
            }
            return names;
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
