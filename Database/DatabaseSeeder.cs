using ArtesanalMarketplace.Api.Models;
using ArtesanalMarketplace.Api.Security;
using Microsoft.Data.SqlClient;

namespace ArtesanalMarketplace.Api.Database;

/// <summary>
/// Inicializa usuarios demo (con contraseñas PBKDF2 reales) y productos artesanales si la BD está vacía.
/// </summary>
public class DatabaseSeeder
{
    private readonly SqlConnectionFactory _factory;
    private readonly AuthRepository _authRepo;
    private readonly ProductRepository _productRepo;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        SqlConnectionFactory factory,
        AuthRepository authRepo,
        ProductRepository productRepo,
        ILogger<DatabaseSeeder> logger)
    {
        _factory = factory;
        _authRepo = authRepo;
        _productRepo = productRepo;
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
                "Administrador General", "admin@artesanal.mx", PasswordHasher.Hash("Admin123!"), "Administrador");
            var (_, _, vendedor1) = await _authRepo.RegisterUserAsync(
                "Taller Oaxaca", "vendedor@artesanal.mx", PasswordHasher.Hash("Vendedor123!"), "Vendedor");
            var (_, _, vendedor2) = await _authRepo.RegisterUserAsync(
                "Manos de Chiapas", "textiles@artesanal.mx", PasswordHasher.Hash("Vendedor123!"), "Vendedor");
            await _authRepo.RegisterUserAsync(
                "Cesar Prado (Cliente)", "cliente@artesanal.mx", PasswordHasher.Hash("Cliente123!"), "Cliente");

            if (vendedor1 is not null && vendedor2 is not null)
            {
                var seedProducts = new List<(ProductUpsertRequest Req, int VendorId)>
                {
                    (new ProductUpsertRequest
                    {
                        Nombre = "Vasija de barro negro",
                        Descripcion = "Pieza bruñida a mano en San Bartolo Coyotepec, cocción tradicional en horno de leña.",
                        Precio = 480.00m,
                        Stock = 14,
                        IdCategoria = 1,
                        ImagenUrl = "https://images.unsplash.com/photo-1578749556568-bc2c40e68b61?auto=format&fit=crop&w=600&q=80"
                    }, vendedor1.IdUsuario),
                    (new ProductUpsertRequest
                    {
                        Nombre = "Juego de tazas Talavera",
                        Descripcion = "Par de tazas esmaltadas en azul cobalto con técnica tradicional poblana.",
                        Precio = 650.00m,
                        Stock = 10,
                        IdCategoria = 1,
                        ImagenUrl = "https://images.unsplash.com/photo-1514228742587-6b1558fcca3d?auto=format&fit=crop&w=600&q=80"
                    }, vendedor1.IdUsuario),
                    (new ProductUpsertRequest
                    {
                        Nombre = "Rebozo tejido a mano",
                        Descripcion = "Rebozo de algodón mercerizado teñido con tintes naturales en telar de pedal.",
                        Precio = 1250.00m,
                        Stock = 6,
                        IdCategoria = 2,
                        ImagenUrl = "https://images.unsplash.com/photo-1606760227091-3dd870d97f1d?auto=format&fit=crop&w=600&q=80"
                    }, vendedor2.IdUsuario),
                    (new ProductUpsertRequest
                    {
                        Nombre = "Camino de mesa bordado",
                        Descripcion = "Bordado floral multicolor hecho a mano sobre manta cruda de 1.80 metros.",
                        Precio = 790.00m,
                        Stock = 9,
                        IdCategoria = 2,
                        ImagenUrl = "https://images.unsplash.com/photo-1584100936595-c0654b55a2e2?auto=format&fit=crop&w=600&q=80"
                    }, vendedor2.IdUsuario),
                    (new ProductUpsertRequest
                    {
                        Nombre = "Alebrije Jaguar en copal",
                        Descripcion = "Figura tallada en madera de copal y decorada punto a punto con pincel fino.",
                        Precio = 1450.00m,
                        Stock = 4,
                        IdCategoria = 3,
                        ImagenUrl = "https://images.unsplash.com/photo-1513519245088-0e12902e5a38?auto=format&fit=crop&w=600&q=80"
                    }, vendedor1.IdUsuario),
                    (new ProductUpsertRequest
                    {
                        Nombre = "Collar de filigrana en plata",
                        Descripcion = "Dije artesanal en plata .925 elaborado con hilos finos entrelazados.",
                        Precio = 980.00m,
                        Stock = 8,
                        IdCategoria = 4,
                        ImagenUrl = "https://images.unsplash.com/photo-1515562141207-7a88fb7ce338?auto=format&fit=crop&w=600&q=80"
                    }, vendedor2.IdUsuario),
                    (new ProductUpsertRequest
                    {
                        Nombre = "Canasta tejida en palma",
                        Descripcion = "Cesta multiusos tejida con palma natural trenzada y asas reforzadas.",
                        Precio = 340.00m,
                        Stock = 20,
                        IdCategoria = 5,
                        ImagenUrl = "https://images.unsplash.com/photo-1590736969955-71cc94901144?auto=format&fit=crop&w=600&q=80"
                    }, vendedor1.IdUsuario)
                };

                foreach (var (req, vid) in seedProducts)
                {
                    await _productRepo.CreateProductAsync(req, vid);
                }
            }

            _logger.LogInformation("Datos semilla iniciales cargados correctamente (Admin={AdminOk}).", admin != null);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo ejecutar SeedIfEmptyAsync al iniciar (verifica SQL Server y scripts).");
        }
    }
}
