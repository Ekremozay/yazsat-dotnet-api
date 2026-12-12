using System.Net;
using System.Text.Json;
using YazSat.Application.Common.Models;
using YazSat.Domain.Exceptions;

namespace YazSat.API.Middleware;

public class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await next(ctx);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(ctx, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext ctx, Exception ex)
    {
        var (status, message, errors) = ex switch
        {
            Domain.Exceptions.ValidationException ve =>
                (HttpStatusCode.BadRequest, "Doğrulama hatası", ve.Errors),

            NotFoundException nfe =>
                (HttpStatusCode.NotFound, nfe.Message, Enumerable.Empty<string>()),

            UnauthorizedException ue =>
                (HttpStatusCode.Forbidden, ue.Message, Enumerable.Empty<string>()),

            BusinessRuleException bre =>
                (HttpStatusCode.UnprocessableEntity, bre.Message, Enumerable.Empty<string>()),

            InvalidStatusTransitionException iste =>
                (HttpStatusCode.UnprocessableEntity, iste.Message, Enumerable.Empty<string>()),

            ConflictException ce =>
                (HttpStatusCode.Conflict, ce.Message, Enumerable.Empty<string>()),

            _ => (HttpStatusCode.InternalServerError,
                  "Beklenmeyen bir hata oluştu.",
                  Enumerable.Empty<string>()),
        };

        if (status == HttpStatusCode.InternalServerError)
            logger.LogError(ex, "Unhandled exception");

        var response = ApiResponse<object>.Fail(errors.Any() ? errors : [message], message);
        ctx.Response.StatusCode  = (int)status;
        ctx.Response.ContentType = "application/json";

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        });
        await ctx.Response.WriteAsync(json);
    }
}
