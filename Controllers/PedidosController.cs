using System.Security.Claims;
using ArtesanalMarketplace.Api.Database;
using ArtesanalMarketplace.Api.Models;
using ArtesanalMarketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtesanalMarketplace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Cliente,Administrador")]
public class PedidosController : ControllerBase
{
    private readonly OrderRepository _repo;
    private readonly IGeolocalizacionService _geoService;
    private readonly IPagoService _pagoService;

    public PedidosController(
        OrderRepository repo,
        IGeolocalizacionService geoService,
        IPagoService pagoService)
    {
        _repo = repo;
        _geoService = geoService;
        _pagoService = pagoService;
    }

    private int GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(raw, out var id) ? id : 0;
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request, CancellationToken ct)
    {
        var idCliente = GetCurrentUserId();
        var geo = await _geoService.ValidateAddressAsync(request.DireccionEnvio, ct);

        var cupon = request.Cupon?.Trim().ToUpperInvariant();
        var porcentajeDescuento = cupon switch
        {
            "ARTESANO10" => 10m,
            "BIENVENIDO15" => 15m,
            _ => 0m
        };

        var (statusCode, message, idPedido, total, descuento, estado) = await _repo.CreateOrderAsync(
            idCliente,
            geo.NormalizedAddress,
            geo.Latitud,
            geo.Longitud,
            request.MetodoPagoResumen,
            porcentajeDescuento,
            request.Items);

        if (statusCode != 201)
        {
            return statusCode == 400
                ? BadRequest(GeneralResponse<object>.Fail(message))
                : StatusCode(statusCode, GeneralResponse<object>.Fail(message));
        }

        var paymentSession = await _pagoService.CreatePaymentSessionAsync(idPedido, total, ct);
        await _repo.UpdatePaymentMetadataAsync(idPedido, paymentSession.ReferenciaPago, paymentSession.UrlPago);

        var payload = new CreateOrderResponse
        {
            IdPedido = idPedido,
            Estado = estado,
            Total = total,
            DescuentoAplicado = descuento,
            DireccionNormalizada = geo.NormalizedAddress,
            Latitud = geo.Latitud,
            Longitud = geo.Longitud,
            ReferenciaPago = paymentSession.ReferenciaPago,
            UrlPago = paymentSession.UrlPago
        };

        return StatusCode(StatusCodes.Status201Created, GeneralResponse<CreateOrderResponse>.Ok(payload, message));
    }

    [HttpGet("mis-pedidos")]
    public async Task<IActionResult> GetMyOrders()
    {
        var idCliente = GetCurrentUserId();
        var orders = await _repo.GetClientOrdersAsync(idCliente);
        return Ok(GeneralResponse<List<OrderDto>>.Ok(orders, "Historial de pedidos recuperado."));
    }
}
