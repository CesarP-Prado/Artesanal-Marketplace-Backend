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
        var items = await _productRepo.GetActiveProductsAsync(null, null, GetCurrentUserId());
        return Ok(GeneralResponse<List<ProductDto>>.Ok(items, "Catálogo del vendedor recuperado."));
    }
}
