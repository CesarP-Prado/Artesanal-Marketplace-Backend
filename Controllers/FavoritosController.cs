using System.Security.Claims;
using ArtesanalMarketplace.Api.Database;
using ArtesanalMarketplace.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtesanalMarketplace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FavoritosController : ControllerBase
{
    private readonly ProductRepository _repo;

    public FavoritosController(ProductRepository repo)
    {
        _repo = repo;
    }

    private int GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(raw, out var id) ? id : 0;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyFavorites()
    {
        var items = await _repo.GetFavoritesAsync(GetCurrentUserId());
        return Ok(GeneralResponse<List<ProductDto>>.Ok(items, "Lista de favoritos recuperada."));
    }

    [HttpPost("{idProducto:int}")]
    public async Task<IActionResult> AddFavorite([FromRoute] int idProducto)
    {
        var (statusCode, message) = await _repo.ToggleFavoriteAsync(GetCurrentUserId(), idProducto, true);
        return statusCode == 404
            ? NotFound(GeneralResponse<object>.Fail(message))
            : Ok(GeneralResponse<object>.Ok(null, message));
    }

    [HttpDelete("{idProducto:int}")]
    public async Task<IActionResult> RemoveFavorite([FromRoute] int idProducto)
    {
        var (_, message) = await _repo.ToggleFavoriteAsync(GetCurrentUserId(), idProducto, false);
        return Ok(GeneralResponse<object>.Ok(null, message));
    }
}
