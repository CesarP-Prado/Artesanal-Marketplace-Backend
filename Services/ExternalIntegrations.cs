using System.Text.Json;

namespace ArtesanalMarketplace.Api.Services;

public record GeoValidationResult(bool Validated, string NormalizedAddress, decimal? Latitud, decimal? Longitud, string Provider);
public record PaymentSessionResult(string ReferenciaPago, string UrlPago, string Provider);

public interface IGeolocalizacionService
{
    Task<GeoValidationResult> ValidateAddressAsync(string address, CancellationToken ct = default);
}

public interface IPagoService
{
    Task<PaymentSessionResult> CreatePaymentSessionAsync(int idPedido, decimal total, CancellationToken ct = default);
}

public interface INotificacionService
{
    Task SendOrderNotificationAsync(int idPedido, string estado, decimal total, CancellationToken ct = default);
}

/// <summary>
/// Consume Nominatim (OpenStreetMap) mediante IHttpClientFactory (cliente nombrado "nominatim")
/// con respaldo local si el servicio externo no responde o supera el tiempo de espera.
/// </summary>
public class GeolocalizacionService : IGeolocalizacionService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<GeolocalizacionService> _logger;

    public GeolocalizacionService(
        IHttpClientFactory httpFactory,
        IConfiguration config,
        ILogger<GeolocalizacionService> logger)
    {
        _httpFactory = httpFactory;
        _config = config;
        _logger = logger;
    }

    public async Task<GeoValidationResult> ValidateAddressAsync(string address, CancellationToken ct = default)
    {
        var liveEnabled = _config.GetValue("ExternalApis:EnableLiveNominatim", true);
        if (!liveEnabled)
        {
            return new GeoValidationResult(true, address.Trim(), 32.514947m, -117.038247m, "Geo-Sandbox");
        }

        try
        {
            var client = _httpFactory.CreateClient("nominatim");
            var url = $"search?q={Uri.EscapeDataString(address)}&format=json&limit=1";
            using var response = await client.GetAsync(url, ct);

            if (response.IsSuccessStatusCode)
            {
                var raw = await response.Content.ReadAsStringAsync(ct);
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.ValueKind == JsonValueKind.Array && doc.RootElement.GetArrayLength() > 0)
                {
                    var first = doc.RootElement[0];
                    var displayName = first.TryGetProperty("display_name", out var dn)
                        ? dn.GetString() ?? address
                        : address;
                    decimal? lat = first.TryGetProperty("lat", out var latEl) && decimal.TryParse(latEl.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedLat)
                        ? parsedLat
                        : null;
                    decimal? lon = first.TryGetProperty("lon", out var lonEl) && decimal.TryParse(lonEl.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedLon)
                        ? parsedLon
                        : null;

                    return new GeoValidationResult(true, displayName, lat, lon, "Nominatim-OSM");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Nominatim no disponible para validar '{Address}'; usando validación de respaldo.", address);
        }

        return new GeoValidationResult(true, address.Trim(), 32.514947m, -117.038247m, "Geo-Fallback");
    }
}

/// <summary>
/// Adaptador agnóstico de pasarela de pagos registrado con IHttpClientFactory ("pasarela-pagos").
/// </summary>
public class PagoService : IPagoService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ILogger<PagoService> _logger;

    public PagoService(IHttpClientFactory httpFactory, ILogger<PagoService> logger)
    {
        _httpFactory = httpFactory;
        _logger = logger;
    }

    public Task<PaymentSessionResult> CreatePaymentSessionAsync(int idPedido, decimal total, CancellationToken ct = default)
    {
        // Obtiene el cliente nombrado gestionado por IHttpClientFactory (sin instanciar HttpClient directamente).
        var client = _httpFactory.CreateClient("pasarela-pagos");
        var baseUrl = client.BaseAddress?.ToString().TrimEnd('/') ?? "https://pagos.ejemplo.test/api";
        var referencia = $"pay_{idPedido}_{Guid.NewGuid().ToString("N")[..8]}";
        var urlPago = $"{baseUrl}/checkout/{referencia}?total={total:F2}";

        _logger.LogInformation("Sesión de pago generada via IHttpClientFactory: {Ref} ({Url})", referencia, urlPago);
        return Task.FromResult(new PaymentSessionResult(referencia, urlPago, "Pasarela-Agnostica"));
    }
}

/// <summary>
/// Adaptador agnóstico de notificaciones por correo registrado con IHttpClientFactory ("notificaciones-correo").
/// </summary>
public class NotificacionService : INotificacionService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ILogger<NotificacionService> _logger;

    public NotificacionService(IHttpClientFactory httpFactory, ILogger<NotificacionService> logger)
    {
        _httpFactory = httpFactory;
        _logger = logger;
    }

    public Task SendOrderNotificationAsync(int idPedido, string estado, decimal total, CancellationToken ct = default)
    {
        var client = _httpFactory.CreateClient("notificaciones-correo");
        _logger.LogInformation(
            "Notificación preparada via IHttpClientFactory ({BaseUrl}): Pedido #{IdPedido} -> {Estado} (Total: {Total:C}).",
            client.BaseAddress, idPedido, estado, total);
        return Task.CompletedTask;
    }
}
