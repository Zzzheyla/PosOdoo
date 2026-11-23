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
                else if (line.Quantity != decimal.Truncate(line.Quantity))
                    errors.Add(new($"Lines[{i}].Quantity", "La cantidad debe ser un número entero."));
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
        else if (dto.CashReceived > TextRules.MaxCashReceived)
            errors.Add(new(nameof(dto.CashReceived), "El efectivo recibido no puede superar $100 000."));

        if (dto.Customer is { } customer && !string.IsNullOrWhiteSpace(customer.Identification))
        {
            try { ParseIdentification(customer); }
            catch (DomainException ex) { errors.Add(new("Customer.Identification", ex.Message)); }
            catch (ArgumentException ex) { errors.Add(new("Customer.IdentificationType", ex.Message)); }

            string name = customer.Name?.Trim() ?? "";
            if (name.Length > TextRules.PersonNameMaxLength)
                errors.Add(new("Customer.Name", $"El nombre admite como máximo {TextRules.PersonNameMaxLength} caracteres."));
            else if (name.Length > 0 && name.Length < TextRules.PersonNameMinLength)
                errors.Add(new("Customer.Name", $"El nombre debe tener al menos {TextRules.PersonNameMinLength} caracteres."));
            else if (name.Length > 0 && !TextRules.IsPersonOrCompanyName(name))
                errors.Add(new("Customer.Name", "El nombre solo admite letras, números, espacios y . , & ' - (al menos 3 letras)."));
            else if (name.Length > 0 && TextRules.HasRepeatedRun(name, 4))
                errors.Add(new("Customer.Name", "El nombre no puede repetir la misma letra 4 veces seguidas."));

            string email = customer.Email?.Trim() ?? "";
            if (email.Length > TextRules.EmailMaxLength)
                errors.Add(new("Customer.Email", $"El correo admite como máximo {TextRules.EmailMaxLength} caracteres."));
            else if (email.Length > 0 && !TextRules.IsEmail(email))
                errors.Add(new("Customer.Email", "El correo electrónico no tiene un formato válido, por ejemplo cliente@correo.com."));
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
}
