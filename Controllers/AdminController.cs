using ArtesanalMarketplace.Api.Database;
using ArtesanalMarketplace.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtesanalMarketplace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrador")]
public class AdminController : ControllerBase
{
    private readonly AuthRepository _repo;

    public AdminController(AuthRepository repo)
    {
        _repo = repo;
    }

    [HttpGet("usuarios")]
    public async Task<IActionResult> GetUsers([FromQuery] string? rol)
    {
        var users = await _repo.ListUsersAdminAsync(rol);
        return Ok(GeneralResponse<List<UserDto>>.Ok(users, "Usuarios recuperados correctamente."));
    }
}
