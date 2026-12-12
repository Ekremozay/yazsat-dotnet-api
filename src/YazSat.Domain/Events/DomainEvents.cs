using YazSat.Domain.Common;

namespace YazSat.Domain.Events;

public record UserRegisteredEvent(Guid UserId, string Email) : BaseDomainEvent;
public record UserEmailVerifiedEvent(Guid UserId) : BaseDomainEvent;
public record ProductSubmittedForReviewEvent(Guid ProductId, Guid DeveloperId) : BaseDomainEvent;
public record ProductApprovedEvent(Guid ProductId, Guid ReviewerId) : BaseDomainEvent;
public record ProductRejectedEvent(Guid ProductId, Guid ReviewerId, string Reason) : BaseDomainEvent;
public record ProductPublishedEvent(Guid ProductId) : BaseDomainEvent;
public record OrderCreatedEvent(Guid OrderId, Guid CustomerId, Guid ProductId, decimal Amount) : BaseDomainEvent;
public record OrderPaidEvent(Guid OrderId, string ProviderRef) : BaseDomainEvent;
public record OrderRefundedEvent(Guid OrderId, decimal Amount, string Reason) : BaseDomainEvent;
public record TicketCreatedEvent(Guid TicketId, Guid RequesterId, string Priority) : BaseDomainEvent;
public record TicketAssignedEvent(Guid TicketId, Guid AssigneeId) : BaseDomainEvent;
public record TicketResolvedEvent(Guid TicketId, TimeSpan ResolutionTime) : BaseDomainEvent;
public record TicketSlaBreachedEvent(Guid TicketId, DateTime SlaDeadline) : BaseDomainEvent;
public record ReviewSubmittedEvent(Guid ReviewId, Guid ProductId, int Rating) : BaseDomainEvent;
