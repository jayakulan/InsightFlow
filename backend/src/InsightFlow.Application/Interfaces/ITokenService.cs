using InsightFlow.Domain.Entities;

namespace InsightFlow.Application.Interfaces;

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(ApplicationUser user);
}
