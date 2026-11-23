namespace PosOdoo.Application.Security;

/// <summary>
/// Roles del POS. No se inventan: salen de los grupos de Odoo
/// (Punto de venta / Usuario y Punto de venta / Administrador) que asigna el administrador.
/// </summary>
public enum PosRole
{
    Cashier,
    Manager
}

public static class PosRoleNames
{
    public const string Cashier = "Cajero";
    public const string Manager = "Administrador";

    public static string ToName(this PosRole role) => role == PosRole.Manager ? Manager : Cashier;
}
