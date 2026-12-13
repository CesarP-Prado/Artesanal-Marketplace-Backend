using ArtesanalMarketplace.Api.Models;
using ArtesanalMarketplace.Api.Security;
using Microsoft.Data.SqlClient;

namespace ArtesanalMarketplace.Api.Database;

/// <summary>
/// Inicializa usuarios demo, 5 talleres artesanales, 14 productos multi-imagen, reseñas, Q&amp;A y pedidos.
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

            var (_, _, vendedor3) = await _authRepo.RegisterUserAsync(
                "Platería Filigrana Taxco", "plateria@artesanal.mx", PasswordHasher.Hash("Vendedor123!"), "Vendedor",
                "Orfebres certificados en plata ley .925 con diseños contemporáneos y tradición taxqueña.",
                "Taxco de Alarcón, Gro.");

            var (_, _, vendedor4) = await _authRepo.RegisterUserAsync(
                "Arte en Palma y Madera Michoacán", "palma@artesanal.mx", PasswordHasher.Hash("Vendedor123!"), "Vendedor",
                "Piezas utilitarias y decorativas elaboradas con palma trenzada, laca y madera tallada de Pátzcuaro.",
                "Pátzcuaro, Mich.");

            var (_, _, cliente1) = await _authRepo.RegisterUserAsync(
                "Cesar Prado (Cliente)", "cliente@artesanal.mx", PasswordHasher.Hash("Cliente123!"), "Cliente",
                null, "Tijuana, B.C.");

            var (_, _, cliente2) = await _authRepo.RegisterUserAsync(
                "Sofía Méndez", "sofia@cliente.mx", PasswordHasher.Hash("Cliente123!"), "Cliente",
                null, "Guadalajara, Jal.");

            var (_, _, cliente3) = await _authRepo.RegisterUserAsync(
                "Diego Morales", "diego@cliente.mx", PasswordHasher.Hash("Cliente123!"), "Cliente",
                null, "Monterrey, N.L.");

            if (vendedor1 is null || vendedor2 is null || vendedor3 is null || vendedor4 is null ||
                cliente1 is null || cliente2 is null || cliente3 is null)
                return;

            var seedProducts = new List<(ProductUpsertRequest Req, int VendorId)>
            {
                // Alfarería (Cat 1)
                (new ProductUpsertRequest
                {
                    Nombre = "Vasija de barro negro bruñido",
                    Descripcion = "Pieza ceremonial elaborada y bruñida a mano con piedra de cuarzo en San Bartolo Coyotepec, cocción tradicional en horno subterráneo.",
                    Precio = 480.00m, PrecioAnterior = 590.00m, Stock = 14, IdCategoria = 1,
                    Materiales = "Barro negro mineral de Oaxaca", Tecnica = "Modelado a mano y bruñido en cuarzo", Origen = "San Bartolo Coyotepec, Oaxaca", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1578749556568-bc2c40e68b61?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1578749556568-bc2c40e68b61?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1565193566173-7a0ee3dbe261?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1610701596007-11502861dcfa?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor1.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Juego de tazas Talavera cobalto",
                    Descripcion = "Par de tazas esmaltadas en azul cobalto mineral con técnica poblana certificada de doble cocción.",
                    Precio = 650.00m, PrecioAnterior = 780.00m, Stock = 10, IdCategoria = 1,
                    Materiales = "Cerámica vidriada sin plomo", Tecnica = "Pincelado a mano sobre esmalte blanco", Origen = "Puebla, Puebla", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1514228742587-6b1558fcca3d?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1514228742587-6b1558fcca3d?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1517701604599-bb29b565090c?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor1.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Árbol de la Vida policromado",
                    Descripcion = "Escultura tradicional de barro rojo modelada en detalles botánicos y pintada a mano con pigmentos minerales.",
                    Precio = 1150.00m, PrecioAnterior = 1390.00m, Stock = 7, IdCategoria = 1,
                    Materiales = "Barro rojo cocido y pigmentos naturales", Tecnica = "Modelado en pastillaje y policromía", Origen = "Metepec, Estado de México", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1565193566173-7a0ee3dbe261?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1565193566173-7a0ee3dbe261?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1578749556568-bc2c40e68b61?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor1.IdUsuario),

                // Textiles (Cat 2)
                (new ProductUpsertRequest
                {
                    Nombre = "Rebozo tradicional tejido en telar",
                    Descripcion = "Rebozo de algodón mercerizado teñido con grana cochinilla y añil natural, con rapacejo anudado a mano.",
                    Precio = 1250.00m, PrecioAnterior = 1490.00m, Stock = 6, IdCategoria = 2,
                    Materiales = "Algodón 100% orgánico y tintes naturales", Tecnica = "Telar de pedal tradicional y empuntado manual", Origen = "San Cristóbal, Chiapas", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1606760227091-3dd870d97f1d?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1606760227091-3dd870d97f1d?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1528459801416-a9e53bbf4e17?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor2.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Camino de mesa floral bordado",
                    Descripcion = "Bordado multicolor hecho a mano sobre manta cruda de 1.80 metros, ideal para comedor artesanal.",
                    Precio = 790.00m, Stock = 9, IdCategoria = 2,
                    Materiales = "Manta cruda e hilos de algodón", Tecnica = "Bordado de punto satinado a mano", Origen = "Zinacantán, Chiapas", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1584100936595-c0654b55a2e2?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1584100936595-c0654b55a2e2?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1616486338812-3dadae4b4ace?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor2.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Tapete de lana teñida con añil",
                    Descripcion = "Tapete tejido a mano en Teotitlán del Valle con lana virgen de borrego y diseños geométricos zapotecas.",
                    Precio = 2150.00m, PrecioAnterior = 2500.00m, Stock = 5, IdCategoria = 2,
                    Materiales = "Lana virgen 100% e índigo natural", Tecnica = "Tejido en telar de pedal de madera", Origen = "Teotitlán del Valle, Oaxaca", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1528459801416-a9e53bbf4e17?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1528459801416-a9e53bbf4e17?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1606760227091-3dd870d97f1d?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor2.IdUsuario),

                // Madera Tallada (Cat 3)
                (new ProductUpsertRequest
                {
                    Nombre = "Alebrije Jaguar tallado en copal",
                    Descripcion = "Pieza única de colección tallada en una sola rama de madera de copal y decorada punto por punto con pincel fino.",
                    Precio = 1450.00m, PrecioAnterior = 1750.00m, Stock = 4, IdCategoria = 3,
                    Materiales = "Madera de copal curada y pintura acrílica", Tecnica = "Talla directa y punteado zapoteca", Origen = "San Martín Tilcajete, Oaxaca", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1513519245088-0e12902e5a38?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1513519245088-0e12902e5a38?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1544967082-d9d25d867d66?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor1.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Caja alhajero laqueada de Pátzcuaro",
                    Descripcion = "Caja tallada en madera de cedro con laca tradicional michoacana y acabado incrustado en hoja de oro.",
                    Precio = 890.00m, Stock = 11, IdCategoria = 3,
                    Materiales = "Madera de cedro rojo y laca natural", Tecnica = "Maquear tradicional de Pátzcuaro", Origen = "Pátzcuaro, Michoacán", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1544967082-d9d25d867d66?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1544967082-d9d25d867d66?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor4.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Tabla de servir en parota artesanal",
                    Descripcion = "Tabla rústica curada con cera de abeja orgánica, ideal para quesos y botanas con veta natural única.",
                    Precio = 540.00m, Stock = 15, IdCategoria = 3,
                    Materiales = "Madera sólida de parota y cera de abeja", Tecnica = "Desbaste y pulido fino a mano", Origen = "Uruapan, Michoacán", EnvioGratis = false,
                    ImagenUrl = "https://images.unsplash.com/photo-1610701596007-11502861dcfa?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1610701596007-11502861dcfa?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor4.IdUsuario),

                // Joyería Artesanal (Cat 4)
                (new ProductUpsertRequest
                {
                    Nombre = "Collar de filigrana en plata .925",
                    Descripcion = "Dije artesanal elaborado con hilos finos de plata ley .925 entrelazados a mano y cadena incluida.",
                    Precio = 980.00m, PrecioAnterior = 1180.00m, Stock = 8, IdCategoria = 4,
                    Materiales = "Plata mexicana ley .925", Tecnica = "Filigrana tradicional tejida a mano", Origen = "Taxco, Guerrero", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1515562141207-7a88fb7ce338?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1515562141207-7a88fb7ce338?auto=format&fit=crop&w=800&q=80",
                        "https://images.unsplash.com/photo-1599643478518-a784e5dc4c8f?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor3.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Aretes de plata y ámbar de Chiapas",
                    Descripcion = "Aretes ligeros engarzados en plata fina con gota de ámbar auténtico pulido manualmente.",
                    Precio = 720.00m, Stock = 13, IdCategoria = 4,
                    Materiales = "Plata .925 y ámbar fósil de Simojovel", Tecnica = "Engaste artesanal y pulido de gema", Origen = "Taxco / Simojovel", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1599643478518-a784e5dc4c8f?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1599643478518-a784e5dc4c8f?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor3.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Brazalete martillado en plata pura",
                    Descripcion = "Pulsera abierta con textura martillada a fuego lento y acabado satinado resistente.",
                    Precio = 1120.00m, Stock = 6, IdCategoria = 4,
                    Materiales = "Plata mexicana .925", Tecnica = "Forja y martillado en yunque", Origen = "Taxco de Alarcón, Guerrero", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1611591437281-460bfbe1220a?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1611591437281-460bfbe1220a?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor3.IdUsuario),

                // Cestería (Cat 5)
                (new ProductUpsertRequest
                {
                    Nombre = "Canasta tejida en palma natural",
                    Descripcion = "Cesta multiusos tejida con palma natural secada al sol, con asas reforzadas de gran resistencia.",
                    Precio = 340.00m, Stock = 20, IdCategoria = 5,
                    Materiales = "Fibra de palma silvestre", Tecnica = "Tejido trenzado en espiral", Origen = "Mixteca Oaxaqueña", EnvioGratis = false,
                    ImagenUrl = "https://images.unsplash.com/photo-1590736969955-71cc94901144?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1590736969955-71cc94901144?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor4.IdUsuario),
                (new ProductUpsertRequest
                {
                    Nombre = "Set de 3 cestos decorativos en tule",
                    Descripcion = "Juego de tres canastos organizadores tejidos en fibra de tule del Lago de Pátzcuaro.",
                    Precio = 690.00m, PrecioAnterior = 820.00m, Stock = 9, IdCategoria = 5,
                    Materiales = "Fibra natural de tule lacustre", Tecnica = "Tejido apretado tradicional", Origen = "Tzintzuntzan, Michoacán", EnvioGratis = true,
                    ImagenUrl = "https://images.unsplash.com/photo-1616486338812-3dadae4b4ace?auto=format&fit=crop&w=800&q=80",
                    ImagenesUrls = new() {
                        "https://images.unsplash.com/photo-1616486338812-3dadae4b4ace?auto=format&fit=crop&w=800&q=80"
                    }
                }, vendedor4.IdUsuario)
            };

            var createdIds = new List<int>();
            foreach (var (req, vid) in seedProducts)
            {
                var (_, _, p) = await _productRepo.CreateProductAsync(req, vid);
                if (p is not null) createdIds.Add(p.IdProducto);
            }

            // Reseñas y Preguntas distribuidas en varios productos
            if (createdIds.Count >= 10)
            {
                await _productRepo.AddReviewAsync(createdIds[0], cliente1.IdUsuario, new CreateReviewRequest
                {
                    Calificacion = 5, Titulo = "Acabado espectacular y empaque seguro",
                    Comentario = "El brillo del barro negro se ve increíble en persona. Llegó muy bien protegida en caja doble."
                });
                await _productRepo.AddReviewAsync(createdIds[0], cliente2.IdUsuario, new CreateReviewRequest
                {
                    Calificacion = 5, Titulo = "Auténtica pieza oaxaqueña",
                    Comentario = "La compré para regalo y quedó encantada. El detalle del bruñido es impecable."
                });
                await _productRepo.AddReviewAsync(createdIds[0], cliente3.IdUsuario, new CreateReviewRequest
                {
                    Calificacion = 4, Titulo = "Muy bonita",
                    Comentario = "Excelente calidad artesanal, tardó 3 días en llegar a Monterrey."
                });
                await _productRepo.AddReviewAsync(createdIds[3], cliente1.IdUsuario, new CreateReviewRequest
                {
                    Calificacion = 5, Titulo = "Colores naturales hermosos",
                    Comentario = "La textura del algodón es súper suave y el tejido se nota completamente artesanal."
                });
                await _productRepo.AddReviewAsync(createdIds[6], cliente2.IdUsuario, new CreateReviewRequest
                {
                    Calificacion = 5, Titulo = "Obra de arte en copal",
                    Comentario = "Cada punto pintado tiene una precisión increíble. Vale totalmente cada peso."
                });
                await _productRepo.AddReviewAsync(createdIds[9], cliente3.IdUsuario, new CreateReviewRequest
                {
                    Calificacion = 5, Titulo = "Plata legítima y fina",
                    Comentario = "Viene con sello .925 y en cajita lista para regalar."
                });

                var (_, _, q1) = await _productRepo.AddQuestionAsync(createdIds[0], cliente1.IdUsuario,
                    "¿Se puede usar con agua para flores naturales o es solo decorativa?");
                if (q1 is not null)
                {
                    await _productRepo.AnswerQuestionAsync(q1.IdPregunta, vendedor1.IdUsuario, false,
                        "¡Hola! Sí resiste agua sin problema gracias al bruñido sellado, solo recomendamos secar la base si va sobre madera.");
                }
                await _productRepo.AddQuestionAsync(createdIds[0], cliente2.IdUsuario,
                    "¿Qué medidas aproximadas tiene de alto y diámetro?");
                var (_, _, q2) = await _productRepo.AddQuestionAsync(createdIds[9], cliente3.IdUsuario,
                    "¿Cuánto mide la cadena incluida con el dije?");
                if (q2 is not null)
                {
                    await _productRepo.AnswerQuestionAsync(q2.IdPregunta, vendedor3.IdUsuario, false,
                        "La cadena mide 45 cm con eslabón de ajuste de 5 cm en plata .925.");
                }
            }

            // Favoritos iniciales para el cliente demo
            if (createdIds.Count >= 10)
            {
                await _productRepo.ToggleFavoriteAsync(cliente1.IdUsuario, createdIds[0], true);
                await _productRepo.ToggleFavoriteAsync(cliente1.IdUsuario, createdIds[3], true);
                await _productRepo.ToggleFavoriteAsync(cliente1.IdUsuario, createdIds[9], true);
            }

            // Direcciones y tarjetas demo
            await _authRepo.CreateAddressAsync(
                cliente1.IdUsuario, "Casa Tijuana",
                "Av. Revolución 1020, Zona Centro, Tijuana, B.C.",
                "Portón café frente a la plaza", 32.533500m, -117.038200m);
            await _authRepo.CreateAddressAsync(
                cliente1.IdUsuario, "Oficina Zona Río",
                "Paseo de los Héroes 9210, Zona Urbana Río Tijuana, B.C.",
                "Recepción planta baja", 32.526100m, -117.018900m);

            await _authRepo.CreateCardAsync(cliente1.IdUsuario, new CreateCardRequest
            {
                Alias = "Visa Débito Principal", Titular = "Cesar Enrique Prado Prado",
                Marca = "Visa", Ultimos4 = "4242", Expiracion = "09/29"
            });
            await _authRepo.CreateCardAsync(cliente1.IdUsuario, new CreateCardRequest
            {
                Alias = "Mastercard Oro", Titular = "Cesar Enrique Prado Prado",
                Marca = "Mastercard", Ultimos4 = "8819", Expiracion = "11/28"
            });

            // Pedidos históricos en distintos estados de envío
            var sampleOrders = new List<(int ClientId, int ProdIdx, int Qty, string Addr, string Card, string ShipState)>
            {
                (cliente1.IdUsuario, 0, 1, "Av. Revolución 1020, Zona Centro, Tijuana, B.C.", "Visa •••• 4242", "Entregado"),
                (cliente1.IdUsuario, 3, 1, "Paseo de los Héroes 9210, Zona Río, Tijuana, B.C.", "Mastercard •••• 8819", "Enviado"),
                (cliente2.IdUsuario, 6, 1, "Av. Vallarta 2440, Guadalajara, Jal.", "Visa •••• 4242", "En preparación"),
                (cliente3.IdUsuario, 9, 2, "Av. Constitución 512, Monterrey, N.L.", "Visa •••• 4242", "Confirmado"),
            };

            foreach (var (cid, pidx, qty, addr, card, ship) in sampleOrders)
            {
                if (pidx >= createdIds.Count) continue;
                var ord = await _orderRepo.CreateOrderAsync(
                    cid, addr, 32.533500m, -117.038200m, card, 0m,
                    new List<OrderItemRequest> { new() { IdProducto = createdIds[pidx], Cantidad = qty } });
                if (ord.StatusCode == 201)
                {
                    var payRef = $"pay_{ord.IdPedido}_seed";
                    await _orderRepo.UpdatePaymentMetadataAsync(ord.IdPedido, payRef, "https://pagos.ejemplo.test/demo");
                    await _orderRepo.ProcessWebhookAsync(ord.IdPedido, payRef, "Pagado");
                    await _orderRepo.UpdateShippingStatusAsync(ord.IdPedido, ship, admin?.IdUsuario ?? 1, true);
                }
            }

            _logger.LogInformation("Datos semilla v2 ampliados cargados correctamente (5 talleres, {Count} productos).", createdIds.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo ejecutar SeedIfEmptyAsync al iniciar.");
        }
    }
}
