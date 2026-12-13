using System.Data;
using System.Text.Json;
using ArtesanalMarketplace.Api.Models;
using Microsoft.Data.SqlClient;

namespace ArtesanalMarketplace.Api.Database;

/// <summary>
/// Acceso a datos para catálogo, ficha detallada con galería, reseñas, preguntas y favoritos.
/// </summary>
public class ProductRepository
{
    private readonly SqlConnectionFactory _factory;

    public ProductRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    private static void PopulateBaseProduct(SqlDataReader reader, ProductDto dto)
    {
        dto.IdProducto = Convert.ToInt32(reader["IdProducto"]);
        dto.Nombre = reader["Nombre"].ToString() ?? string.Empty;
        dto.Descripcion = reader["Descripcion"] != DBNull.Value ? reader["Descripcion"].ToString() ?? string.Empty : string.Empty;
        dto.Precio = Convert.ToDecimal(reader["Precio"]);
        dto.PrecioAnterior = reader["PrecioAnterior"] != DBNull.Value ? Convert.ToDecimal(reader["PrecioAnterior"]) : null;
        dto.Stock = Convert.ToInt32(reader["Stock"]);
        dto.ImagenUrl = reader["ImagenUrl"] != DBNull.Value ? reader["ImagenUrl"].ToString() : null;
        dto.Materiales = reader["Materiales"] != DBNull.Value ? reader["Materiales"].ToString() : null;
        dto.Tecnica = reader["Tecnica"] != DBNull.Value ? reader["Tecnica"].ToString() : null;
        dto.Origen = reader["Origen"] != DBNull.Value ? reader["Origen"].ToString() : null;
        dto.EnvioGratis = Convert.ToBoolean(reader["EnvioGratis"]);
        dto.TiempoEnvio = reader["TiempoEnvio"].ToString() ?? "Llega en 2-4 días";
        dto.Activo = Convert.ToBoolean(reader["Activo"]);
        dto.IdCategoria = Convert.ToInt32(reader["IdCategoria"]);
        dto.Categoria = reader["Categoria"].ToString() ?? string.Empty;
        dto.IdVendedor = Convert.ToInt32(reader["IdVendedor"]);
        dto.Vendedor = reader["Vendedor"].ToString() ?? string.Empty;
        dto.CiudadVendedor = reader["CiudadVendedor"].ToString() ?? "México";
        dto.VendedorVerificado = Convert.ToBoolean(reader["VendedorVerificado"]);
        dto.FechaCreacion = Convert.ToDateTime(reader["FechaCreacion"]);
        dto.CalificacionPromedio = Convert.ToDecimal(reader["CalificacionPromedio"]);
        dto.TotalResenas = Convert.ToInt32(reader["TotalResenas"]);
        dto.TotalVendidos = Convert.ToInt32(reader["TotalVendidos"]);
    }

    private static ProductDto MapProduct(SqlDataReader reader)
    {
        var dto = new ProductDto();
        PopulateBaseProduct(reader, dto);
        return dto;
    }

    public async Task<List<CategoryDto>> GetCategoriesAsync()
    {
        var result = new List<CategoryDto>();
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ListarCategorias", conn) { CommandType = CommandType.StoredProcedure };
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

    public async Task<List<ProductDto>> GetActiveProductsAsync(
        int? categoriaId, string? nombre, int? vendedorId = null, string? orden = null)
    {
        var result = new List<ProductDto>();
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ListarProductosActivos", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@IdCategoria", categoriaId.HasValue ? categoriaId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@Nombre", string.IsNullOrWhiteSpace(nombre) ? DBNull.Value : nombre);
        cmd.Parameters.AddWithValue("@IdVendedor", vendedorId.HasValue ? vendedorId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@Orden", string.IsNullOrWhiteSpace(orden) ? DBNull.Value : orden);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(MapProduct(reader));
        }
        return result;
    }

    public async Task<ProductDetailDto?> GetProductDetailAsync(int idProducto)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ObtenerProductoPorId", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@IdProducto", idProducto);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        var detail = new ProductDetailDto();
        PopulateBaseProduct(reader, detail);

        if (await reader.NextResultAsync())
        {
            while (await reader.ReadAsync())
            {
                var url = reader["UrlImagen"].ToString();
                if (!string.IsNullOrWhiteSpace(url))
                    detail.Imagenes.Add(url);
            }
        }
        if (detail.Imagenes.Count == 0 && !string.IsNullOrWhiteSpace(detail.ImagenUrl))
        {
            detail.Imagenes.Add(detail.ImagenUrl);
        }

        if (await reader.NextResultAsync())
        {
            while (await reader.ReadAsync())
            {
                detail.Resenas.Add(new ProductReviewDto
                {
                    IdResena = Convert.ToInt32(reader["IdResena"]),
                    IdUsuario = Convert.ToInt32(reader["IdUsuario"]),
                    Autor = reader["Autor"].ToString() ?? string.Empty,
                    Calificacion = Convert.ToInt32(reader["Calificacion"]),
                    Titulo = reader["Titulo"] != DBNull.Value ? reader["Titulo"].ToString() : null,
                    Comentario = reader["Comentario"].ToString() ?? string.Empty,
                    Fecha = Convert.ToDateTime(reader["Fecha"])
                });
            }
        }

