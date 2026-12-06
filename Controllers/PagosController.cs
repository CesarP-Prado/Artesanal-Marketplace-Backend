using System.Security.Cryptography;
using System.Text;
using ArtesanalMarketplace.Api.Database;
using ArtesanalMarketplace.Api.Models;
using ArtesanalMarketplace.Api.Security;
using ArtesanalMarketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtesanalMarketplace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PagosController : ControllerBase
{
    private readonly OrderRepository _orderRepo;
    private readonly INotificacionService _notificacionService;
    private readonly IConfiguration _config;

    public PagosController(
        OrderRepository orderRepo,
        INotificacionService notificacionService,
        IConfiguration config)
    {
        _orderRepo = orderRepo;
        _notificacionService = notificacionService;
        _config = config;
    }

    /// <summary>
    /// Webhook receptor de notificaciones de la pasarela de pagos.
    /// Valida firma HMAC-SHA256 en el encabezado X-Webhook-Signature.
    /// </summary>
    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> ReceiveWebhook([FromBody] PaymentWebhookRequest request, CancellationToken ct)
    {
        var signatureHeader = Request.Headers["X-Webhook-Signature"].FirstOrDefault();
        var secret = _config["Webhook:Secret"] ?? "ArtesanalWebhookSecret2026!";

        var canonicalPayload = $"{request.IdPedido}:{request.ReferenciaPago}:{request.Estado}";
        var expectedSignature = JwtTokenGenerator.ComputeHmacSha256(canonicalPayload, secret);

        if (string.IsNullOrWhiteSpace(signatureHeader) ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(signatureHeader),
                Encoding.UTF8.GetBytes(expectedSignature)))
        {
            return Unauthorized(GeneralResponse<object>.Fail("Firma X-Webhook-Signature inválida o ausente."));
        }

        return await ApplyPaymentStatusAsync(request.IdPedido, request.ReferenciaPago, request.Estado, ct);
    }

    /// <summary>
    /// Endpoint sandbox para simular la confirmación de pago desde el frontend de pruebas.
    /// </summary>
    [HttpPost("simular-checkout")]
    [Authorize(Roles = "Cliente,Administrador")]
    public async Task<IActionResult> SimulateCheckout([FromBody] SimulateCheckoutRequest request, CancellationToken ct)
    {
        var estado = request.Aprobar ? "Pagado" : "Fallido";
        var referencia = $"pay_{request.IdPedido}_sim";
        return await ApplyPaymentStatusAsync(request.IdPedido, referencia, estado, ct);
    }

    private async Task<IActionResult> ApplyPaymentStatusAsync(
        int idPedido, string referenciaPago, string estado, CancellationToken ct)
    {
        var (statusCode, message, _, total, estadoFinal) = await _orderRepo.ProcessWebhookAsync(
            idPedido, referenciaPago, estado);

        if (statusCode != 200)
        {
            return statusCode switch
            {
                404 => NotFound(GeneralResponse<object>.Fail(message)),
                400 => BadRequest(GeneralResponse<object>.Fail(message)),
                _ => StatusCode(statusCode, GeneralResponse<object>.Fail(message))
            };
        }

        await _notificacionService.SendOrderNotificationAsync(idPedido, estadoFinal, total, ct);

        return Ok(GeneralResponse<object>.Ok(new
        {
            idPedido,
            estado = estadoFinal,
            total
        }, message));
    }
}
