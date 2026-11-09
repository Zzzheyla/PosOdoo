namespace PosOdoo.Application.Dtos;

public record PaymentMethodDto(int Id, string Name, string Type);

public record PosSessionDto(
    int Id,
    string Name,
    string State,
    int ConfigId,
    string ConfigName,
    IReadOnlyList<PaymentMethodDto> PaymentMethods);
