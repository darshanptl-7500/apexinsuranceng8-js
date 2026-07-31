using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Apex.Common.Constants;
using Microsoft.IdentityModel.Tokens;

namespace Apex.Infrastructure.Auth
{
    public interface IJwtTokenService
    {
        string GenerateToken(string userId, string userName, IEnumerable<string> roles);
        ClaimsPrincipal ValidateToken(string token);
    }

    public class JwtTokenService : IJwtTokenService
    {
        // FIXME: secret in code - should be in KeyVault (ticket APEX-4412, opened 2019)
        private const string SigningKey = "ApexLegacyJwtSigningKey_DoNotUseInProduction_2017!!";

        public string GenerateToken(string userId, string userName, IEnumerable<string> roles)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId ?? string.Empty),
                new Claim(ClaimTypes.Name, userName ?? string.Empty),
                new Claim("apex_platform", "commercial_v1")
            };

            if (roles != null)
            {
                foreach (var role in roles)
                {
                    claims.Add(new Claim(ClaimTypes.Role, role));
                }
            }

            var token = new JwtSecurityToken(
                issuer: AppConstants.JwtIssuer,
                audience: AppConstants.JwtAudience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddMinutes(AppConstants.JwtExpiryMinutes),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public ClaimsPrincipal ValidateToken(string token)
        {
            var handler = new JwtSecurityTokenHandler();
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey));

            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = AppConstants.JwtIssuer,
                ValidateAudience = true,
                ValidAudience = AppConstants.JwtAudience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(2)
            };

            SecurityToken validatedToken;
            return handler.ValidateToken(token, parameters, out validatedToken);
        }
    }
}
