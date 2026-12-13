using System.ComponentModel.DataAnnotations;

namespace ArtesanalMarketplace.Api.Models;

public class RegisterRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El formato del correo no es válido.")]
    [MaxLength(120)]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
    public string Password { get; set; } = string.Empty;

    public string Rol { get; set; } = "Cliente";

    [MaxLength(400)]
    public string? DescripcionTaller { get; set; }

    [MaxLength(100)]
    public string? Ciudad { get; set; }
}

public class LoginRequest
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Password { get; set; } = string.Empty;
}

public class RefreshTokenRequest
{
    [Required(ErrorMessage = "El refreshToken es obligatorio.")]
    public string RefreshToken { get; set; } = string.Empty;
}

public class UserDto
{
    public int IdUsuario { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string? Ciudad { get; set; }
    public string? DescripcionTaller { get; set; }
    public bool Verificado { get; set; } = true;
    public bool Activo { get; set; } = true;
    public DateTime? FechaRegistro { get; set; }
}

public class AuthTokenResponse
{
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiracionUtc { get; set; }
    public UserDto Usuario { get; set; } = new();
}

public class StoreProfileDto
{
    public int IdVendedor { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string DescripcionTaller { get; set; } = string.Empty;
    public string Ciudad { get; set; } = string.Empty;
    public bool Verificado { get; set; }
    public DateTime FechaRegistro { get; set; }
    public decimal CalificacionPromedio { get; set; }
    public int TotalResenas { get; set; }
    public int VentasCompletadas { get; set; }
    public List<ProductDto> Productos { get; set; } = new();
}

public class UserAddressDto
{
    public int IdDireccion { get; set; }
    public string Alias { get; set; } = string.Empty;
    public string DireccionCompleta { get; set; } = string.Empty;
    public string? Referencias { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public bool EsPrincipal { get; set; }
}

public class CreateAddressRequest
{
    [Required, MaxLength(60)]
    public string Alias { get; set; } = string.Empty;

    [Required, MinLength(6), MaxLength(250)]
    public string DireccionCompleta { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Referencias { get; set; }
}

public class UserCardDto
{
    public int IdMetodoPago { get; set; }
    public string Alias { get; set; } = string.Empty;
    public string Titular { get; set; } = string.Empty;
    public string Marca { get; set; } = string.Empty;
    public string Ultimos4 { get; set; } = string.Empty;
    public string Expiracion { get; set; } = string.Empty;
    public bool EsPrincipal { get; set; }
}

public class CreateCardRequest
{
    [Required, MaxLength(60)]
    public string Alias { get; set; } = "Mi Tarjeta";

    [Required, MaxLength(100)]
    public string Titular { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Marca { get; set; } = "Visa";

    [Required, RegularExpression(@"^\d{4}$", ErrorMessage = "Ingresa exactamente los últimos 4 dígitos.")]
    public string Ultimos4 { get; set; } = string.Empty;

    [Required, RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$", ErrorMessage = "Formato de expiración MM/AA.")]
    public string Expiracion { get; set; } = string.Empty;
}
