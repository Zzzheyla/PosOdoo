namespace PosOdoo.Application.UseCases.RegisterSale;

public interface IRegisterSaleInputPort
{
    /// <param name="idempotencyKey">Clave única de la operación (encabezado Idempotency-Key).</param>
    Task Handle(RegisterSaleDto dto, string? idempotencyKey, CancellationToken ct = default);
}

public interface IRegisterSaleOutputPort
{
    RegisterSaleResultDto? Result { get; }
    Task Handle(RegisterSaleResultDto result);
}
