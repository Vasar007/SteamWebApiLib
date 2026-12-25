using System;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using SteamWebApiLib.Models.Common;

namespace SteamWebApiLib.Models.AppDetails
{
    /// <summary>
    /// Store details for one Steam app. The available fields depend on the app type and region.
    /// </summary>
    public class SteamApp : IEquatable<SteamApp>
    {
        private static readonly JsonSerializerSettings SerializerSettings = new JsonSerializerSettings
        {
            MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
            DateParseHandling = DateParseHandling.None,
            Converters =
            {
                new IsoDateTimeConverter { DateTimeStyles = DateTimeStyles.AssumeUniversal },
            },
        };

        /// <summary>
        /// The store type, such as game or DLC.
        /// </summary>
        [JsonProperty("type")]
        public string? Type { get; set; }

        /// <summary>
        /// The display name of the app.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }

        /// <summary>
        /// The app ID on Steam.
        /// </summary>
        [JsonProperty("steam_appid")]
        public int SteamAppId { get; set; }

        /// <summary>
        /// The age limit from the store. Zero means that Steam gives no numeric limit.
        /// </summary>
        [JsonProperty("required_age")]
        public int RequiredAge { get; set; }

        /// <summary>
        /// Whether the app is free.
        /// </summary>
        [JsonProperty("is_free")]
        public bool IsFree { get; set; }

        /// <summary>
        /// The full store description, which can contain HTML.
        /// </summary>
        [JsonProperty("detailed_description")]
        public string? DetailedDescription { get; set; }

        /// <summary>
        /// The contents of the About section.
        /// </summary>
        [JsonProperty("about_the_game")]
        public string? AboutTheGame { get; set; }

        /// <summary>
        /// The summary on the store page.
        /// </summary>
        [JsonProperty("short_description")]
        public string? ShortDescription { get; set; }

        /// <summary>
        /// The localized language list, which can contain HTML.
        /// </summary>
        [JsonProperty("supported_languages")]
        public string? SupportedLanguages { get; set; }

        /// <summary>
        /// The header image URL.
        /// </summary>
        [JsonProperty("header_image")]
        public string? HeaderImage { get; set; }

        [JsonProperty("capsule_image")]
        internal string? CapsuleImageInternal { get; set; }

        /// <summary>
        /// The URL of the wide image for lists, or null if Steam sent no valid address.
        /// </summary>
        [JsonIgnore]
        public Uri? CapsuleImage
        {
            get => WebLink.Parse(CapsuleImageInternal);
            set => CapsuleImageInternal = value?.OriginalString;
        }

        [JsonProperty("capsule_imagev5")]
        internal string? CapsuleImageV5Internal { get; set; }

        /// <summary>
        /// The URL of the small image for lists, or null if Steam sent no valid address.
        /// </summary>
        [JsonIgnore]
        public Uri? CapsuleImageV5
        {
            get => WebLink.Parse(CapsuleImageV5Internal);
            set => CapsuleImageV5Internal = value?.OriginalString;
        }

        /// <summary>
        /// The app's website.
        /// </summary>
        [JsonProperty("website")]
        public string? Website { get; set; }

        /// <summary>
        /// System requirements for Windows.
        /// </summary>
        [JsonProperty("pc_requirements", NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(RequirementsConverter))]
        public Requirements? PcRequirements { get; set; }

        /// <summary>
        /// System requirements for macOS.
        /// </summary>
        [JsonProperty("mac_requirements", NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(RequirementsConverter))]
        public Requirements? MacRequirements { get; set; }

        /// <summary>
        /// System requirements for Linux.
        /// </summary>
        [JsonProperty("linux_requirements", NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(RequirementsConverter))]
        public Requirements? LinuxRequirements { get; set; }

        /// <summary>
        /// The legal notice on the store page.
        /// </summary>
        [JsonProperty("legal_notice")]
        public string? LegalNotice { get; set; }

        /// <summary>
        /// The names of the developers.
        /// </summary>
        [JsonProperty("developers")]
        public string[]? Developers { get; set; }

        /// <summary>
        /// The names of the publishers.
        /// </summary>
        [JsonProperty("publishers")]
        public string[]? Publishers { get; set; }

        /// <summary>
        /// Regional price details for the app.
        /// </summary>
        [JsonProperty("price_overview")]
        public PriceOverview? PriceOverview { get; set; }

