using System.Security.Claims;
using ArtesanalMarketplace.Api.Database;
using ArtesanalMarketplace.Api.Models;
using ArtesanalMarketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtesanalMarketplace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CuentaController : ControllerBase
{
    private readonly AuthRepository _repo;
    private readonly IGeolocalizacionService _geo;

    public CuentaController(AuthRepository repo, IGeolocalizacionService geo)
    {
        _repo = repo;
        _geo = geo;
    }

    private int GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(raw, out var id) ? id : 0;
    }

    [HttpGet("direcciones")]
    public async Task<IActionResult> GetAddresses()
    {
        var list = await _repo.ListAddressesAsync(GetCurrentUserId());
        return Ok(GeneralResponse<List<UserAddressDto>>.Ok(list, "Direcciones guardadas recuperadas."));
    }

    [HttpPost("direcciones")]
    public async Task<IActionResult> CreateAddress([FromBody] CreateAddressRequest request, CancellationToken ct)
    {
        var geo = await _geo.ValidateAddressAsync(request.DireccionCompleta, ct);
        var created = await _repo.CreateAddressAsync(
            GetCurrentUserId(),
            request.Alias.Trim(),
            request.DireccionCompleta.Trim(),
            request.Referencias?.Trim(),
            geo.Latitud,
            geo.Longitud);
        return StatusCode(StatusCodes.Status201Created, GeneralResponse<UserAddressDto>.Ok(created, "Dirección guardada correctamente."));
    }

    [HttpDelete("direcciones/{idDireccion:int}")]
    public async Task<IActionResult> DeleteAddress([FromRoute] int idDireccion)
    {
        var deleted = await _repo.DeleteAddressAsync(GetCurrentUserId(), idDireccion);
        return deleted
            ? Ok(GeneralResponse<object>.Ok(null, "Dirección eliminada."))
            : NotFound(GeneralResponse<object>.Fail("Dirección no encontrada."));
    }

    [HttpGet("tarjetas")]
    public async Task<IActionResult> GetCards()
    {
        var list = await _repo.ListCardsAsync(GetCurrentUserId());
        return Ok(GeneralResponse<List<UserCardDto>>.Ok(list, "Métodos de pago recuperados."));
    }

    [HttpPost("tarjetas")]
    public async Task<IActionResult> CreateCard([FromBody] CreateCardRequest request)
    {
        var created = await _repo.CreateCardAsync(GetCurrentUserId(), request);
        return StatusCode(StatusCodes.Status201Created, GeneralResponse<UserCardDto>.Ok(created, "Tarjeta guardada de forma segura."));
    }

    [HttpDelete("tarjetas/{idMetodoPago:int}")]
    public async Task<IActionResult> DeleteCard([FromRoute] int idMetodoPago)
    {
        var deleted = await _repo.DeleteCardAsync(GetCurrentUserId(), idMetodoPago);
        return deleted
            ? Ok(GeneralResponse<object>.Ok(null, "Tarjeta eliminada."))
            : NotFound(GeneralResponse<object>.Fail("Tarjeta no encontrada."));
    }
}
