namespace PosOdoo.Application.Gateways;

/// <summary>
/// No hubo comunicación con el ERP. RequestMayHaveBeenProcessed indica si la petición
/// pudo llegar y ejecutarse (timeout) o si seguro no salió (conexión rechazada).
/// </summary>
public class ErpUnavailableException(string message, bool requestMayHaveBeenProcessed, Exception? inner = null)
    : Exception(message, inner)
{
    public bool RequestMayHaveBeenProcessed => requestMayHaveBeenProcessed;
}

/// <summary>El ERP respondió con un error: la operación no se ejecutó.</summary>
public class ErpRejectedException(string message, int? statusCode = null, Exception? inner = null)
    : Exception(message, inner)
{
    public int? StatusCode => statusCode;
}
