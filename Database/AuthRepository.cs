using System.Data;
using ArtesanalMarketplace.Api.Models;
using Microsoft.Data.SqlClient;

namespace ArtesanalMarketplace.Api.Database;

/// <summary>
/// Acceso a datos para registro, login, refresh tokens y listado administrativo de usuarios.
/// </summary>
public class AuthRepository
{
    private readonly SqlConnectionFactory _factory;

    public AuthRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<(bool Success, string Message, UserDto? User)> RegisterUserAsync(
        string nombre, string correo, string passwordHash, string rol)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_RegistrarUsuario", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@Nombre", nombre);
        cmd.Parameters.AddWithValue("@Correo", correo);
        cmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
        cmd.Parameters.AddWithValue("@Rol", rol);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (false, "No se recibió respuesta del procedimiento almacenado.", null);

        var ok = Convert.ToInt32(reader["Success"]) == 1;
        var msg = reader["Message"].ToString() ?? string.Empty;
        if (!ok)
            return (false, msg, null);

        return (true, msg, new UserDto
        {
            IdUsuario = Convert.ToInt32(reader["IdUsuario"]),
            Nombre = reader["Nombre"].ToString() ?? string.Empty,
            Correo = reader["Correo"].ToString() ?? string.Empty,
            Rol = reader["Rol"].ToString() ?? string.Empty,
            Activo = true
        });
    }

    public async Task<(UserDto? User, string? PasswordHash)> GetUserForLoginAsync(string correo)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ObtenerUsuarioPorCorreo", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@Correo", correo);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (null, null);

        var user = new UserDto
        {
            IdUsuario = Convert.ToInt32(reader["IdUsuario"]),
            Nombre = reader["Nombre"].ToString() ?? string.Empty,
            Correo = reader["Correo"].ToString() ?? string.Empty,
            Rol = reader["Rol"].ToString() ?? string.Empty,
            Activo = Convert.ToBoolean(reader["Activo"])
        };
        var hash = reader["PasswordHash"].ToString();
        return (user, hash);
    }

    public async Task<UserDto?> GetUserByIdAsync(int idUsuario)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ObtenerUsuarioPorId", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new UserDto
        {
            IdUsuario = Convert.ToInt32(reader["IdUsuario"]),
            Nombre = reader["Nombre"].ToString() ?? string.Empty,
            Correo = reader["Correo"].ToString() ?? string.Empty,
            Rol = reader["Rol"].ToString() ?? string.Empty,
            Activo = Convert.ToBoolean(reader["Activo"])
        };
    }

    public async Task SaveRefreshTokenAsync(int idUsuario, string token, DateTime expiraUtc)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_GuardarRefreshToken", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);
        cmd.Parameters.AddWithValue("@Token", token);
        cmd.Parameters.AddWithValue("@ExpiraUtc", expiraUtc);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<(bool Success, string Message, UserDto? User)> RotateRefreshTokenAsync(
        string tokenActual, string nuevoToken, DateTime nuevaExpiracionUtc)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ValidarYRotarRefreshToken", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@TokenActual", tokenActual);
        cmd.Parameters.AddWithValue("@NuevoToken", nuevoToken);
        cmd.Parameters.AddWithValue("@NuevaExpiracionUtc", nuevaExpiracionUtc);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (false, "No se pudo validar el refresh token.", null);

        var ok = Convert.ToInt32(reader["Success"]) == 1;
        var msg = reader["Message"].ToString() ?? string.Empty;
        if (!ok)
            return (false, msg, null);

        return (true, msg, new UserDto
        {
            IdUsuario = Convert.ToInt32(reader["IdUsuario"]),
            Nombre = reader["Nombre"].ToString() ?? string.Empty,
            Correo = reader["Correo"].ToString() ?? string.Empty,
            Rol = reader["Rol"].ToString() ?? string.Empty,
            Activo = true
        });
    }

    public async Task<List<UserDto>> ListUsersAdminAsync(string? rol)
    {
        var list = new List<UserDto>();
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ListarUsuariosAdmin", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@Rol", string.IsNullOrWhiteSpace(rol) ? DBNull.Value : rol);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new UserDto
            {
                IdUsuario = Convert.ToInt32(reader["IdUsuario"]),
                Nombre = reader["Nombre"].ToString() ?? string.Empty,
                Correo = reader["Correo"].ToString() ?? string.Empty,
                Rol = reader["Rol"].ToString() ?? string.Empty,
                Activo = Convert.ToBoolean(reader["Activo"]),
                FechaRegistro = Convert.ToDateTime(reader["FechaRegistro"])
            });
        }
        return list;
    }
}
