using Api.Data.Models;

namespace Api.Services.Abstractions;

public interface IJwtService
{
    string GenerateToken(
        ApplicationUser applicationUser);
}