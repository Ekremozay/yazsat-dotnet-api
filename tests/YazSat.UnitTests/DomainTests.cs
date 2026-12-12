using FluentAssertions;
using YazSat.Domain.Entities.Catalog;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Entities.Support;
using YazSat.Domain.Enums;
using YazSat.Domain.Events;
using YazSat.Domain.Exceptions;
using Xunit;

namespace YazSat.UnitTests.Domain;

// ── Product State Machine ─────────────────────────────────────────
public class ProductTests
{
    private static Product CreateDraft() =>
        Product.Create(Guid.NewGuid(), "test-slug", "Test Ürün", "Kısa açıklama", 99m);

    [Fact]
    public void Create_ShouldHaveDraftStatus()
    {
        var p = CreateDraft();
        p.Status.Should().Be(ProductStatus.Draft);
        p.Price.Should().Be(99m);
    }

    [Fact]
    public void SubmitForReview_FromDraft_ShouldSucceed()
    {
        var p = CreateDraft();
        p.SubmitForReview();
        p.Status.Should().Be(ProductStatus.PendingReview);
        p.DomainEvents.Should().ContainSingle(e => e is ProductSubmittedForReviewEvent);
    }

    [Fact]
    public void SubmitForReview_FromPublished_ShouldThrow()
    {
        var p    = CreateDraft();
        var rev  = Guid.NewGuid();
        p.SubmitForReview();
        p.Approve(rev);
        p.Publish();

        var act = () => p.SubmitForReview();
        act.Should().Throw<InvalidStatusTransitionException>();
    }

    [Fact]
    public void Approve_ShouldTransitionCorrectly()
    {
        var p   = CreateDraft();
        var rev = Guid.NewGuid();
        p.SubmitForReview();
        p.Approve(rev);

        p.Status.Should().Be(ProductStatus.Approved);
        p.ApprovedBy.Should().Be(rev);
        p.DomainEvents.Should().ContainSingle(e => e is ProductApprovedEvent);
    }

    [Fact]
    public void Reject_WithoutReason_ShouldThrow()
    {
        var p = CreateDraft();
        p.SubmitForReview();

        var act = () => p.Reject(Guid.NewGuid(), "");
        act.Should().Throw<BusinessRuleException>().WithMessage("*gerekçe*");
    }

    [Fact]
    public void Reject_WithReason_ShouldSetRejectionReason()
    {
        var p   = CreateDraft();
        var rev = Guid.NewGuid();
        p.SubmitForReview();
        p.Reject(rev, "Yetersiz içerik");

        p.Status.Should().Be(ProductStatus.Rejected);
        p.RejectionReason.Should().Be("Yetersiz içerik");
    }

    [Fact]
    public void FullFlow_DraftToPublished_ShouldSucceed()
    {
        var p   = CreateDraft();
        var rev = Guid.NewGuid();
        p.SubmitForReview();
        p.Approve(rev);
        p.Publish();

        p.Status.Should().Be(ProductStatus.Published);
        p.PublishedAt.Should().NotBeNull();
    }

    [Fact]
    public void Create_NegativePrice_ShouldThrow()
    {
        var act = () => Product.Create(Guid.NewGuid(), "slug", "Title", "Desc", -1m);
        act.Should().Throw<BusinessRuleException>();
    }
}

// ── User Tests ────────────────────────────────────────────────────
public class UserTests
{
    [Fact]
    public void Create_ShouldNormalizeEmail()
    {
        var user = User.Create("Test@EXAMPLE.COM", "hash", "Test User");
        user.Email.Should().Be("test@example.com");
        user.DomainEvents.Should().ContainSingle(e => e is UserRegisteredEvent);
    }

    [Fact]
    public void RecordFailedLogin_ShouldLockAfterMaxAttempts()
    {
        var user = User.Create("test@example.com", "hash", "Test");
        for (var i = 0; i < 5; i++)
            user.RecordFailedLogin();

        user.IsLocked.Should().BeTrue();
        user.LockedUntil.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public void RecordLogin_ShouldResetFailedCount()
    {
        var user = User.Create("test@example.com", "hash", "Test");
        user.RecordFailedLogin();
        user.RecordFailedLogin();
        user.RecordLogin();

        user.FailedLoginCount.Should().Be(0);
        user.IsLocked.Should().BeFalse();
    }

    [Fact]
    public void VerifyEmail_ShouldSetVerifiedAt()
    {
        var user = User.Create("test@example.com", "hash", "Test");
        user.VerifyEmail();
        user.EmailVerifiedAt.Should().NotBeNull();
        user.DomainEvents.OfType<UserEmailVerifiedEvent>().Should().HaveCount(1);
    }
}

// ── Ticket SLA Tests ──────────────────────────────────────────────
public class TicketTests
{
    [Fact]
    public void Create_Critical_ShouldHave4HourSla()
    {
        var t = Ticket.Create(
            Guid.NewGuid(), Guid.NewGuid(),
            "Acil sorun", TicketPriority.Critical);

        t.SlaDeadline.Should().BeCloseTo(DateTime.UtcNow.AddHours(4), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Create_High_ShouldHave8HourSla()
    {
        var t = Ticket.Create(
            Guid.NewGuid(), Guid.NewGuid(),
            "Yüksek öncelik", TicketPriority.High);

        t.SlaDeadline.Should().BeCloseTo(DateTime.UtcNow.AddHours(8), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Resolve_ShouldFireDomainEvent()
    {
        var t = Ticket.Create(Guid.NewGuid(), Guid.NewGuid(), "Sorun");
        t.Resolve();

        t.Status.Should().Be(TicketStatus.Resolved);
        t.ResolvedAt.Should().NotBeNull();
        t.DomainEvents.OfType<TicketResolvedEvent>().Should().HaveCount(1);
    }

    [Fact]
    public void Resolve_AlreadyResolved_ShouldThrow()
    {
        var t = Ticket.Create(Guid.NewGuid(), Guid.NewGuid(), "Sorun");
        t.Resolve();

        var act = () => t.Resolve();
        act.Should().Throw<BusinessRuleException>();
    }
}
