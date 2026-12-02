namespace InsightFlow.Application.DTOs.Auth;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    string? WorkspaceName = null,
    string? WorkspaceDescription = null,
    string? PreferredTheme = null);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record ForgotPasswordRequest(
    string Email);

public sealed record UserProfileDto(
    Guid Id,
    string FullName,
    string Email,
    string? AvatarUrl,
    string PreferredTheme,
    DateTime CreatedAtUtc);

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    UserProfileDto User);
