using System.Security.Claims;
using ArtesanalMarketplace.Api.Database;
using ArtesanalMarketplace.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtesanalMarketplace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductosController : ControllerBase
{
    private readonly ProductRepository _repo;

    public ProductosController(ProductRepository repo)
    {
        _repo = repo;
    }

    private int GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(raw, out var id) ? id : 0;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll([FromQuery] int? categoriaId, [FromQuery] string? nombre)
    {
        var items = await _repo.GetActiveProductsAsync(categoriaId, nombre);
        return Ok(GeneralResponse<List<ProductDto>>.Ok(items, "Productos activos recuperados."));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById([FromRoute] int id)
    {
        var product = await _repo.GetProductByIdAsync(id);
        if (product is null)
            return NotFound(GeneralResponse<object>.Fail($"Producto con Id {id} no encontrado."));

        return Ok(GeneralResponse<ProductDto>.Ok(product, "Producto encontrado."));
    }

    [HttpPost]
    [Authorize(Roles = "Vendedor,Administrador")]
    public async Task<IActionResult> Create([FromBody] ProductUpsertRequest request)
    {
        var userId = GetCurrentUserId();
        var (ok, message, created) = await _repo.CreateProductAsync(request, userId);
        if (!ok || created is null)
            return BadRequest(GeneralResponse<object>.Fail(message));

        return StatusCode(StatusCodes.Status201Created, GeneralResponse<ProductDto>.Ok(created, message));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Vendedor,Administrador")]
    public async Task<IActionResult> Update([FromRoute] int id, [FromBody] ProductUpsertRequest request)
    {
        var userId = GetCurrentUserId();
        var esAdmin = User.IsInRole("Administrador");
        var (statusCode, message, updated) = await _repo.UpdateProductAsync(id, request, userId, esAdmin);

        return statusCode switch
        {
            200 => Ok(GeneralResponse<ProductDto>.Ok(updated, message)),
            403 => StatusCode(StatusCodes.Status403Forbidden, GeneralResponse<object>.Fail(message)),
            404 => NotFound(GeneralResponse<object>.Fail(message)),
            _ => BadRequest(GeneralResponse<object>.Fail(message))
        };
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Vendedor,Administrador")]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var userId = GetCurrentUserId();
        var esAdmin = User.IsInRole("Administrador");
        var (statusCode, message) = await _repo.DeactivateProductAsync(id, userId, esAdmin);

        return statusCode switch
        {
            200 => Ok(GeneralResponse<object>.Ok(null, message)),
            403 => StatusCode(StatusCodes.Status403Forbidden, GeneralResponse<object>.Fail(message)),
            404 => NotFound(GeneralResponse<object>.Fail(message)),
            _ => BadRequest(GeneralResponse<object>.Fail(message))
        };
    }
}