        if (await reader.NextResultAsync())
        {
            while (await reader.ReadAsync())
            {
                detail.Preguntas.Add(new ProductQuestionDto
                {
                    IdPregunta = Convert.ToInt32(reader["IdPregunta"]),
                    IdUsuario = Convert.ToInt32(reader["IdUsuario"]),
                    Autor = reader["Autor"].ToString() ?? string.Empty,
                    Pregunta = reader["Pregunta"].ToString() ?? string.Empty,
                    Respuesta = reader["Respuesta"] != DBNull.Value ? reader["Respuesta"].ToString() : null,
                    FechaPregunta = Convert.ToDateTime(reader["FechaPregunta"]),
                    FechaRespuesta = reader["FechaRespuesta"] != DBNull.Value ? Convert.ToDateTime(reader["FechaRespuesta"]) : null
                });
            }
        }

        return detail;
    }

    public async Task<(bool Success, string Message, ProductDto? Product)> CreateProductAsync(
        ProductUpsertRequest request, int idVendedor)
    {
        var mainImg = request.ImagenUrl?.Trim();
        var gallery = request.ImagenesUrls?.Where(u => !string.IsNullOrWhiteSpace(u)).Select(u => u.Trim()).ToList() ?? new List<string>();
        if (string.IsNullOrWhiteSpace(mainImg) && gallery.Count > 0)
            mainImg = gallery[0];
        if (!string.IsNullOrWhiteSpace(mainImg) && gallery.Count == 0)
            gallery.Add(mainImg);

        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_CrearProducto", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@Nombre", request.Nombre.Trim());
        cmd.Parameters.AddWithValue("@Descripcion", request.Descripcion.Trim());
        cmd.Parameters.AddWithValue("@Precio", request.Precio);
        cmd.Parameters.AddWithValue("@PrecioAnterior", request.PrecioAnterior.HasValue ? request.PrecioAnterior.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@Stock", request.Stock);
        cmd.Parameters.AddWithValue("@ImagenUrl", string.IsNullOrWhiteSpace(mainImg) ? DBNull.Value : mainImg);
        cmd.Parameters.AddWithValue("@Materiales", string.IsNullOrWhiteSpace(request.Materiales) ? DBNull.Value : request.Materiales.Trim());
        cmd.Parameters.AddWithValue("@Tecnica", string.IsNullOrWhiteSpace(request.Tecnica) ? DBNull.Value : request.Tecnica.Trim());
        cmd.Parameters.AddWithValue("@Origen", string.IsNullOrWhiteSpace(request.Origen) ? DBNull.Value : request.Origen.Trim());
        cmd.Parameters.AddWithValue("@EnvioGratis", request.EnvioGratis);
        cmd.Parameters.AddWithValue("@IdCategoria", request.IdCategoria);
        cmd.Parameters.AddWithValue("@IdVendedor", idVendedor);
        cmd.Parameters.AddWithValue("@ImagenesJson", gallery.Count > 0 ? JsonSerializer.Serialize(gallery) : DBNull.Value);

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
        var mainImg = request.ImagenUrl?.Trim();
        var gallery = request.ImagenesUrls?.Where(u => !string.IsNullOrWhiteSpace(u)).Select(u => u.Trim()).ToList();

        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ActualizarProducto", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@IdProducto", idProducto);
        cmd.Parameters.AddWithValue("@Nombre", request.Nombre.Trim());
        cmd.Parameters.AddWithValue("@Descripcion", request.Descripcion.Trim());
        cmd.Parameters.AddWithValue("@Precio", request.Precio);
        cmd.Parameters.AddWithValue("@PrecioAnterior", request.PrecioAnterior.HasValue ? request.PrecioAnterior.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@Stock", request.Stock);
        cmd.Parameters.AddWithValue("@ImagenUrl", string.IsNullOrWhiteSpace(mainImg) ? DBNull.Value : mainImg);
        cmd.Parameters.AddWithValue("@Materiales", string.IsNullOrWhiteSpace(request.Materiales) ? DBNull.Value : request.Materiales.Trim());
        cmd.Parameters.AddWithValue("@Tecnica", string.IsNullOrWhiteSpace(request.Tecnica) ? DBNull.Value : request.Tecnica.Trim());
        cmd.Parameters.AddWithValue("@Origen", string.IsNullOrWhiteSpace(request.Origen) ? DBNull.Value : request.Origen.Trim());
        cmd.Parameters.AddWithValue("@EnvioGratis", request.EnvioGratis);
        cmd.Parameters.AddWithValue("@IdCategoria", request.IdCategoria);
        cmd.Parameters.AddWithValue("@IdUsuarioSolicitante", idUsuarioSolicitante);
        cmd.Parameters.AddWithValue("@EsAdmin", esAdmin);
        cmd.Parameters.AddWithValue("@ImagenesJson", gallery is not null && gallery.Count > 0 ? JsonSerializer.Serialize(gallery) : DBNull.Value);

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
        await using var cmd = new SqlCommand("dbo.sp_DesactivarProducto", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@IdProducto", idProducto);
        cmd.Parameters.AddWithValue("@IdUsuarioSolicitante", idUsuarioSolicitante);
        cmd.Parameters.AddWithValue("@EsAdmin", esAdmin);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (500, "No se recibió respuesta del servidor.");

        return (Convert.ToInt32(reader["StatusCode"]), reader["Message"].ToString() ?? string.Empty);
    }

    public async Task<(int StatusCode, string Message, ProductReviewDto? Review)> AddReviewAsync(
        int idProducto, int idUsuario, CreateReviewRequest request)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_AgregarResena", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@IdProducto", idProducto);
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);
        cmd.Parameters.AddWithValue("@Calificacion", request.Calificacion);
        cmd.Parameters.AddWithValue("@Titulo", string.IsNullOrWhiteSpace(request.Titulo) ? DBNull.Value : request.Titulo.Trim());
        cmd.Parameters.AddWithValue("@Comentario", request.Comentario.Trim());

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        var status = Convert.ToInt32(reader["StatusCode"]);
        var msg = reader["Message"].ToString() ?? string.Empty;
        if (status != 201)
            return (status, msg, null);

        return (201, msg, new ProductReviewDto
        {
            IdResena = Convert.ToInt32(reader["IdResena"]),
            IdUsuario = Convert.ToInt32(reader["IdUsuario"]),
            Autor = reader["Autor"].ToString() ?? string.Empty,
            Calificacion = Convert.ToInt32(reader["Calificacion"]),
            Titulo = reader["Titulo"] != DBNull.Value ? reader["Titulo"].ToString() : null,
            Comentario = reader["Comentario"].ToString() ?? string.Empty,
            Fecha = Convert.ToDateTime(reader["Fecha"])
        });
    }

    public async Task<(int StatusCode, string Message, ProductQuestionDto? Question)> AddQuestionAsync(
        int idProducto, int idUsuario, string pregunta)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_AgregarPreguntaProducto", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@IdProducto", idProducto);
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);
        cmd.Parameters.AddWithValue("@Pregunta", pregunta.Trim());

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        var status = Convert.ToInt32(reader["StatusCode"]);
        var msg = reader["Message"].ToString() ?? string.Empty;
        if (status != 201)
            return (status, msg, null);

        return (201, msg, new ProductQuestionDto
        {
            IdPregunta = Convert.ToInt32(reader["IdPregunta"]),
            IdUsuario = Convert.ToInt32(reader["IdUsuario"]),
            Autor = reader["Autor"].ToString() ?? string.Empty,
            Pregunta = reader["Pregunta"].ToString() ?? string.Empty,
            Respuesta = null,
            FechaPregunta = Convert.ToDateTime(reader["FechaPregunta"])
        });
    }

    public async Task<(int StatusCode, string Message, ProductQuestionDto? Question)> AnswerQuestionAsync(
        int idPregunta, int idUsuarioSolicitante, bool esAdmin, string respuesta)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ResponderPreguntaProducto", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@IdPregunta", idPregunta);
        cmd.Parameters.AddWithValue("@IdUsuarioSolicitante", idUsuarioSolicitante);
        cmd.Parameters.AddWithValue("@EsAdmin", esAdmin);
        cmd.Parameters.AddWithValue("@Respuesta", respuesta.Trim());

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        var status = Convert.ToInt32(reader["StatusCode"]);
        var msg = reader["Message"].ToString() ?? string.Empty;
        if (status != 200)
            return (status, msg, null);

        return (200, msg, new ProductQuestionDto
        {
            IdPregunta = Convert.ToInt32(reader["IdPregunta"]),
            IdUsuario = Convert.ToInt32(reader["IdUsuario"]),
            Autor = reader["Autor"].ToString() ?? string.Empty,
            Pregunta = reader["Pregunta"].ToString() ?? string.Empty,
            Respuesta = reader["Respuesta"] != DBNull.Value ? reader["Respuesta"].ToString() : null,
            FechaPregunta = Convert.ToDateTime(reader["FechaPregunta"]),
            FechaRespuesta = reader["FechaRespuesta"] != DBNull.Value ? Convert.ToDateTime(reader["FechaRespuesta"]) : null
        });
    }

    public async Task<List<ProductDto>> GetFavoritesAsync(int idUsuario)
    {
        var result = new List<ProductDto>();
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ListarFavoritos", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(MapProduct(reader));
        }
        return result;
    }

    public async Task<(int StatusCode, string Message)> ToggleFavoriteAsync(int idUsuario, int idProducto, bool agregar)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ToggleFavorito", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);
        cmd.Parameters.AddWithValue("@IdProducto", idProducto);
        cmd.Parameters.AddWithValue("@Agregar", agregar);
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        return (Convert.ToInt32(reader["StatusCode"]), reader["Message"].ToString() ?? string.Empty);
    }
}
