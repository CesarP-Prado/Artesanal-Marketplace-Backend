using System.Data;
using System.Text.Json;
using ArtesanalMarketplace.Api.Models;
using Microsoft.Data.SqlClient;

namespace ArtesanalMarketplace.Api.Database;

/// <summary>
/// Acceso a datos transaccional para pedidos, webhooks de pago, envíos y reportes de ventas.
/// </summary>
public class OrderRepository
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly SqlConnectionFactory _factory;

    public OrderRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<(int StatusCode, string Message, int IdPedido, decimal Total, decimal DescuentoAplicado, string Estado)> CreateOrderAsync(
        int idCliente,
        string direccionEnvio,
        decimal? latitud,
        decimal? longitud,
        string? metodoPagoResumen,
        decimal porcentajeDescuento,
        List<OrderItemRequest> items)
    {
        var itemsJson = JsonSerializer.Serialize(items, JsonOpts);

        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_CrearPedido", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdCliente", idCliente);
        cmd.Parameters.AddWithValue("@DireccionEnvio", direccionEnvio);
        cmd.Parameters.AddWithValue("@Latitud", latitud.HasValue ? latitud.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@Longitud", longitud.HasValue ? longitud.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@MetodoPagoResumen", string.IsNullOrWhiteSpace(metodoPagoResumen) ? DBNull.Value : metodoPagoResumen);
        cmd.Parameters.AddWithValue("@PorcentajeDescuento", porcentajeDescuento);
        cmd.Parameters.AddWithValue("@ItemsJson", itemsJson);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (500, "No se recibió respuesta al crear el pedido.", 0, 0m, 0m, string.Empty);

        var statusCode = Convert.ToInt32(reader["StatusCode"]);
        var msg = reader["Message"].ToString() ?? string.Empty;
        if (statusCode != 201)
            return (statusCode, msg, 0, 0m, 0m, string.Empty);

        return (
            201,
            msg,
            Convert.ToInt32(reader["IdPedido"]),
            Convert.ToDecimal(reader["Total"]),
            Convert.ToDecimal(reader["DescuentoAplicado"]),
            reader["Estado"].ToString() ?? "Pendiente"
        );
    }

    public async Task UpdatePaymentMetadataAsync(int idPedido, string referenciaPago, string urlPago)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ActualizarPagoPedido", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdPedido", idPedido);
        cmd.Parameters.AddWithValue("@ReferenciaPago", referenciaPago);
        cmd.Parameters.AddWithValue("@UrlPago", urlPago);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<(int StatusCode, string Message, int IdCliente, decimal Total, string Estado)> ProcessWebhookAsync(
        int idPedido, string referenciaPago, string estadoNuevo)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ProcesarWebhookPago", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdPedido", idPedido);
        cmd.Parameters.AddWithValue("@ReferenciaPago", referenciaPago);
        cmd.Parameters.AddWithValue("@EstadoNuevo", estadoNuevo);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (500, "No se pudo procesar el webhook.", 0, 0m, string.Empty);

        var statusCode = Convert.ToInt32(reader["StatusCode"]);
        var msg = reader["Message"].ToString() ?? string.Empty;
        if (statusCode != 200)
            return (statusCode, msg, 0, 0m, string.Empty);

        return (
            200,
            msg,
            Convert.ToInt32(reader["IdCliente"]),
            Convert.ToDecimal(reader["Total"]),
            reader["Estado"].ToString() ?? string.Empty
        );
    }

    public async Task<(int StatusCode, string Message)> UpdateShippingStatusAsync(
        int idPedido, string estadoEnvio, int idUsuarioSolicitante, bool esAdmin)
    {
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ActualizarEstadoEnvio", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdPedido", idPedido);
        cmd.Parameters.AddWithValue("@EstadoEnvio", estadoEnvio);
        cmd.Parameters.AddWithValue("@IdUsuarioSolicitante", idUsuarioSolicitante);
        cmd.Parameters.AddWithValue("@EsAdmin", esAdmin);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        return (Convert.ToInt32(reader["StatusCode"]), reader["Message"].ToString() ?? string.Empty);
    }

    public async Task<List<OrderDto>> GetClientOrdersAsync(int idCliente)
    {
        var ordersMap = new Dictionary<int, OrderDto>();

        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ObtenerPedidosCliente", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdCliente", idCliente);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var idPedido = Convert.ToInt32(reader["IdPedido"]);
            if (!ordersMap.TryGetValue(idPedido, out var order))
            {
                order = new OrderDto
                {
                    IdPedido = idPedido,
                    DireccionEnvio = reader["DireccionEnvio"].ToString() ?? string.Empty,
                    Latitud = reader["Latitud"] != DBNull.Value ? Convert.ToDecimal(reader["Latitud"]) : null,
                    Longitud = reader["Longitud"] != DBNull.Value ? Convert.ToDecimal(reader["Longitud"]) : null,
                    Fecha = Convert.ToDateTime(reader["Fecha"]),
                    Estado = reader["Estado"].ToString() ?? string.Empty,
                    EstadoEnvio = reader["EstadoEnvio"].ToString() ?? string.Empty,
                    MetodoPagoResumen = reader["MetodoPagoResumen"] != DBNull.Value ? reader["MetodoPagoResumen"].ToString() : null,
                    DescuentoAplicado = Convert.ToDecimal(reader["DescuentoAplicado"]),
                    Total = Convert.ToDecimal(reader["Total"]),
                    ReferenciaPago = reader["ReferenciaPago"] != DBNull.Value ? reader["ReferenciaPago"].ToString() : null,
                    UrlPago = reader["UrlPago"] != DBNull.Value ? reader["UrlPago"].ToString() : null
                };
                ordersMap[idPedido] = order;
            }

            order.Detalles.Add(new OrderDetailDto
            {
                IdDetalle = Convert.ToInt32(reader["IdDetalle"]),
                IdProducto = Convert.ToInt32(reader["IdProducto"]),
                NombreProducto = reader["NombreProducto"].ToString() ?? string.Empty,
                ImagenUrl = reader["ImagenUrl"] != DBNull.Value ? reader["ImagenUrl"].ToString() : null,
                Cantidad = Convert.ToInt32(reader["Cantidad"]),
                PrecioUnitario = Convert.ToDecimal(reader["PrecioUnitario"])
            });
        }

        return ordersMap.Values.ToList();
    }

    public async Task<List<VendorOrderSummaryDto>> GetVendorOrdersAsync(int? idVendedor)
    {
        var list = new List<VendorOrderSummaryDto>();
        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ListarOrdenesVendedor", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdVendedor", idVendedor.HasValue ? idVendedor.Value : DBNull.Value);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new VendorOrderSummaryDto
            {
                IdPedido = Convert.ToInt32(reader["IdPedido"]),
                Cliente = reader["Cliente"].ToString() ?? string.Empty,
                DireccionEnvio = reader["DireccionEnvio"].ToString() ?? string.Empty,
                Fecha = Convert.ToDateTime(reader["Fecha"]),
                Estado = reader["Estado"].ToString() ?? string.Empty,
                EstadoEnvio = reader["EstadoEnvio"].ToString() ?? string.Empty,
                Total = Convert.ToDecimal(reader["Total"])
            });
        }
        return list;
    }

    public async Task<SalesReportDto> GetVendorSalesReportAsync(int? idVendedor, DateTime? fechaInicio, DateTime? fechaFin)
    {
        var report = new SalesReportDto();

        await using var conn = _factory.CreateConnection();
        await using var cmd = new SqlCommand("dbo.sp_ReporteVentasVendedor", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdVendedor", idVendedor.HasValue ? idVendedor.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@FechaInicio", fechaInicio.HasValue ? fechaInicio.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@FechaFin", fechaFin.HasValue ? fechaFin.Value : DBNull.Value);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            report.TotalIngresos = Convert.ToDecimal(reader["TotalIngresos"]);
            report.OrdenesPagadas = Convert.ToInt32(reader["OrdenesPagadas"]);
            report.UnidadesVendidas = Convert.ToInt32(reader["UnidadesVendidas"]);
        }

        if (await reader.NextResultAsync())
        {
            while (await reader.ReadAsync())
            {
                report.ProductosTop.Add(new TopProductDto
                {
                    IdProducto = Convert.ToInt32(reader["IdProducto"]),
                    Nombre = reader["Nombre"].ToString() ?? string.Empty,
                    Unidades = Convert.ToInt32(reader["Unidades"]),
                    Ingresos = Convert.ToDecimal(reader["Ingresos"])
                });
            }
        }

        return report;
    }
}
