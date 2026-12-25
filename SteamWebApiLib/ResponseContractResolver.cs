using System;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.Reviews;

namespace SteamWebApiLib
{
    /// <summary>
    /// Keeps one odd number from failing a whole Steam response. The JSON contract of the public models stays as it is.
    /// </summary>
    internal sealed class ResponseContractResolver : DefaultContractResolver
    {
        internal const int MissingCount = -1;

        internal static readonly ResponseContractResolver Instance = new();

        private ResponseContractResolver()
        {
        }

        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            var property = base.CreateProperty(member, memberSerialization);
            if (member.DeclaringType == typeof(SteamApp) && member.Name == nameof(SteamApp.RequiredAge))
            {
                property.Converter = new NumberConverter(ReadAge);
            }
            if (member.DeclaringType == typeof(Review) &&
                member.Name is nameof(Review.VotesUp) or nameof(Review.VotesFunny) or nameof(Review.CommentCount))
            {
                property.Converter = new NumberConverter(ReadCounter);
            }
            if (member.DeclaringType == typeof(ReviewQuerySummary) && member.Name == nameof(ReviewQuerySummary.NumReviews))
            {
                // Without a marker, a missing count looks like the zero of the last page.
                property.DefaultValueHandling = DefaultValueHandling.Populate;
                property.DefaultValue = MissingCount;
            }
            return property;
        }

        private static int ReadAge(JsonReader reader, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return 0;
            if (reader.Value is not string text) return ReadInteger(reader, serializer);

            text = text.Trim();
            if (text.Length == 0) return 0;
            // Keep the number of a text such as "17+".
            var (digits, style) = text.EndsWith('+') ? (text[..^1], NumberStyles.None) : (text, NumberStyles.Integer);
            return int.TryParse(digits, style, CultureInfo.InvariantCulture, out var age)
                ? age
                : throw CreateError(reader);
        }

        private static int ReadCounter(JsonReader reader, JsonSerializer serializer)
        {
            // Steam documents uint32, but the model has Int32.
            // https://partner.steamgames.com/doc/webapi/IUserReviewsService#GetAppReviews
            return reader.Value is BigInteger or > (long)int.MaxValue ? 0 : ReadInteger(reader, serializer);
        }

        private static int ReadInteger(JsonReader reader, JsonSerializer serializer)
        {
            // The serializer alone turns true into 1 and 1.5 into 2.
            return reader.TokenType is JsonToken.Integer or JsonToken.String
                ? serializer.Deserialize<int>(reader)
                : throw CreateError(reader);
        }

        private static JsonSerializationException CreateError(JsonReader reader)
        {
            return new JsonSerializationException($"Steam did not send a whole number at '{reader.Path}'.");
        }

        private sealed class NumberConverter(Func<JsonReader, JsonSerializer, int> read) : JsonConverter<int>
        {
            public override bool CanWrite => false;

            public override int ReadJson(JsonReader reader, Type objectType, int existingValue, bool hasExistingValue,
                JsonSerializer serializer)
            {
                return read(reader, serializer);
            }

            public override void WriteJson(JsonWriter writer, int value, JsonSerializer serializer)
            {
                throw new NotSupportedException();
            }
        }
    }
}
