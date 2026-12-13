using ArtesanalMarketplace.Api.Database;
using ArtesanalMarketplace.Api.Models;
using ArtesanalMarketplace.Api.Security;
using Microsoft.AspNetCore.Mvc;

namespace ArtesanalMarketplace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthRepository _repo;
    private readonly JwtTokenGenerator _jwt;

    public AuthController(AuthRepository repo, JwtTokenGenerator jwt)
    {
        _repo = repo;
        _jwt = jwt;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var rol = string.IsNullOrWhiteSpace(request.Rol) ? "Cliente" : request.Rol.Trim();
        if (rol is not ("Cliente" or "Vendedor"))
        {
            return BadRequest(GeneralResponse<object>.Fail("Solo se permite el registro público como Cliente o Vendedor."));
        }

        var hash = PasswordHasher.Hash(request.Password);
        var (ok, message, user) = await _repo.RegisterUserAsync(
            request.Nombre.Trim(),
            request.Correo.Trim().ToLowerInvariant(),
            hash,
            rol,
            request.DescripcionTaller,
            request.Ciudad);

        if (!ok || user is null)
            return BadRequest(GeneralResponse<object>.Fail(message));

        return StatusCode(StatusCodes.Status201Created, GeneralResponse<UserDto>.Ok(user, message));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var (user, storedHash) = await _repo.GetUserForLoginAsync(request.Correo.Trim().ToLowerInvariant());
        if (user is null || storedHash is null || !user.Activo || !PasswordHasher.Verify(request.Password, storedHash))
        {
            return Unauthorized(GeneralResponse<object>.Fail("Credenciales inválidas o cuenta inactiva."));
        }

        var (token, expUtc) = _jwt.GenerateAccessToken(user);
        var refreshToken = JwtTokenGenerator.GenerateRefreshToken();
        await _repo.SaveRefreshTokenAsync(user.IdUsuario, refreshToken, DateTime.UtcNow.AddDays(7));

        return Ok(GeneralResponse<AuthTokenResponse>.Ok(new AuthTokenResponse
        {
            Token = token,
            RefreshToken = refreshToken,
            ExpiracionUtc = expUtc,
            Usuario = user
        }, "Inicio de sesión exitoso."));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        var newRefresh = JwtTokenGenerator.GenerateRefreshToken();
        var (ok, message, user) = await _repo.RotateRefreshTokenAsync(
            request.RefreshToken.Trim(),
            newRefresh,
            DateTime.UtcNow.AddDays(7));

        if (!ok || user is null)
            return Unauthorized(GeneralResponse<object>.Fail(message));

        var (token, expUtc) = _jwt.GenerateAccessToken(user);

        return Ok(GeneralResponse<AuthTokenResponse>.Ok(new AuthTokenResponse
        {
            Token = token,
            RefreshToken = newRefresh,
            ExpiracionUtc = expUtc,
            Usuario = user
        }, message));
    }
}
