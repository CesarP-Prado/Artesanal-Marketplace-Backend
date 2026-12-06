using System.ComponentModel.DataAnnotations;

namespace ArtesanalMarketplace.Api.Models;

public class OrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int IdProducto { get; set; }

    [Range(1, 1000)]
    public int Cantidad { get; set; }
}

public class CreateOrderRequest
{
    [Required(ErrorMessage = "La dirección de envío es obligatoria.")]
    [MinLength(6, ErrorMessage = "Proporciona una dirección de envío más detallada.")]
    [MaxLength(250)]
    public string DireccionEnvio { get; set; } = string.Empty;

    [Required]
    [MinLength(1, ErrorMessage = "El pedido debe incluir al menos un producto.")]
    public List<OrderItemRequest> Items { get; set; } = new();
}

public class CreateOrderResponse
{
    public int IdPedido { get; set; }
    public string Estado { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string DireccionNormalizada { get; set; } = string.Empty;
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public string ReferenciaPago { get; set; } = string.Empty;
    public string UrlPago { get; set; } = string.Empty;
}

public class OrderDetailDto
{
    public int IdDetalle { get; set; }
    public int IdProducto { get; set; }
    public string NombreProducto { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
}

public class OrderDto
{
    public int IdPedido { get; set; }
    public string DireccionEnvio { get; set; } = string.Empty;
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public DateTime Fecha { get; set; }
    public string Estado { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string? ReferenciaPago { get; set; }
    public string? UrlPago { get; set; }
    public List<OrderDetailDto> Detalles { get; set; } = new();
}

public class TopProductDto
{
    public int IdProducto { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Unidades { get; set; }
    public decimal Ingresos { get; set; }
}

public class SalesReportDto
{
    public decimal TotalIngresos { get; set; }
    public int OrdenesPagadas { get; set; }
    public int UnidadesVendidas { get; set; }
    public List<TopProductDto> ProductosTop { get; set; } = new();
}

public class PaymentWebhookRequest
{
    [Required]
    public int IdPedido { get; set; }

    public string ReferenciaPago { get; set; } = string.Empty;

    [Required]
    public string Estado { get; set; } = string.Empty;
}

public class SimulateCheckoutRequest
{
    [Required]
    public int IdPedido { get; set; }

    public bool Aprobar { get; set; } = true;
}
