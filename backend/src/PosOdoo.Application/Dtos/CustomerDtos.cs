namespace PosOdoo.Application.Dtos;

/// <summary>Datos del comprador que envía el frontend. Null en la venta = Consumidor Final.</summary>
public record SaleCustomerDto(string? IdentificationType, string? Identification, string? Name, string? Email);

public record CustomerDto(int PartnerId, string Name, string Identification, string IdentificationType, string? Email);
