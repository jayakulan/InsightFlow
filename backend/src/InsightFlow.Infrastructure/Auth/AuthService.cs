using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Auth;
using InsightFlow.Application.DTOs.Workspace;
using InsightFlow.Application.Interfaces;
using InsightFlow.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace InsightFlow.Infrastructure.Auth;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    ITokenService tokenService,
    IWorkspaceService workspaceService,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existingUser = await userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var preferredTheme = request.PreferredTheme?.Trim().ToLowerInvariant() is "light"
            ? "light"
            : "dark";

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FullName = request.FullName.Trim(),
            PreferredTheme = preferredTheme,
            CreatedAtUtc = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            throw new BadRequestException(errors);
        }

        var defaultWorkspaceName = string.IsNullOrWhiteSpace(request.WorkspaceName)
            ? $"{user.FullName.Split(' ')[0]}'s Workspace"
            : request.WorkspaceName.Trim();

        var workspaceDescription = string.IsNullOrWhiteSpace(request.WorkspaceDescription)
            ? "Default personal analytics workspace"
            : request.WorkspaceDescription.Trim();

        await workspaceService.CreateWorkspaceAsync(
            user.Id,
            new CreateWorkspaceRequest(defaultWorkspaceName, workspaceDescription),
            cancellationToken);

        var (token, expiresAtUtc) = tokenService.GenerateAccessToken(user);

        return new AuthResponse(token, expiresAtUtc, MapProfile(user));
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(normalizedEmail);
        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        user.LastLoginAtUtc = DateTime.UtcNow;
        await userManager.UpdateAsync(user);

        var (token, expiresAtUtc) = tokenService.GenerateAccessToken(user);
        return new AuthResponse(token, expiresAtUtc, MapProfile(user));
    }

    public async Task RequestPasswordResetAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(normalizedEmail);
        if (user is null)
        {
            // Avoid account enumeration
            return;
        }

        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
        logger.LogInformation(
            "Password reset token generated for user {UserId}. Email delivery is queued for future SMTP integration. Token length: {Length}",
            user.Id,
            resetToken.Length);
    }

    public async Task<UserProfileDto> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User not found.");

        return MapProfile(user);
    }

    private static UserProfileDto MapProfile(ApplicationUser user) =>
        new(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            user.AvatarUrl,
            user.PreferredTheme,
            user.CreatedAtUtc);
}
