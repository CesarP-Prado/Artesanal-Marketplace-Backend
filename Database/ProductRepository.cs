using System.Data;
using ArtesanalMarketplace.Api.Models;
using Microsoft.Data.SqlClient;

namespace ArtesanalMarketplace.Api.Database;

/// <summary>
/// Acceso a datos para categorías y catálogo artesanal mediante procedimientos almacenados.
/// </summary>
public class ProductRepository
{
    private readonly SqlConnectionFactory _factory;

    public ProductRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    private static ProductDto MapProduct(SqlDataReader reader) => new()
    {
        IdProducto = Convert.ToInt32(reader["IdProducto"]),
        Nombre = reader["Nombre"].ToString() ?? string.Empty,
        Descripcion = reader["Descripcion"] != DBNull.Value ? reader["Descripcion"].ToString() ?? string.Empty : string.Empty,
        Precio = Convert.ToDecimal(reader["Precio"]),
        Stock = Convert.ToInt32(reader["Stock"]),
        ImagenUrl = reader["ImagenUrl"] != DBNull.Value ? reader["ImagenUrl"].ToString() : null,
        Activo = Convert.ToBoolean(reader["Activo"]),
        IdCategoria = Convert.ToInt32(reader["IdCategoria"]),
        Categoria = reader["Categoria"].ToString() ?? string.Empty,
        IdVendedor = Convert.ToInt32(reader["IdVendedor"]),
        Vendedor = reader["Vendedor"].ToString() ?? string.Empty,
        FechaCreacion = Convert.ToDateTime(reader["FechaCreacion"])
    };

    public async Task<List<CategoryDto>> GetCategoriesAsync()
    {
        var result = new List<CategoryDto>();
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ListarCategorias", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new CategoryDto
            {
                IdCategoria = Convert.ToInt32(reader["IdCategoria"]),
                Nombre = reader["Nombre"].ToString() ?? string.Empty,
                Descripcion = reader["Descripcion"] != DBNull.Value ? reader["Descripcion"].ToString() ?? string.Empty : string.Empty
            });
        }
        return result;
    }

    public async Task<List<ProductDto>> GetActiveProductsAsync(int? categoriaId, string? nombre, int? vendedorId = null)
    {
        var result = new List<ProductDto>();
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ListarProductosActivos", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdCategoria", categoriaId.HasValue ? categoriaId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@Nombre", string.IsNullOrWhiteSpace(nombre) ? DBNull.Value : nombre);
        cmd.Parameters.AddWithValue("@IdVendedor", vendedorId.HasValue ? vendedorId.Value : DBNull.Value);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(MapProduct(reader));
        }
        return result;
    }

    public async Task<ProductDto?> GetProductByIdAsync(int idProducto)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ObtenerProductoPorId", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdProducto", idProducto);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return MapProduct(reader);
    }

    public async Task<(bool Success, string Message, ProductDto? Product)> CreateProductAsync(
        ProductUpsertRequest request, int idVendedor)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_CrearProducto", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@Nombre", request.Nombre.Trim());
        cmd.Parameters.AddWithValue("@Descripcion", request.Descripcion.Trim());
        cmd.Parameters.AddWithValue("@Precio", request.Precio);
        cmd.Parameters.AddWithValue("@Stock", request.Stock);
        cmd.Parameters.AddWithValue("@ImagenUrl", string.IsNullOrWhiteSpace(request.ImagenUrl) ? DBNull.Value : request.ImagenUrl.Trim());
        cmd.Parameters.AddWithValue("@IdCategoria", request.IdCategoria);
        cmd.Parameters.AddWithValue("@IdVendedor", idVendedor);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (false, "Error al registrar el producto.", null);

        var ok = Convert.ToInt32(reader["Success"]) == 1;
        var msg = reader["Message"].ToString() ?? string.Empty;
        return ok ? (true, msg, MapProduct(reader)) : (false, msg, null);
    }

    public async Task<(int StatusCode, string Message, ProductDto? Product)> UpdateProductAsync(
        int idProducto, ProductUpsertRequest request, int idUsuarioSolicitante, bool esAdmin)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ActualizarProducto", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdProducto", idProducto);
        cmd.Parameters.AddWithValue("@Nombre", request.Nombre.Trim());
        cmd.Parameters.AddWithValue("@Descripcion", request.Descripcion.Trim());
        cmd.Parameters.AddWithValue("@Precio", request.Precio);
        cmd.Parameters.AddWithValue("@Stock", request.Stock);
        cmd.Parameters.AddWithValue("@ImagenUrl", string.IsNullOrWhiteSpace(request.ImagenUrl) ? DBNull.Value : request.ImagenUrl.Trim());
        cmd.Parameters.AddWithValue("@IdCategoria", request.IdCategoria);
        cmd.Parameters.AddWithValue("@IdUsuarioSolicitante", idUsuarioSolicitante);
        cmd.Parameters.AddWithValue("@EsAdmin", esAdmin);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (500, "No se recibió respuesta del servidor.", null);

        var statusCode = Convert.ToInt32(reader["StatusCode"]);
        var msg = reader["Message"].ToString() ?? string.Empty;
        return statusCode == 200 ? (200, msg, MapProduct(reader)) : (statusCode, msg, null);
    }

    public async Task<(int StatusCode, string Message)> DeactivateProductAsync(
        int idProducto, int idUsuarioSolicitante, bool esAdmin)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_DesactivarProducto", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdProducto", idProducto);
        cmd.Parameters.AddWithValue("@IdUsuarioSolicitante", idUsuarioSolicitante);
        cmd.Parameters.AddWithValue("@EsAdmin", esAdmin);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (500, "No se recibió respuesta del servidor.");

        return (Convert.ToInt32(reader["StatusCode"]), reader["Message"].ToString() ?? string.Empty);
    }
}
