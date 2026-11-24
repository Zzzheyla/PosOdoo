using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PosOdoo.Application.Gateways;

namespace PosOdoo.Infrastructure.Odoo;

/// <summary>
/// Cliente de bajo nivel para la API JSON-2 de Odoo 20: POST /json/2/{modelo}/{método}.
/// Traduce los fallos de red y las respuestas de error a excepciones del contrato de Application,
/// sin dejar pasar trazas internas de Odoo (RF-17).
/// </summary>
public class OdooJson2Client(HttpClient http, IOptions<OdooOptions> options, ILogger<OdooJson2Client> logger)
{
    static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = null };

    public async Task<JsonElement> Call(string model, string method, object args, CancellationToken ct = default, TimeSpan? timeout = null)
    {
        var settings = options.Value;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeout ?? TimeSpan.FromSeconds(settings.TimeoutSeconds));
        using var request = new HttpRequestMessage(HttpMethod.Post, $"json/2/{model}/{method}")
        {
            Content = new StringContent(JsonSerializer.Serialize(args, JsonOptions), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        request.Headers.Add("X-Odoo-Database", settings.Database);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, timeoutCts.Token);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Timeout llamando a Odoo {Model}.{Method}", model, method);
            throw new ErpUnavailableException("Odoo no respondió a tiempo.", requestMayHaveBeenProcessed: true, ex);
        }
        catch (HttpRequestException ex)
        {
            bool notSent = ex.InnerException is SocketException { SocketErrorCode:
                SocketError.ConnectionRefused or SocketError.HostNotFound or SocketError.HostUnreachable or SocketError.NetworkUnreachable };
            logger.LogWarning(ex, "Error de comunicación con Odoo {Model}.{Method}", model, method);
            throw new ErpUnavailableException("No fue posible comunicarse con Odoo.", requestMayHaveBeenProcessed: !notSent, ex);
        }

        using (response)
        {
            string body = await response.Content.ReadAsStringAsync(ct);
            if (response.IsSuccessStatusCode)
                return JsonDocument.Parse(body).RootElement.Clone();

            string odooMessage = ExtractMessage(body);
            // La traza completa queda solo en el log del servidor.
            logger.LogError("Odoo {Model}.{Method} respondió {Status}: {Body}", model, method, (int)response.StatusCode, body);

            string message = response.StatusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    "La API no está autorizada en Odoo. Revise la API key de integración.",
                HttpStatusCode.NotFound => "El modelo o método solicitado no existe en Odoo.",
                _ => $"Odoo rechazó la operación: {odooMessage}"
            };
            throw new ErpRejectedException(message, (int)response.StatusCode);
        }
    }

    static string ExtractMessage(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String)
            {
                string text = msg.GetString() ?? "";
                return text.Length > 300 ? text[..300] : text;
            }
        }
        catch (JsonException) { }
        return "error sin detalle";
    }
}
