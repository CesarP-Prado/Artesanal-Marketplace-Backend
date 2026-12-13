using System.Security.Claims;
using ArtesanalMarketplace.Api.Database;
using ArtesanalMarketplace.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtesanalMarketplace.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductosController : ControllerBase
{
    private readonly ProductRepository _repo;

    public ProductosController(ProductRepository repo)
    {
        _repo = repo;
    }

    private int GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(raw, out var id) ? id : 0;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? categoriaId,
        [FromQuery] string? nombre,
        [FromQuery] string? orden)
    {
        var items = await _repo.GetActiveProductsAsync(categoriaId, nombre, null, orden);
        return Ok(GeneralResponse<List<ProductDto>>.Ok(items, "Productos activos recuperados."));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById([FromRoute] int id)
    {
        var product = await _repo.GetProductDetailAsync(id);
        if (product is null)
            return NotFound(GeneralResponse<object>.Fail($"Producto con Id {id} no encontrado."));

        return Ok(GeneralResponse<ProductDetailDto>.Ok(product, "Detalle de producto recuperado."));
    }

    [HttpPost]
    [Authorize(Roles = "Vendedor,Administrador")]
    public async Task<IActionResult> Create([FromBody] ProductUpsertRequest request)
    {
        var userId = GetCurrentUserId();
        var (ok, message, created) = await _repo.CreateProductAsync(request, userId);
        if (!ok || created is null)
            return BadRequest(GeneralResponse<object>.Fail(message));

        return StatusCode(StatusCodes.Status201Created, GeneralResponse<ProductDto>.Ok(created, message));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Vendedor,Administrador")]
    public async Task<IActionResult> Update([FromRoute] int id, [FromBody] ProductUpsertRequest request)
    {
        var userId = GetCurrentUserId();
        var esAdmin = User.IsInRole("Administrador");
        var (statusCode, message, updated) = await _repo.UpdateProductAsync(id, request, userId, esAdmin);

        return statusCode switch
        {
            200 => Ok(GeneralResponse<ProductDto>.Ok(updated, message)),
            403 => StatusCode(StatusCodes.Status403Forbidden, GeneralResponse<object>.Fail(message)),
            404 => NotFound(GeneralResponse<object>.Fail(message)),
            _ => BadRequest(GeneralResponse<object>.Fail(message))
        };
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Vendedor,Administrador")]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var userId = GetCurrentUserId();
        var esAdmin = User.IsInRole("Administrador");
        var (statusCode, message) = await _repo.DeactivateProductAsync(id, userId, esAdmin);

        return statusCode switch
        {
            200 => Ok(GeneralResponse<object>.Ok(null, message)),
            403 => StatusCode(StatusCodes.Status403Forbidden, GeneralResponse<object>.Fail(message)),
            404 => NotFound(GeneralResponse<object>.Fail(message)),
            _ => BadRequest(GeneralResponse<object>.Fail(message))
        };
    }

    [HttpPost("{id:int}/resenas")]
    [Authorize]
    public async Task<IActionResult> AddReview([FromRoute] int id, [FromBody] CreateReviewRequest request)
    {
        var userId = GetCurrentUserId();
        var (statusCode, message, review) = await _repo.AddReviewAsync(id, userId, request);
        if (statusCode == 404)
            return NotFound(GeneralResponse<object>.Fail(message));

        return StatusCode(StatusCodes.Status201Created, GeneralResponse<ProductReviewDto>.Ok(review, message));
    }

    [HttpPost("{id:int}/preguntas")]
    [Authorize]
    public async Task<IActionResult> AddQuestion([FromRoute] int id, [FromBody] CreateQuestionRequest request)
    {
        var userId = GetCurrentUserId();
        var (statusCode, message, question) = await _repo.AddQuestionAsync(id, userId, request.Pregunta);
        if (statusCode == 404)
            return NotFound(GeneralResponse<object>.Fail(message));

        return StatusCode(StatusCodes.Status201Created, GeneralResponse<ProductQuestionDto>.Ok(question, message));
    }

    [HttpPost("preguntas/{idPregunta:int}/responder")]
    [Authorize(Roles = "Vendedor,Administrador")]
    public async Task<IActionResult> AnswerQuestion(
        [FromRoute] int idPregunta, [FromBody] AnswerQuestionRequest request)
    {
        var userId = GetCurrentUserId();
        var esAdmin = User.IsInRole("Administrador");
        var (statusCode, message, question) = await _repo.AnswerQuestionAsync(idPregunta, userId, esAdmin, request.Respuesta);

        return statusCode switch
        {
            200 => Ok(GeneralResponse<ProductQuestionDto>.Ok(question, message)),
            403 => StatusCode(StatusCodes.Status403Forbidden, GeneralResponse<object>.Fail(message)),
            404 => NotFound(GeneralResponse<object>.Fail(message)),
            _ => BadRequest(GeneralResponse<object>.Fail(message))
        };
    }
}
