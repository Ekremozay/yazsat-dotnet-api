using FluentValidation;
using MediatR;
using YazSat.Application.Features.Products;
using YazSat.Application.Common.Models;
using YazSat.Domain.Enums;
using YazSat.Domain.Exceptions;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Domain.Interfaces.Services;
using YazSat.Domain.Entities.Catalog;

namespace YazSat.Application.Features.Products;

// ── List Products ─────────────────────────────────────────────────
public record GetProductsQuery(int Page, int Size, string? Search, string? Status, string? SortBy, Guid? DeveloperId) : IRequest<PaginatedResult<ProductDto>>;

public class GetProductsQueryHandler(IUnitOfWork uow) : IRequestHandler<GetProductsQuery, PaginatedResult<ProductDto>>
{
    public async Task<PaginatedResult<ProductDto>> Handle(GetProductsQuery q, CancellationToken ct)
    {
        ProductStatus? status = null;
        if (!string.IsNullOrEmpty(q.Status) && Enum.TryParse<ProductStatus>(q.Status, true, out var s)) status = s;

        var (items, total) = await uow.Products.GetPagedAsync(q.Page, q.Size, q.Search, status, q.DeveloperId, null, q.SortBy, ct);
        var dtos = items.Select(MapToDto);
        return PaginatedResult<ProductDto>.Create(dtos, total, q.Page, q.Size);
    }

    public static ProductDto MapToDto(Product p) => new(
        p.Id, p.Slug, p.Title, p.ShortDesc, p.Price, p.PriceCurrency, p.Status,
        p.AvgRating, p.ReviewCount, p.ViewCount, p.CreatedAt, p.PublishedAt,
        p.Developer?.DisplayName ?? "", p.DeveloperId,
        p.Category?.Name, p.RejectionReason, p.Tags);
}

// ── Get Product Detail ────────────────────────────────────────────
public record GetProductQuery(Guid Id) : IRequest<ProductDetailDto>;

public class GetProductQueryHandler(IUnitOfWork uow) : IRequestHandler<GetProductQuery, ProductDetailDto>
{
    public async Task<ProductDetailDto> Handle(GetProductQuery q, CancellationToken ct)
    {
        var p = await uow.Products.GetWithDetailsAsync(q.Id, ct)
            ?? throw new NotFoundException("Urun", q.Id);
        p.IncrementViewCount();
        uow.Products.Update(p);
        await uow.SaveChangesAsync(ct);
        return new ProductDetailDto(
            p.Id, p.Slug, p.Title, p.ShortDesc, p.FullDesc, p.Price, p.PriceCurrency, p.Status,
            p.AvgRating, p.ReviewCount, p.ViewCount, p.CreatedAt, p.PublishedAt,
            p.Developer?.DisplayName ?? "", p.DeveloperId,
            p.Category?.Name, p.CategoryId, p.RejectionReason, p.Tags,
            p.DemoUrl, p.Version,
            p.SupportPlans.Select(sp => new SupportPlanDto(sp.Id, sp.Name, sp.Price, sp.PlanType.ToString(), sp.SlaHours)),
            p.Media.OrderBy(m => m.SortOrder).Select(m => new ProductMediaDto(m.Id, m.Url, m.MediaType.ToString(), m.AltText, m.SortOrder)));
    }
}

// ── Create Product ────────────────────────────────────────────────
public record CreateProductCommand(CreateProductRequest Request, Guid DeveloperId) : IRequest<ProductDto>;

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Request.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Request.ShortDesc).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Request.Price).GreaterThanOrEqualTo(0);
    }
}

