using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YazSat.Application.Features.Products;
using YazSat.Domain.Interfaces.Services;

namespace YazSat.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
public class ProductsController(IMediator mediator, ICurrentUserService currentUser) : ControllerBase
{
    /// <summary>Yayınlanan ürünleri listele (public)</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] Guid? categoryId,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string sortBy = "published_at",
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new ListProductsQuery(
            search, null, null, categoryId, page, size, sortBy, AdminView: false), ct);
        return Ok(result);
    }

    /// <summary>Admin — tüm ürünleri listele (filtre destekli)</summary>
    [HttpGet("admin")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> AdminList(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] Guid? developerId,
        [FromQuery] Guid? categoryId,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new ListProductsQuery(
            search, status, developerId, categoryId, page, size, "created_at", AdminView: true), ct);
        return Ok(result);
    }

    /// <summary>Ürün detayı (slug veya id)</summary>
    [HttpGet("{idOrSlug}")]
    public async Task<IActionResult> Get(string idOrSlug, CancellationToken ct)
    {
        var result = await mediator.Send(new GetProductQuery(idOrSlug), ct);
        return Ok(result);
    }

    /// <summary>Yeni ürün oluştur (developer)</summary>
    [HttpPost]
    [Authorize(Roles = "developer,admin")]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest req, CancellationToken ct)
    {
        var devId  = currentUser.UserId!.Value;
        var result = await mediator.Send(new CreateProductCommand(
            devId, req.Title, req.ShortDesc, req.FullDesc,
            req.Price, req.CategoryId, req.DemoUrl, req.Tags ?? []), ct);
        return result.Success ? Created($"/api/v1/products/{result.Data!.Slug}", result) : BadRequest(result);
    }

    /// <summary>Ürün güncelle</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "developer,admin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(new UpdateProductCommand(
            id, currentUser.UserId!.Value,
            req.Title, req.ShortDesc, req.FullDesc, req.Price, req.Tags ?? [], req.DemoUrl), ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>İncelemeye gönder</summary>
    [HttpPost("{id:guid}/submit")]
    [Authorize(Roles = "developer")]
    public async Task<IActionResult> Submit(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new SubmitProductCommand(id, currentUser.UserId!.Value), ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Onayla (admin)</summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new ApproveProductCommand(id, currentUser.UserId!.Value), ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Reddet (admin)</summary>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(new RejectProductCommand(id, currentUser.UserId!.Value, req.Reason), ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Yayınla</summary>
    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = "developer,admin")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new PublishProductCommand(id, currentUser.UserId!.Value), ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}

public record CreateProductRequest(
    string Title, string ShortDesc, string FullDesc,
    decimal Price, Guid? CategoryId, string? DemoUrl, string[]? Tags);

public record UpdateProductRequest(
    string Title, string ShortDesc, string FullDesc,
    decimal Price, string? DemoUrl, string[]? Tags);

public record RejectRequest(string Reason);
