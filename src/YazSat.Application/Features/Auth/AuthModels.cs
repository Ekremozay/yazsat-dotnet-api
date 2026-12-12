namespace YazSat.Application.Features.Auth;

public record LoginRequest(string Email, string Password);
public record RegisterRequest(string Email, string Password, string DisplayName);
public record RefreshTokenRequest(string RefreshToken);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record ForgotPasswordRequest(string Email);
public record ResetPasswordRequest(string Token, string NewPassword);

public record AuthTokenDto(
    string AccessToken, string RefreshToken,
    DateTime ExpiresAt, Guid UserId,
    string Email, string DisplayName, IEnumerable<string> Roles);
