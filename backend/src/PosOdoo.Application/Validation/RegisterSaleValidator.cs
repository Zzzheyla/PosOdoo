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

        return errors;
    }
}
