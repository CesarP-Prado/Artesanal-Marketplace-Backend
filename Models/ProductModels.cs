using System.ComponentModel.DataAnnotations;

namespace ArtesanalMarketplace.Api.Models;

public class CategoryDto
{
    public int IdCategoria { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

public class ProductDto
{
    public int IdProducto { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public decimal? PrecioAnterior { get; set; }
    public int Stock { get; set; }
    public string? ImagenUrl { get; set; }
    public string? Materiales { get; set; }
    public string? Tecnica { get; set; }
    public string? Origen { get; set; }
    public bool EnvioGratis { get; set; } = true;
    public string TiempoEnvio { get; set; } = "Llega en 2-4 días";
    public bool Activo { get; set; }
    public int IdCategoria { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public int IdVendedor { get; set; }
    public string Vendedor { get; set; } = string.Empty;
    public string CiudadVendedor { get; set; } = string.Empty;
    public bool VendedorVerificado { get; set; }
    public DateTime FechaCreacion { get; set; }
    public decimal CalificacionPromedio { get; set; }
    public int TotalResenas { get; set; }
    public int TotalVendidos { get; set; }
}

public class ProductReviewDto
{
    public int IdResena { get; set; }
    public int IdUsuario { get; set; }
    public string Autor { get; set; } = string.Empty;
    public int Calificacion { get; set; }
    public string? Titulo { get; set; }
    public string Comentario { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
}

public class ProductQuestionDto
{
    public int IdPregunta { get; set; }
    public int IdUsuario { get; set; }
    public string Autor { get; set; } = string.Empty;
    public string Pregunta { get; set; } = string.Empty;
    public string? Respuesta { get; set; }
    public DateTime FechaPregunta { get; set; }
    public DateTime? FechaRespuesta { get; set; }
}

public class ProductDetailDto : ProductDto
{
    public List<string> Imagenes { get; set; } = new();
    public List<ProductReviewDto> Resenas { get; set; } = new();
    public List<ProductQuestionDto> Preguntas { get; set; } = new();
}

public class ProductUpsertRequest
{
    [Required(ErrorMessage = "El nombre del producto es obligatorio.")]
    [MaxLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(800)]
    public string Descripcion { get; set; } = string.Empty;

    [Range(0.01, 1000000, ErrorMessage = "El precio debe ser mayor a cero.")]
    public decimal Precio { get; set; }

    public decimal? PrecioAnterior { get; set; }

    [Range(0, 100000, ErrorMessage = "El stock no puede ser negativo.")]
    public int Stock { get; set; }

    [MaxLength(350)]
    public string? ImagenUrl { get; set; }

    [MaxLength(200)]
    public string? Materiales { get; set; }

    [MaxLength(200)]
    public string? Tecnica { get; set; }

    [MaxLength(120)]
    public string? Origen { get; set; }

    public bool EnvioGratis { get; set; } = true;

    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una categoría válida.")]
    public int IdCategoria { get; set; }

    public List<string>? ImagenesUrls { get; set; }
}

public class CreateReviewRequest
{
    [Range(1, 5, ErrorMessage = "La calificación debe estar entre 1 y 5 estrellas.")]
    public int Calificacion { get; set; }

    [MaxLength(120)]
    public string? Titulo { get; set; }

    [Required(ErrorMessage = "El comentario es obligatorio.")]
    [MinLength(4), MaxLength(600)]
    public string Comentario { get; set; } = string.Empty;
}

public class CreateQuestionRequest
{
    [Required(ErrorMessage = "La pregunta es obligatoria.")]
    [MinLength(4), MaxLength(400)]
    public string Pregunta { get; set; } = string.Empty;
}

public class AnswerQuestionRequest
{
    [Required(ErrorMessage = "La respuesta es obligatoria.")]
    [MinLength(2), MaxLength(400)]
    public string Respuesta { get; set; } = string.Empty;
}
