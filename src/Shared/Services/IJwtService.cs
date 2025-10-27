using OKX.Cosmos.Shared.Models;
using System.Security.Claims;

namespace OKX.Cosmos.Shared.Services;

public interface IJwtService
{
    string GenerateAccessToken(User user);
    string GenerateRefreshToken();
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
    bool ValidateToken(string token);
}