using System.Globalization;
using System.Text;

namespace CompanyPortal.Domain.Text;

public static class TextNormalizer
{
    public static string RemoveAccents(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var letters = value
            .Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray();

        return new string(letters).Normalize(NormalizationForm.FormC);
    }
}
