using System.Data;
using ArtesanalMarketplace.Api.Models;
using Microsoft.Data.SqlClient;

namespace ArtesanalMarketplace.Api.Database;

/// <summary>
/// Acceso a datos para autenticación, tiendas de vendedores, direcciones y tarjetas guardadas.
/// </summary>
public class AuthRepository
{
    private readonly SqlConnectionFactory _factory;

    public AuthRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<(bool Success, string Message, UserDto? User)> RegisterUserAsync(
        string nombre,
        string correo,
        string passwordHash,
        string rol,
        string? descripcionTaller = null,
        string? ciudad = null)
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
        cmd.Parameters.AddWithValue("@DescripcionTaller", string.IsNullOrWhiteSpace(descripcionTaller) ? DBNull.Value : descripcionTaller);
        cmd.Parameters.AddWithValue("@Ciudad", string.IsNullOrWhiteSpace(ciudad) ? DBNull.Value : ciudad);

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
            Ciudad = reader["Ciudad"] != DBNull.Value ? reader["Ciudad"].ToString() : null,
            DescripcionTaller = reader["DescripcionTaller"] != DBNull.Value ? reader["DescripcionTaller"].ToString() : null,
            Verificado = Convert.ToBoolean(reader["Verificado"]),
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
            Ciudad = reader["Ciudad"] != DBNull.Value ? reader["Ciudad"].ToString() : null,
            DescripcionTaller = reader["DescripcionTaller"] != DBNull.Value ? reader["DescripcionTaller"].ToString() : null,
            Verificado = Convert.ToBoolean(reader["Verificado"]),
            Activo = Convert.ToBoolean(reader["Activo"])
        };
        var hash = reader["PasswordHash"].ToString();
        return (user, hash);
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
            Ciudad = reader["Ciudad"] != DBNull.Value ? reader["Ciudad"].ToString() : null,
            DescripcionTaller = reader["DescripcionTaller"] != DBNull.Value ? reader["DescripcionTaller"].ToString() : null,
            Verificado = Convert.ToBoolean(reader["Verificado"]),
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
                Ciudad = reader["Ciudad"] != DBNull.Value ? reader["Ciudad"].ToString() : null,
                Verificado = Convert.ToBoolean(reader["Verificado"]),
                Activo = Convert.ToBoolean(reader["Activo"]),
                FechaRegistro = Convert.ToDateTime(reader["FechaRegistro"])
            });
        }
        return list;
    }

    public async Task<StoreProfileDto?> GetStoreProfileAsync(int idVendedor)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ObtenerPerfilTienda", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdVendedor", idVendedor);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new StoreProfileDto
        {
            IdVendedor = Convert.ToInt32(reader["IdVendedor"]),
            Nombre = reader["Nombre"].ToString() ?? string.Empty,
            DescripcionTaller = reader["DescripcionTaller"].ToString() ?? string.Empty,
            Ciudad = reader["Ciudad"].ToString() ?? string.Empty,
            Verificado = Convert.ToBoolean(reader["Verificado"]),
            FechaRegistro = Convert.ToDateTime(reader["FechaRegistro"]),
            CalificacionPromedio = Convert.ToDecimal(reader["CalificacionPromedio"]),
            TotalResenas = Convert.ToInt32(reader["TotalResenas"]),
            VentasCompletadas = Convert.ToInt32(reader["VentasCompletadas"])
        };
    }

    public async Task<List<UserAddressDto>> ListAddressesAsync(int idUsuario)
    {
        var list = new List<UserAddressDto>();
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_GestionarDirecciones", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@Accion", "LISTAR");
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);
        await conn.OpenAsync();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new UserAddressDto
            {
                IdDireccion = Convert.ToInt32(r["IdDireccion"]),
                Alias = r["Alias"].ToString() ?? string.Empty,
                DireccionCompleta = r["DireccionCompleta"].ToString() ?? string.Empty,
                Referencias = r["Referencias"] != DBNull.Value ? r["Referencias"].ToString() : null,
                Latitud = r["Latitud"] != DBNull.Value ? Convert.ToDecimal(r["Latitud"]) : null,
                Longitud = r["Longitud"] != DBNull.Value ? Convert.ToDecimal(r["Longitud"]) : null,
                EsPrincipal = Convert.ToBoolean(r["EsPrincipal"])
            });
        }
        return list;
    }

    public async Task<UserAddressDto> CreateAddressAsync(
        int idUsuario, string alias, string direccion, string? referencias, decimal? lat, decimal? lon)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_GestionarDirecciones", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@Accion", "CREAR");
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);
        cmd.Parameters.AddWithValue("@Alias", alias);
        cmd.Parameters.AddWithValue("@DireccionCompleta", direccion);
        cmd.Parameters.AddWithValue("@Referencias", string.IsNullOrWhiteSpace(referencias) ? DBNull.Value : referencias);
        cmd.Parameters.AddWithValue("@Latitud", lat.HasValue ? lat.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@Longitud", lon.HasValue ? lon.Value : DBNull.Value);
        await conn.OpenAsync();
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return new UserAddressDto
        {
            IdDireccion = Convert.ToInt32(r["IdDireccion"]),
            Alias = r["Alias"].ToString() ?? string.Empty,
            DireccionCompleta = r["DireccionCompleta"].ToString() ?? string.Empty,
            Referencias = r["Referencias"] != DBNull.Value ? r["Referencias"].ToString() : null,
            Latitud = r["Latitud"] != DBNull.Value ? Convert.ToDecimal(r["Latitud"]) : null,
            Longitud = r["Longitud"] != DBNull.Value ? Convert.ToDecimal(r["Longitud"]) : null,
            EsPrincipal = Convert.ToBoolean(r["EsPrincipal"])
        };
    }

    public async Task<bool> DeleteAddressAsync(int idUsuario, int idDireccion)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_GestionarDirecciones", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@Accion", "ELIMINAR");
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);
        cmd.Parameters.AddWithValue("@IdDireccion", idDireccion);
        await conn.OpenAsync();
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }

    public async Task<List<UserCardDto>> ListCardsAsync(int idUsuario)
    {
        var list = new List<UserCardDto>();
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_GestionarTarjetas", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@Accion", "LISTAR");
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);
        await conn.OpenAsync();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new UserCardDto
            {
                IdMetodoPago = Convert.ToInt32(r["IdMetodoPago"]),
                Alias = r["Alias"].ToString() ?? string.Empty,
                Titular = r["Titular"].ToString() ?? string.Empty,
                Marca = r["Marca"].ToString() ?? string.Empty,
                Ultimos4 = r["Ultimos4"].ToString() ?? string.Empty,
                Expiracion = r["Expiracion"].ToString() ?? string.Empty,
                EsPrincipal = Convert.ToBoolean(r["EsPrincipal"])
            });
        }
        return list;
    }

    public async Task<UserCardDto> CreateCardAsync(int idUsuario, CreateCardRequest req)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_GestionarTarjetas", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@Accion", "CREAR");
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);
        cmd.Parameters.AddWithValue("@Alias", req.Alias.Trim());
        cmd.Parameters.AddWithValue("@Titular", req.Titular.Trim());
        cmd.Parameters.AddWithValue("@Marca", req.Marca.Trim());
        cmd.Parameters.AddWithValue("@Ultimos4", req.Ultimos4.Trim());
        cmd.Parameters.AddWithValue("@Expiracion", req.Expiracion.Trim());
        await conn.OpenAsync();
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return new UserCardDto
        {
            IdMetodoPago = Convert.ToInt32(r["IdMetodoPago"]),
            Alias = r["Alias"].ToString() ?? string.Empty,
            Titular = r["Titular"].ToString() ?? string.Empty,
            Marca = r["Marca"].ToString() ?? string.Empty,
            Ultimos4 = r["Ultimos4"].ToString() ?? string.Empty,
            Expiracion = r["Expiracion"].ToString() ?? string.Empty,
            EsPrincipal = Convert.ToBoolean(r["EsPrincipal"])
        };
    }

    public async Task<bool> DeleteCardAsync(int idUsuario, int idMetodoPago)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_GestionarTarjetas", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@Accion", "ELIMINAR");
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);
        cmd.Parameters.AddWithValue("@IdMetodoPago", idMetodoPago);
        await conn.OpenAsync();
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }
}
