using System.Security.Claims;
using ArtesanalMarketplace.Api.Database;
using ArtesanalMarketplace.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtesanalMarketplace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Vendedor,Administrador")]
public class VendedorController : ControllerBase
{
    private readonly OrderRepository _orderRepo;
    private readonly ProductRepository _productRepo;

    public VendedorController(OrderRepository orderRepo, ProductRepository productRepo)
    {
        _orderRepo = orderRepo;
        _productRepo = productRepo;
    }

    private int GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(raw, out var id) ? id : 0;
    }

    [HttpGet("ventas")]
    public async Task<IActionResult> GetSalesReport(
        [FromQuery] DateTime? fechaInicio,
        [FromQuery] DateTime? fechaFin)
    {
        int? vendedorFiltro = User.IsInRole("Administrador") ? null : GetCurrentUserId();
        var report = await _orderRepo.GetVendorSalesReportAsync(vendedorFiltro, fechaInicio, fechaFin);
        return Ok(GeneralResponse<SalesReportDto>.Ok(report, "Reporte de ventas generado."));
    }

    [HttpGet("mis-productos")]
    public async Task<IActionResult> GetMyProducts()
    {
        int? vendedorFiltro = User.IsInRole("Administrador") ? null : GetCurrentUserId();
        var items = await _productRepo.GetActiveProductsAsync(null, null, vendedorFiltro);
        return Ok(GeneralResponse<List<ProductDto>>.Ok(items, "Catálogo del vendedor recuperado."));
    }

    [HttpGet("pedidos")]
    public async Task<IActionResult> GetVendorOrders()
    {
        int? vendedorFiltro = User.IsInRole("Administrador") ? null : GetCurrentUserId();
        var orders = await _orderRepo.GetVendorOrdersAsync(vendedorFiltro);
        return Ok(GeneralResponse<List<VendorOrderSummaryDto>>.Ok(orders, "Pedidos del taller recuperados."));
    }

    [HttpPatch("pedidos/{idPedido:int}/estado-envio")]
    public async Task<IActionResult> UpdateShippingStatus(
        [FromRoute] int idPedido, [FromBody] UpdateShippingStatusRequest request)
    {
        var (statusCode, message) = await _orderRepo.UpdateShippingStatusAsync(
            idPedido, request.EstadoEnvio, GetCurrentUserId(), User.IsInRole("Administrador"));

        return statusCode switch
        {
            200 => Ok(GeneralResponse<object>.Ok(new { idPedido, estadoEnvio = request.EstadoEnvio }, message)),
            403 => StatusCode(StatusCodes.Status403Forbidden, GeneralResponse<object>.Fail(message)),
            404 => NotFound(GeneralResponse<object>.Fail(message)),
            _ => BadRequest(GeneralResponse<object>.Fail(message))
        };
    }
}