public class CreateProductCommandHandler(IUnitOfWork uow) : IRequestHandler<CreateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(CreateProductCommand cmd, CancellationToken ct)
    {
        var slug = GenerateSlug(cmd.Request.Title);
        if (await uow.Products.SlugExistsAsync(slug, null, ct))
            slug = $"{slug}-{Guid.NewGuid().ToString()[..8]}";

        var product = Product.Create(cmd.DeveloperId, slug, cmd.Request.Title, cmd.Request.ShortDesc, cmd.Request.Price, cmd.Request.CategoryId);
        product.UpdateContent(cmd.Request.Title, cmd.Request.ShortDesc, cmd.Request.FullDesc, cmd.Request.Price, cmd.Request.Tags ?? [], cmd.Request.DemoUrl);

        await uow.Products.AddAsync(product, ct);
        await uow.SaveChangesAsync(ct);
        return GetProductsQueryHandler.MapToDto(product);
    }

    private static string GenerateSlug(string title) =>
        System.Text.RegularExpressions.Regex.Replace(
            title.Trim().ToLowerInvariant()
                .Replace(" ", "-").Replace("_", "-"), "[^a-z0-9-]", "");
}

// ── Approve Product ───────────────────────────────────────────────
public record ApproveProductCommand(Guid ProductId, Guid ReviewerId) : IRequest;

public class ApproveProductCommandHandler(IUnitOfWork uow, IEmailService email) : IRequestHandler<ApproveProductCommand>
{
    public async Task Handle(ApproveProductCommand cmd, CancellationToken ct)
    {
        var p = await uow.Products.GetWithDetailsAsync(cmd.ProductId, ct)
            ?? throw new NotFoundException("Urun", cmd.ProductId);
        p.Approve(cmd.ReviewerId);
        uow.Products.Update(p);
        await uow.SaveChangesAsync(ct);
        await email.SendProductApprovedAsync(p.Developer.Email, p.Title, ct);
    }
}

// ── Reject Product ────────────────────────────────────────────────
public record RejectProductCommand(Guid ProductId, Guid ReviewerId, string Reason) : IRequest;

public class RejectProductCommandHandler(IUnitOfWork uow, IEmailService email) : IRequestHandler<RejectProductCommand>
{
    public async Task Handle(RejectProductCommand cmd, CancellationToken ct)
    {
        var p = await uow.Products.GetWithDetailsAsync(cmd.ProductId, ct)
            ?? throw new NotFoundException("Urun", cmd.ProductId);
        p.Reject(cmd.ReviewerId, cmd.Reason);
        uow.Products.Update(p);
        await uow.SaveChangesAsync(ct);
        await email.SendProductRejectedAsync(p.Developer.Email, p.Title, cmd.Reason, ct);
    }
}

// ── Publish Product ───────────────────────────────────────────────
public record PublishProductCommand(Guid ProductId) : IRequest;

public class PublishProductCommandHandler(IUnitOfWork uow) : IRequestHandler<PublishProductCommand>
{
    public async Task Handle(PublishProductCommand cmd, CancellationToken ct)
    {
        var p = await uow.Products.GetByIdAsync(cmd.ProductId, ct)
            ?? throw new NotFoundException("Urun", cmd.ProductId);
        p.Publish();
        uow.Products.Update(p);
        await uow.SaveChangesAsync(ct);
    }
}

// ── Submit For Review ─────────────────────────────────────────────
public record SubmitForReviewCommand(Guid ProductId, Guid DeveloperId) : IRequest;

public class SubmitForReviewCommandHandler(IUnitOfWork uow) : IRequestHandler<SubmitForReviewCommand>
{
    public async Task Handle(SubmitForReviewCommand cmd, CancellationToken ct)
    {
        var p = await uow.Products.GetByIdAsync(cmd.ProductId, ct)
            ?? throw new NotFoundException("Urun", cmd.ProductId);
        if (p.DeveloperId != cmd.DeveloperId) throw new UnauthorizedException();
        p.SubmitForReview();
        uow.Products.Update(p);
        await uow.SaveChangesAsync(ct);
    }
}

// ── Get Categories ─────────────────────────────────────────────────
public record GetCategoriesQuery : IRequest<IEnumerable<CategoryDto>>;

public class GetCategoriesQueryHandler(IUnitOfWork uow) : IRequestHandler<GetCategoriesQuery, IEnumerable<CategoryDto>>
{
    public async Task<IEnumerable<CategoryDto>> Handle(GetCategoriesQuery q, CancellationToken ct)
    {
        var cats = await uow.Products.GetCategoriesAsync(ct);
        return cats.Select(c => new CategoryDto(c.Id, c.Slug, c.Name, c.Icon, c.SortOrder, c.ParentId));
    }
}
