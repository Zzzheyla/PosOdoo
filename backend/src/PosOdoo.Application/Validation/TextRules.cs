using System.Text.RegularExpressions;

namespace PosOdoo.Application.Validation;

/// <summary>
/// Reglas de texto compartidas (las mismas que aplica el frontend en src/validation/textRules.js),
/// al estilo de EmailFormat y HasRepeatedRun de NorthWind.
/// </summary>
public static partial class TextRules
{
    public const int EmailMaxLength = 50;
    public const int EmailLocalPartMaxLength = 30;
    public const int PasswordMaxLength = 50;
    public const int PersonNameMinLength = 3;
    public const int PersonNameMaxLength = 100;
    public const decimal MaxCashReceived = 100_000m;

    [GeneratedRegex(@"^[A-Za-z0-9]+([._-][A-Za-z0-9]+)*@[A-Za-z0-9]+([.-][A-Za-z0-9]+)*\.[A-Za-z]{2,}$")]
    private static partial Regex EmailRegex();

    /// <summary>Correo estricto: letras, dígitos y . _ - ; sin espacios ni símbolos; sin "llll" repetido.</summary>
    public static bool IsEmail(string? email)
    {
        if (string.IsNullOrEmpty(email) || email.Length > EmailMaxLength || !EmailRegex().IsMatch(email)) return false;
        return email.IndexOf('@') <= EmailLocalPartMaxLength && !HasRepeatedRun(email, 4);
    }

    /// <summary>Nombre o razón social: letras, números, espacios y . , &amp; ' - ; al menos 3 letras.</summary>
    public static bool IsPersonOrCompanyName(string name) =>
        name.All(c => char.IsLetterOrDigit(c) || c is ' ' or '.' or ',' or '&' or '\'' or '-')
        && name.Count(char.IsLetter) >= 3;

    /// <summary>true cuando un mismo carácter aparece 'length' o más veces seguidas ("aaaa"): típico de texto sin sentido.</summary>
    public static bool HasRepeatedRun(string text, int length)
    {
        int run = 1;
        for (int i = 1; i < text.Length; i++)
        {
            run = char.ToLowerInvariant(text[i]) == char.ToLowerInvariant(text[i - 1]) ? run + 1 : 1;
            if (run >= length) return true;
        }
        return false;
    }
}
