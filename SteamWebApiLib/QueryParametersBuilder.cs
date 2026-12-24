using System.Globalization;
using System.Text;

namespace SteamWebApiLib
{
    internal sealed class QueryParametersBuilder
    {
        private readonly StringBuilder _stringBuilder = new StringBuilder();

        internal void AppendParameter(string name, long? value)
        {
            AppendParameter(name, value?.ToString(CultureInfo.InvariantCulture));
        }

        internal void AppendParameter(string name, string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;

            _stringBuilder.Append(_stringBuilder.Length == 0 ? '?' : '&');
            _stringBuilder.Append(name).Append('=').Append(System.Uri.EscapeDataString(value));
        }

        public override string ToString() => _stringBuilder.ToString();
    }
}
