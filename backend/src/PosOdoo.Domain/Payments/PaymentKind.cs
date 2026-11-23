namespace PosOdoo.Domain.Payments;

/// <summary>Cómo se cobra: en efectivo (con cambio) o con un medio que cobra el monto exacto (tarjeta).</summary>
public enum PaymentKind
{
    Cash,
    Exact
}
