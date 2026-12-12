using YazSat.Domain.Common;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Enums;
using YazSat.Domain.Events;
using YazSat.Domain.Exceptions;
namespace YazSat.Domain.Entities.Catalog;

public class Category : BaseEntity
{
    public Guid? ParentId { get; private set; }
    public string Slug { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? NameEn { get; private set; }
    public string? Icon { get; private set; }
    public int Depth { get; private set; }
    public int SortOrder { get; private set; }
    public Category? Parent { get; private set; }
    public ICollection<Category> Children { get; private set; } = [];
    public ICollection<Product> Products { get; private set; } = [];
    private Category() { }
    public static Category Create(string slug, string name, Guid? parentId = null, string? icon = null) =>
        new() { Slug = slug, Name = name, ParentId = parentId, Icon = icon };
}

public class Product : BaseEntity
{
    public Guid DeveloperId { get; private set; }
    public Guid? CategoryId { get; private set; }
    public string Slug { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public string ShortDesc { get; private set; } = default!;
    public string FullDesc { get; private set; } = "";
    public ProductStatus Status { get; private set; } = ProductStatus.Draft;
    public string? RejectionReason { get; private set; }
    public decimal Price { get; private set; }
    public string PriceCurrency { get; private set; } = "TRY";
    public string Version { get; private set; } = "1.0.0";
    public string? DemoUrl { get; private set; }
    public string[] Tags { get; private set; } = [];
    public decimal AvgRating { get; private set; }
    public int ReviewCount { get; private set; }
    public int ViewCount { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public User Developer { get; private set; } = default!;
    public Category? Category { get; private set; }
    public ICollection<SupportPlan> SupportPlans { get; private set; } = [];
    public ICollection<ProductMedia> Media { get; private set; } = [];
    private Product() { }
    public static Product Create(Guid devId, string slug, string title, string shortDesc, decimal price, Guid? catId = null)
    {
        if (price < 0) throw new BusinessRuleException("Fiyat negatif olamaz.");
        return new Product { DeveloperId = devId, Slug = slug, Title = title.Trim(), ShortDesc = shortDesc.Trim(), Price = price, CategoryId = catId };
    }
    public void SubmitForReview() {
        if (Status != ProductStatus.Draft && Status != ProductStatus.Rejected)
            throw new InvalidStatusTransitionException("Product", Status.ToString(), "PendingReview");
        Status = ProductStatus.PendingReview;
        AddDomainEvent(new ProductSubmittedForReviewEvent(Id, DeveloperId));
    }
    public void Approve(Guid reviewerId) {
        if (Status != ProductStatus.PendingReview) throw new InvalidStatusTransitionException("Product", Status.ToString(), "Approved");
        Status = ProductStatus.Approved; ApprovedBy = reviewerId; RejectionReason = null;
        AddDomainEvent(new ProductApprovedEvent(Id, reviewerId));
    }
    public void Reject(Guid reviewerId, string reason) {
        if (Status != ProductStatus.PendingReview) throw new InvalidStatusTransitionException("Product", Status.ToString(), "Rejected");
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessRuleException("Red gerekçesi zorunludur.");
        Status = ProductStatus.Rejected; ApprovedBy = reviewerId; RejectionReason = reason;
        AddDomainEvent(new ProductRejectedEvent(Id, reviewerId, reason));
    }
    public void Publish() {
        if (Status != ProductStatus.Approved) throw new InvalidStatusTransitionException("Product", Status.ToString(), "Published");
        Status = ProductStatus.Published; PublishedAt = DateTime.UtcNow;
        AddDomainEvent(new ProductPublishedEvent(Id));
    }
    public void Archive() {
        if (Status == ProductStatus.Archived) throw new BusinessRuleException("Urün zaten arsivlenmis.");
        Status = ProductStatus.Archived;
    }
    public void IncrementViewCount() => ViewCount++;
    public void UpdateContent(string title, string shortDesc, string fullDesc, decimal price, string[] tags, string? demoUrl = null) {
        if (price < 0) throw new BusinessRuleException("Fiyat negatif olamaz.");
        Title = title.Trim(); ShortDesc = shortDesc.Trim(); FullDesc = fullDesc; Price = price; Tags = tags; DemoUrl = demoUrl;
    }
}

public class SupportPlan : BaseEntity
{
    public Guid ProductId { get; private set; }
    public SupportPlanType PlanType { get; private set; }
    public string Name { get; private set; } = default!;
    public decimal Price { get; private set; }
    public int SlaHours { get; private set; } = 48;
    public int? MaxTicketsMonth { get; private set; }
    public bool IncludesUpdates { get; private set; } = true;
    public bool IncludesInstall { get; private set; }
    public string Features { get; private set; } = "[]";
    public int SortOrder { get; private set; }
    public Product Product { get; private set; } = default!;
    private SupportPlan() { }
    public static SupportPlan Create(Guid productId, string name, decimal price, SupportPlanType planType = SupportPlanType.Monthly, int slaHours = 48) =>
        new() { ProductId = productId, Name = name.Trim(), Price = price, PlanType = planType, SlaHours = slaHours };
}

public class ProductMedia : BaseEntity
{
    public Guid ProductId { get; private set; }
    public MediaType MediaType { get; private set; } = MediaType.Image;
    public string Url { get; private set; } = default!;
    public string? Thumbnail { get; private set; }
    public string? AltText { get; private set; }
    public int SortOrder { get; private set; }
    public long? SizeBytes { get; private set; }
    public Product Product { get; private set; } = default!;
    private ProductMedia() { }
    public static ProductMedia Create(Guid productId, string url, MediaType mediaType = MediaType.Image, string? altText = null, int sortOrder = 0) =>
        new() { ProductId = productId, Url = url, MediaType = mediaType, AltText = altText, SortOrder = sortOrder };
}
