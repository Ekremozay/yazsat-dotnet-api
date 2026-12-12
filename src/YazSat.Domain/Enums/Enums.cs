namespace YazSat.Domain.Enums;

public enum ProductStatus  { Draft, PendingReview, Approved, Published, Rejected, Archived }
public enum OrderStatus    { Pending, Processing, Paid, Failed, Refunded, Cancelled }
public enum TicketStatus   { Open, InProgress, WaitingCustomer, WaitingDeveloper, Resolved, Closed }
public enum TicketPriority { Low, Normal, High, Critical }
public enum SupportPlanType { Lifetime, Monthly, Yearly, OneTime }
public enum CommissionTier { Standard, Silver, Gold, Platinum }
public enum EntryType      { Credit, Debit, Reversal, Payout, Adjustment }
public enum GibStatus      { Pending, Sent, Accepted, Rejected }
public enum MediaType      { Image, Video, Screenshot, Document }
public enum InvoiceType    { EArsiv, EFatura }
public enum RefundStatus   { Pending, Processing, Completed, Failed }
public enum PortfolioStatus { Pending, Active, Paused, Terminated }
public enum NotificationStatus { Pending, Sent, Failed, Bounced }
