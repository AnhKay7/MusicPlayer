using System.Globalization;
using System.Text;

namespace MusicPlayer.Helper
{
    public static class TextHelper
    {
        public static string NormalizeTextForSearch(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            string s = input.ToLowerInvariant()
                            .Replace('đ', 'd')
                            .Normalize(NormalizationForm.FormD);

            var sb = new StringBuilder(s.Length);
            
            foreach (char c in s)
            {
                UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(c);

                if (category == UnicodeCategory.NonSpacingMark)
                    continue;

                sb.Append(c);
            }

            return sb.ToString();
        }
    }
}
