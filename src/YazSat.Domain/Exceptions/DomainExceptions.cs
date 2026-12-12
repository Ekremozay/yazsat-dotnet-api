namespace YazSat.Domain.Exceptions;

public abstract class DomainException(string message) : Exception(message);
public sealed class NotFoundException(string entity, object key) : DomainException($"{entity} bulunamadi: {key}");
public sealed class BusinessRuleException(string message) : DomainException(message);
public sealed class UnauthorizedException(string message = "Bu islem icin yetkiniz yok.") : DomainException(message);
public sealed class ConflictException(string message) : DomainException(message);
public sealed class InvalidStatusTransitionException(string entity, string from, string to)
    : DomainException($"{entity}: '{from}' -> '{to}' gecisi gecersiz.");
