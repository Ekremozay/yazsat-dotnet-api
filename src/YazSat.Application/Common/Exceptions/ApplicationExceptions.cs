namespace YazSat.Application.Common.Exceptions;

public class ValidationException(IEnumerable<FluentError> errors) : Exception("Dogrulama hatasi")
{
    public IEnumerable<FluentError> Errors { get; } = errors;
}

public record FluentError(string Field, string Message);
