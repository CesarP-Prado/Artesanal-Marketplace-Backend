using ArtesanalMarketplace.Api.Models;
using ArtesanalMarketplace.Api.Security;
using Microsoft.Data.SqlClient;

namespace ArtesanalMarketplace.Api.Database;

/// <summary>
/// Inicializa usuarios demo, catálogo multi-imagen, reseñas, preguntas, direcciones, tarjetas y un pedido ejemplo.
/// </summary>
public class DatabaseSeeder
{
    private readonly SqlConnectionFactory _factory;
    private readonly AuthRepository _authRepo;
    private readonly ProductRepository _productRepo;
    private readonly OrderRepository _orderRepo;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        SqlConnectionFactory factory,
        AuthRepository authRepo,
        ProductRepository productRepo,
        OrderRepository orderRepo,
        ILogger<DatabaseSeeder> logger)
    {
        _factory = factory;
        _authRepo = authRepo;
        _productRepo = productRepo;
        _orderRepo = orderRepo;
        _logger = logger;
    }

    public async Task SeedIfEmptyAsync()
    {
        try
        {
            await using var conn = _factory.CreateConnection();
            await conn.OpenAsync();
            await using var checkCmd = new SqlCommand("SELECT COUNT(1) FROM dbo.Usuarios", conn);
            var userCount = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
            if (userCount > 0)
                return;

            var (_, _, admin) = await _authRepo.RegisterUserAsync(
                "Administrador General", "admin@artesanal.mx", PasswordHasher.Hash("Admin123!"), "Administrador",
                "Moderación y verificación de talleres artesanales.", "Tijuana, B.C.");
            var (_, _, vendedor1) = await _authRepo.RegisterUserAsync(
                "Taller Barro y Copal Oaxaca", "vendedor@artesanal.mx", PasswordHasher.Hash("Vendedor123!"), "Vendedor",
                "Colectivo familiar de tercera generación especializado en barro negro bruñido, talavera y alebrijes tallados en copal.",
                "Oaxaca de Juárez, Oax.");
            var (_, _, vendedor2) = await _authRepo.RegisterUserAsync(
                "Manos Textiles de Chiapas", "textiles@artesanal.mx", PasswordHasher.Hash("Vendedor123!"), "Vendedor",
                "Maestras tejedoras en telar de cintura y pedal usando algodón orgánico y tintes botánicos naturales.",
                "San Cristóbal de las Casas, Chis.");
            var (_, _, cliente) = await _authRepo.RegisterUserAsync(
                "Cesar Prado (Cliente)", "cliente@artesanal.mx", PasswordHasher.Hash("Cliente123!"), "Cliente",
                null, "Tijuana, B.C.");

            if (vendedor1 is null || vendedor2 is null || cliente is null)
                return;

            var seedProducts = new List<(ProductUpsertRequest Req, int VendorId)>
            {
                (new ProductUpsertRequest
                {
                    Nombre = "Vasija de barro negro bruñido",
                    Descripcion = "Pieza ceremonial elaborada y bruñida a mano con piedra de cuarzo en San Bartolo Coyotepec, cocción tradicional en horno subterráneo.",
                    Precio = 480.00m,
                    PrecioAnterior = 590.00m,
                    Stock = 14,
                    IdCategoria = 1,
                    Materiales = "Barro negro mineral de Oaxaca",
                    Tecnica = "Modelado a mano y bruñido en cuarzo",
                    Origen = "San Bartolo Coyotepec, Oaxaca",
                    EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1578749556568-bc2c40e68b61?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new()
                    {
                        "https://images.unsplash.com/photo-1578749556568-bc2c40e68b61?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1565193566173-7a0ee3dbe261?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1610701596007-11502861dcfa?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor1.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Juego de tazas Talavera cobalto",
                    Descripcion = "Par de tazas esmaltadas en azul cobalto mineral con técnica poblana certificada de doble cocción.",
                    Precio = 650.00m,
                    PrecioAnterior = 780.00m,
                    Stock = 10,
                    IdCategoria = 1,
                    Materiales = "Cerámica vidriada sin plomo",
                    Tecnica = "Pincelado a mano sobre esmalte blanco",
                    Origen = "Puebla, Puebla",
                    EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1514228742587-6b1558fcca3d?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new()
                    {
                        "https://images.unsplash.com/photo-1514228742587-6b1558fcca3d?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1517701604599-bb29b565090c?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor1.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Rebozo tradicional tejido en telar",
                    Descripcion = "Rebozo de algodón mercerizado teñido con grana cochinilla y añil natural, con rapacejo anudado a mano.",
                    Precio = 1250.00m,
                    PrecioAnterior = 1490.00m,
                    Stock = 6,
                    IdCategoria = 2,
                    Materiales = "Algodón 100% orgánico y tintes naturales",
                    Tecnica = "Telar de pedal tradicional y empuntado manual",
                    Origen = "San Cristóbal, Chiapas",
                    EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1606760227091-3dd870d97f1d?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new()
                    {
                        "https://images.unsplash.com/photo-1606760227091-3dd870d97f1d?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1528459801416-a9e53bbf4e17?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor2.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Camino de mesa floral bordado",
                    Descripcion = "Bordado multicolor hecho a mano sobre manta cruda de 1.80 metros, ideal para comedor artesanal.",
                    Precio = 790.00m,
                    Stock = 9,
                    IdCategoria = 2,
                    Materiales = "Manta cruda e hilos de algodón",
                    Tecnica = "Bordado de punto satinado a mano",
                    Origen = "Zinacantán, Chiapas",
                    EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1584100936595-c0654b55a2e2?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new()
                    {
                        "https://images.unsplash.com/photo-1584100936595-c0654b55a2e2?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1616486338812-3dadae4b4ace?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor2.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Alebrije Jaguar tallado en copal",
                    Descripcion = "Pieza única de colección tallada en una sola rama de madera de copal y decorada punto por punto con pincel fino.",
                    Precio = 1450.00m,
                    PrecioAnterior = 1750.00m,
                    Stock = 4,
                    IdCategoria = 3,
                    Materiales = "Madera de copal curada y pintura acrílica",
                    Tecnica = "Talla directa y punteado zapoteca",
                    Origen = "San Martín Tilcajete, Oaxaca",
                    EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1513519245088-0e12902e5a38?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new()
                    {
                        "https://images.unsplash.com/photo-1513519245088-0e12902e5a38?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1544967082-d9d25d867d66?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor1.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Collar de filigrana en plata .925",
                    Descripcion = "Dije artesanal elaborado con hilos finos de plata ley .925 entrelazados a mano y cadena incluida.",
                    Precio = 980.00m,
                    Stock = 8,
                    IdCategoria = 4,
                    Materiales = "Plata mexicana ley .925",
                    Tecnica = "Filigrana tradicional tejida a mano",
                    Origen = "Taxco, Guerrero",
                    EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1515562141207-7a88fb7ce338?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new()
                    {
                        "https://images.unsplash.com/photo-1515562141207-7a88fb7ce338?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1599643478518-a784e5dc4c8f?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor2.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Canasta tejida en palma natural",
                    Descripcion = "Cesta multiusos tejida con palma natural secada al sol, con asas reforzadas de gran resistencia.",
                    Precio = 340.00m,
                    Stock = 20,
                    IdCategoria = 5,
                    Materiales = "Fibra de palma silvestre",
                    Tecnica = "Tejido trenzado en espiral",
                    Origen = "Mixteca Oaxaqueña",
                    EnvioGratis = false,
                    ImagenUrl = "https://images.unsplash.com/photo-1590736969955-71cc94901144?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new()
                    {
                        "https://images.unsplash.com/photo-1590736969955-71cc94901144?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor1.IdUsuario)
            };

            var createdIds = new List<int>();
            foreach (var (req, vid) in seedProducts)
            {
                var (_, _, p) = await _productRepo.CreateProductAsync(req, vid);
                if (p is not null) createdIds.Add(p.IdProducto);
            }

            // Reseñas y Preguntas iniciales para enriquecer las fichas
            if (createdIds.Count >= 3)
            {
                await _productRepo.AddReviewAsync(createdIds[0], cliente.IdUsuario, new CreateReviewRequest
                {
                    Calificacion = 5,
                    Titulo = "Acabado espectacular y empaque seguro",
                    Comentario = "El brillo del barro negro se ve increíble en persona. Llegó muy bien protegida en caja doble."
                });
                await _productRepo.AddReviewAsync(createdIds[2], cliente.IdUsuario, new CreateReviewRequest
                {
                    Calificacion = 5,
                    Titulo = "Colores naturales hermosos",
                    Comentario = "La textura del algodón es súper suave y el tejido se nota completamente artesanal."
                });

                var (_, _, q1) = await _productRepo.AddQuestionAsync(createdIds[0], cliente.IdUsuario,
                    "¿Se puede usar con agua para flores naturales o es solo decorativa?");
                if (q1 is not null)
                {
                    await _productRepo.AnswerQuestionAsync(q1.IdPregunta, vendedor1.IdUsuario, false,
                        "¡Hola! Sí resiste agua sin problema gracias al bruñido sellado, solo recomendamos secar la base si va sobre madera.");
                }
            }

            // Dirección y tarjeta masked demo para el cliente
            await _authRepo.CreateAddressAsync(
                cliente.IdUsuario,
                "Casa Tijuana",
                "Av. Revolución 1020, Zona Centro, Tijuana, B.C.",
                "Portón café frente a la plaza",
                32.533500m,
                -117.038200m);

            await _authRepo.CreateCardAsync(cliente.IdUsuario, new CreateCardRequest
            {
                Alias = "Visa Débito Principal",
                Titular = "Cesar Enrique Prado Prado",
                Marca = "Visa",
                Ultimos4 = "4242",
                Expiracion = "09/29"
            });

            // Pedido pagado inicial para que el reporte de vendedor y Mis Pedidos muestren historial real
            if (createdIds.Count > 0)
            {
                var order = await _orderRepo.CreateOrderAsync(
                    cliente.IdUsuario,
                    "Av. Revolución 1020, Zona Centro, Tijuana, B.C.",
                    32.533500m,
                    -117.038200m,
                    "Visa •••• 4242",
                    0m,
                    new List<OrderItemRequest> { new() { IdProducto = createdIds[0], Cantidad = 1 } });

                if (order.StatusCode == 201)
                {
                    await _orderRepo.UpdatePaymentMetadataAsync(order.IdPedido, $"pay_{order.IdPedido}_seed", "https://pagos.ejemplo.test/demo");
                    await _orderRepo.ProcessWebhookAsync(order.IdPedido, $"pay_{order.IdPedido}_seed", "Pagado");
                }
            }

            _logger.LogInformation("Datos semilla v2 cargados correctamente (Admin={AdminOk}).", admin != null);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo ejecutar SeedIfEmptyAsync al iniciar.");
        }
    }
}
