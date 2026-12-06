using ArtesanalMarketplace.Api.Database;
using ArtesanalMarketplace.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace ArtesanalMarketplace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriasController : ControllerBase
{
    private readonly ProductRepository _repo;

    public CategoriasController(ProductRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var categories = await _repo.GetCategoriesAsync();
        return Ok(GeneralResponse<List<CategoryDto>>.Ok(categories, "Categorías recuperadas correctamente."));
    }
}
