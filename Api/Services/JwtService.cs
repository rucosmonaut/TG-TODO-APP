using System.Security.Claims;
using System.Text;
using Api.Configurations;
using Api.Data.Models;
using Api.Services.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Api.Services;

public class JwtService(JwtSettings jwtSettings)
    : IJwtService
{
    public string GenerateToken(
        ApplicationUser applicationUser)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret));

        var creds = new SigningCredentials(
            key: key,
            algorithm: SecurityAlgorithms.HmacSha256);

        var claims = new ClaimsIdentity(
        [
            new Claim(JwtRegisteredClaimNames.Sub, applicationUser.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Name, applicationUser.Username),
            new Claim(JwtRegisteredClaimNames.Email, applicationUser.Email),
            new Claim("telegram_username", applicationUser.TelegramUsername ?? string.Empty)
        ]);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = claims,
            Expires = DateTime.UtcNow.AddMinutes(jwtSettings.ExpirationMinutes),
            SigningCredentials = creds,
            Audience = jwtSettings.Audience,
            Issuer = jwtSettings.Issuer
        };

        var handler = new JsonWebTokenHandler();

        var token = handler.CreateToken(tokenDescriptor);

        return token;
    }
}