        /// <summary>
        /// IDs of packages available for this app.
        /// </summary>
        [JsonProperty("packages")]
        public long[]? Packages { get; set; }

        /// <summary>
        /// The purchase options grouped by the store.
        /// </summary>
        [JsonProperty("package_groups")]
        public PackageGroup[]? PackageGroups { get; set; }

        /// <summary>
        /// The platforms listed on the store page.
        /// </summary>
        [JsonProperty("platforms")]
        public Platforms? Platforms { get; set; }

        /// <summary>
        /// The store categories for this app.
        /// </summary>
        [JsonProperty("categories")]
        public Category[]? Categories { get; set; }

        /// <summary>
        /// The genres for this app.
        /// </summary>
        [JsonProperty("genres")]
        public Genre[]? Genres { get; set; }

        /// <summary>
        /// The screenshots on the store page.
        /// </summary>
        [JsonProperty("screenshots")]
        public Screenshot[]? Screenshots { get; set; }

        /// <summary>
        /// Videos on the store page.
        /// </summary>
        [JsonProperty("movies")]
        public Movie[]? Movies { get; set; }

        /// <summary>
        /// The number of recommendations from Steam.
        /// </summary>
        [JsonProperty("recommendations")]
        public Recommendations? Recommendations { get; set; }

        /// <summary>
        /// Achievement details for the app.
        /// </summary>
        [JsonProperty("achievements")]
        public Achievements? Achievements { get; set; }

        /// <summary>
        /// The release status and date text.
        /// </summary>
        [JsonProperty("release_date")]
        public ReleaseDate? ReleaseDate { get; set; }

        /// <summary>
        /// Contact details for product support.
        /// </summary>
        [JsonProperty("support_info")]
        public SupportInfo? SupportInfo { get; set; }

        /// <summary>
        /// The URL of the store background image.
        /// </summary>
        [JsonProperty("background")]
        public string? Background { get; set; }

        [JsonProperty("background_raw")]
        internal string? BackgroundRawInternal { get; set; }

        /// <summary>
        /// The URL of the original background image, or null if Steam sent no valid address.
        /// </summary>
        [JsonIgnore]
        public Uri? BackgroundRaw
        {
            get => WebLink.Parse(BackgroundRawInternal);
            set => BackgroundRawInternal = value?.OriginalString;
        }

        /// <summary>
        /// The Metacritic score, or null if the store shows none.
        /// </summary>
        [JsonProperty("metacritic")]
        public Metacritic? Metacritic { get; set; }

        /// <summary>
        /// The mature content of the app.
        /// </summary>
        [JsonProperty("content_descriptors")]
        public ContentDescriptors? ContentDescriptors { get; set; }

        /// <summary>
        /// The game that a DLC, a demo or a soundtrack belongs to.
        /// </summary>
        [JsonProperty("fullgame")]
        public FullGame? FullGame { get; set; }

        /// <summary>
        /// The level of controller support.
        /// </summary>
        [JsonProperty("controller_support", NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(ControllerSupportConverter))]
        public ControllerSupport? ControllerSupport { get; set; }

        /// <summary>
        /// The app IDs of downloadable content.
        /// </summary>
        [JsonProperty("dlc")]
        public int[]? DLC { get; set; }

        /// <summary>
        /// Review text on the store page.
        /// </summary>
        [JsonProperty("reviews")]
        public string? Reviews { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="SteamApp"/>.
        /// </summary>
        public SteamApp()
        {
        }

        /// <summary>
        /// Reads app details from a JSON object. A JSON null value returns null.
        /// </summary>
        public static SteamApp? FromJson(string json)
        {
            return JsonConvert.DeserializeObject<SteamApp>(json, SerializerSettings);
        }

        #region IEquatable<SteamApp> Implementation

        /// <summary>
        /// Compares the Steam app ID and the app type.
        /// </summary>
        public bool Equals(SteamApp? other)
        {
            if (other is null) return false;

            if (SteamAppId == other.SteamAppId && Type == other.Type) return true;

            return false;
        }

        #endregion

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override bool Equals(Object? obj)
        {
            if (obj is null) return false;

            if (!(obj is SteamApp personObj)) return false;

            return Equals(personObj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(SteamAppId, Type);

        /// <inheritdoc/>
        public override string? ToString() => Name ?? string.Empty;

        #endregion
    }
}
