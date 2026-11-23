namespace PosOdoo.Application.Validation;

/// <summary>
/// Validaciones de estructura que no necesitan al ERP (RN-01, RN-02, RF-15).
/// Se ejecutan antes de cualquier llamada externa.
/// </summary>
public class RegisterSaleValidator
{
    public IReadOnlyList<ValidationError> Validate(RegisterSaleDto dto)
    {
        List<ValidationError> errors = [];

        if (dto.Lines is null || dto.Lines.Count == 0)
        {
            errors.Add(new(nameof(dto.Lines), "La venta debe contener al menos un producto."));
        }
        else
        {
            for (int i = 0; i < dto.Lines.Count; i++)
            {
                var line = dto.Lines[i];
                if (line.ProductId <= 0)
                    errors.Add(new($"Lines[{i}].ProductId", "Debe seleccionar un producto válido."));
                if (line.Quantity <= 0)
                    errors.Add(new($"Lines[{i}].Quantity", "La cantidad debe ser mayor que cero."));
                else if (line.Quantity > 10_000)
                    errors.Add(new($"Lines[{i}].Quantity", "La cantidad máxima por línea es 10 000."));
                if (line.UnitPrice is < 0)
                    errors.Add(new($"Lines[{i}].UnitPrice", "El precio no puede ser negativo."));
            }
        }

        if (dto.PaymentMethodId <= 0)
            errors.Add(new(nameof(dto.PaymentMethodId), "Debe seleccionar un método de pago."));

        if (dto.CashReceived is < 0)
            errors.Add(new(nameof(dto.CashReceived), "El efectivo recibido no puede ser negativo."));

        if (dto.Customer is { } customer && !string.IsNullOrWhiteSpace(customer.Identification))
        {
            try { ParseIdentification(customer); }
            catch (DomainException ex) { errors.Add(new("Customer.Identification", ex.Message)); }
            catch (ArgumentException ex) { errors.Add(new("Customer.IdentificationType", ex.Message)); }

            if (customer.Name is { Length: > 100 })
                errors.Add(new("Customer.Name", "El nombre admite como máximo 100 caracteres."));
            if (!string.IsNullOrWhiteSpace(customer.Email) && !IsEmail(customer.Email))
                errors.Add(new("Customer.Email", "El correo electrónico no tiene un formato válido."));
        }

        return errors;
    }

    /// <summary>Convierte los datos del cliente en una identificación validada (null si no hay datos).</summary>
    public static CustomerIdentification? ParseIdentification(SaleCustomerDto customer)
    {
        if (string.IsNullOrWhiteSpace(customer.Identification)) return null;

        IdentificationType type = string.IsNullOrWhiteSpace(customer.IdentificationType)
            ? CustomerIdentification.DetectType(customer.Identification)
            : customer.IdentificationType.Trim().ToLowerInvariant() switch
            {
                "cedula" or "cédula" => IdentificationType.Cedula,
                "ruc" => IdentificationType.Ruc,
                "pasaporte" or "passport" => IdentificationType.Pasaporte,
                _ => throw new ArgumentException("El tipo de identificación debe ser cédula, RUC o pasaporte.")
            };
        return CustomerIdentification.Create(type, customer.Identification);
    }

    static bool IsEmail(string value)
    {
        value = value.Trim();
        int at = value.IndexOf('@');
        return value.Length <= 100 && at > 0 && at == value.LastIndexOf('@')
               && value.IndexOf('.', at) > at + 1 && !value.EndsWith('.') && !value.Contains(' ');
    }
}
