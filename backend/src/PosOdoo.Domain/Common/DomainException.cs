namespace PosOdoo.Domain.Common;

/// <summary>
/// Violación de una regla de negocio detectada por el propio dominio.
/// </summary>
public class DomainException(string propertyName, string message) : Exception(message)
{
    public string PropertyName => propertyName;
}
