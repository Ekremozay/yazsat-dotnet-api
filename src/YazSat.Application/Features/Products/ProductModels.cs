using YazSat.Domain.Enums;

namespace YazSat.Application.Features.Products;

public record ProductDto(
    Guid Id, string Slug, string Title, string ShortDesc,
    decimal Price, string PriceCurrency, ProductStatus Status,
    decimal AvgRating, int ReviewCount, int ViewCount,
    DateTime CreatedAt, DateTime? PublishedAt,
    string DeveloperName, Guid DeveloperId,
    string? CategoryName, string? RejectionReason,
    string[] Tags);

public record ProductDetailDto(
    Guid Id, string Slug, string Title, string ShortDesc, string FullDesc,
    decimal Price, string PriceCurrency, ProductStatus Status,
    decimal AvgRating, int ReviewCount, int ViewCount,
    DateTime CreatedAt, DateTime? PublishedAt,
    string DeveloperName, Guid DeveloperId,
    string? CategoryName, Guid? CategoryId,
    string? RejectionReason, string[] Tags,
    string? DemoUrl, string Version,
    IEnumerable<SupportPlanDto> SupportPlans,
    IEnumerable<ProductMediaDto> Media);

public record SupportPlanDto(Guid Id, string Name, decimal Price, string PlanType, int SlaHours);
public record ProductMediaDto(Guid Id, string Url, string MediaType, string? AltText, int SortOrder);
public record CategoryDto(Guid Id, string Slug, string Name, string? Icon, int SortOrder, Guid? ParentId);

public record CreateProductRequest(
    string Title, string ShortDesc, string FullDesc,
    decimal Price, Guid? CategoryId, string[] Tags,
    string? DemoUrl, string? Version);

public record UpdateProductRequest(
    string Title, string ShortDesc, string FullDesc,
    decimal Price, Guid? CategoryId, string[] Tags,
    string? DemoUrl, string? Version);

public record RejectProductRequest(string Reason);
