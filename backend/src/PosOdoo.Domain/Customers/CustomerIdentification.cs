using PosOdoo.Domain.Common;

namespace PosOdoo.Domain.Customers;

/// <summary>
/// Identificación del comprador (objeto de valor). Aplica las reglas de Ecuador:
/// cédula (10 dígitos, módulo 10), RUC (13 dígitos: persona natural, sociedad privada o
/// entidad pública, con su dígito verificador) y pasaporte (5 a 20 caracteres alfanuméricos).
/// </summary>
public sealed record CustomerIdentification
{
    /// <summary>RUC genérico de "Consumidor Final" definido por el SRI.</summary>
    public const string FinalConsumerNumber = "9999999999999";

    public IdentificationType Type { get; }
    public string Number { get; }

    CustomerIdentification(IdentificationType type, string number)
    {
        Type = type;
        Number = number;
    }

    /// <summary>Crea la identificación validando el número según el tipo.</summary>
    public static CustomerIdentification Create(IdentificationType type, string? number)
    {
        string value = (number ?? "").Trim().ToUpperInvariant();
        string? error = type switch
        {
            IdentificationType.Cedula => ValidateCedula(value),
            IdentificationType.Ruc => ValidateRuc(value),
            IdentificationType.Pasaporte => ValidatePassport(value),
            _ => "Tipo de identificación no soportado."
        };
        if (error is not null)
            throw new DomainException(nameof(Number), error);
        return new CustomerIdentification(type, value);
    }

    /// <summary>Deduce el tipo por el formato: 10 dígitos = cédula, 13 = RUC, otro = pasaporte.</summary>
    public static IdentificationType DetectType(string? number)
    {
        string value = (number ?? "").Trim();
        if (value.All(char.IsDigit) && value.Length == 10) return IdentificationType.Cedula;
        if (value.All(char.IsDigit) && value.Length == 13) return IdentificationType.Ruc;
        return IdentificationType.Pasaporte;
    }

    /// <summary>Un RUC de sociedad o entidad pública identifica a una empresa, no a una persona.</summary>
    public bool IsCompany =>
        Type == IdentificationType.Ruc && Number != FinalConsumerNumber && Number[2] is '6' or '9';

    static string? ValidateCedula(string value)
    {
        if (value.Length != 10 || !value.All(char.IsDigit))
            return "La cédula debe tener exactamente 10 dígitos.";
        if (!HasValidProvince(value))
            return "Los dos primeros dígitos de la cédula no corresponden a una provincia del Ecuador.";
        if (value[2] - '0' >= 6)
            return "El tercer dígito de una cédula debe ser menor que 6.";
        return CedulaCheckDigit(value) == value[9] - '0'
            ? null
            : "La cédula no es válida (el dígito verificador no coincide).";
    }

    static string? ValidateRuc(string value)
    {
        if (value.Length != 13 || !value.All(char.IsDigit))
            return "El RUC debe tener exactamente 13 dígitos.";
        if (value == FinalConsumerNumber)
            return null;
        if (!HasValidProvince(value))
            return "Los dos primeros dígitos del RUC no corresponden a una provincia del Ecuador.";

        int third = value[2] - '0';
        bool valid = third switch
        {
            < 6 => CedulaCheckDigit(value) == value[9] - '0' && value[10..] != "000",
            6 => Modulo11(value[..8], [3, 2, 7, 6, 5, 4, 3, 2]) == value[8] - '0' && value[9..] != "0000",
            9 => Modulo11(value[..9], [4, 3, 2, 7, 6, 5, 4, 3, 2]) == value[9] - '0' && value[10..] != "000",
            _ => false
        };
        return valid ? null : "El RUC no es válido (el dígito verificador o el establecimiento no coinciden).";
    }

    static string? ValidatePassport(string value) =>
        value.Length is >= 5 and <= 20 && value.All(char.IsLetterOrDigit)
            ? null
            : "El pasaporte debe tener entre 5 y 20 letras o números.";

    static bool HasValidProvince(string value)
    {
        int province = int.Parse(value[..2]);
        return province is >= 1 and <= 24 or 30;
    }

    /// <summary>Módulo 10 con coeficientes 2,1,2,1... sobre los 9 primeros dígitos.</summary>
    static int CedulaCheckDigit(string value)
    {
        int sum = 0;
        for (int i = 0; i < 9; i++)
        {
            int product = (value[i] - '0') * (i % 2 == 0 ? 2 : 1);
            sum += product > 9 ? product - 9 : product;
        }
        return (10 - sum % 10) % 10;
    }

    static int Modulo11(string digits, int[] coefficients)
    {
        int sum = 0;
        for (int i = 0; i < coefficients.Length; i++)
            sum += (digits[i] - '0') * coefficients[i];
        int remainder = sum % 11;
        return remainder == 0 ? 0 : 11 - remainder;
    }
}
