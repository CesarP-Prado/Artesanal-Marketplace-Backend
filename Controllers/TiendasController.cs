using ArtesanalMarketplace.Api.Database;
using ArtesanalMarketplace.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtesanalMarketplace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TiendasController : ControllerBase
{
    private readonly AuthRepository _authRepo;
    private readonly ProductRepository _productRepo;

    public TiendasController(AuthRepository authRepo, ProductRepository productRepo)
    {
        _authRepo = authRepo;
        _productRepo = productRepo;
    }

    [HttpGet("{idVendedor:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetStoreProfile([FromRoute] int idVendedor)
    {
        var store = await _authRepo.GetStoreProfileAsync(idVendedor);
        if (store is null)
            return NotFound(GeneralResponse<object>.Fail($"Tienda del vendedor {idVendedor} no encontrada."));

        store.Productos = await _productRepo.GetActiveProductsAsync(null, null, idVendedor);
        return Ok(GeneralResponse<StoreProfileDto>.Ok(store, "Perfil de tienda artesanal recuperado."));
    }
}
