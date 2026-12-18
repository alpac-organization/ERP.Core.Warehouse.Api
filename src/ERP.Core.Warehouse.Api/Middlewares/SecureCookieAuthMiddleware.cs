using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

using ERP.Core.Infrastructure.Attributes;

namespace ERP.Core.Warehouse.Api.Middlewares
{
    public sealed class SecureCookieAuthMiddleware(RequestDelegate _next, IConfiguration _configuration)
    {
        public const string AccessTokenCookieName = "erp_access_token";
        public const string CsrfTokenCookieName = "erp_csrf_token";
        public const string CsrfHeaderName = "X-CSRF-Token";

        private static readonly HashSet<string> MutatingMethods = new(StringComparer.OrdinalIgnoreCase)
        {
            HttpMethods.Post,
            HttpMethods.Put,
            HttpMethods.Patch,
            HttpMethods.Delete
        };

        public async Task InvokeAsync(HttpContext context)
        {
            var endpoint = context.GetEndpoint();
            var hasTokenAttribute = endpoint?.Metadata.GetMetadata<HasTokenAttribute>();

            if (hasTokenAttribute is null)
            {
                await _next(context);
                return;
            }

            var (token, fromCookie) = ExtractToken(context);
            if (string.IsNullOrWhiteSpace(token))
            {
                await ReturnError(context, HttpStatusCode.Unauthorized, "Missing_Token", "Se requiere una sesión autenticada para acceder a este recurso.");
                return;
            }

            if (fromCookie && MutatingMethods.Contains(context.Request.Method))
            {
                if (!ValidateCsrf(context))
                {
                    await ReturnError(context, HttpStatusCode.Forbidden, "Invalid_Csrf_Token", "Token CSRF inválido o ausente.");
                    return;
                }
            }

            var jwtKey = _configuration["Jwt:Key"];
            if (string.IsNullOrWhiteSpace(jwtKey))
            {
                await ReturnError(context, HttpStatusCode.InternalServerError, "Auth_Config_Error", "La configuración de firma JWT no está disponible.");
                return;
            }

            var issuer = _configuration["Jwt:Issuer"];
            var audience = _configuration["Jwt:Audience"];

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                ValidateIssuer = !string.IsNullOrWhiteSpace(issuer),
                ValidIssuer = issuer,
                ValidateAudience = !string.IsNullOrWhiteSpace(audience),
                ValidAudience = audience
            };

            ClaimsPrincipal principal;
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler { MapInboundClaims = false };
                principal = tokenHandler.ValidateToken(token, validationParameters, out _);
            }
            catch (SecurityTokenExpiredException)
            {
                await ReturnError(context, HttpStatusCode.Unauthorized, "Token_Expired", "La sesión ha expirado.");
                return;
            }
            catch (Exception)
            {
                await ReturnError(context, HttpStatusCode.Unauthorized, "Invalid_Token", "El token proporcionado no es válido.");
                return;
            }

            var userIdStr = principal.FindFirst("user_id")?.Value
                ?? principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            if (!Guid.TryParse(userIdStr, out var userId))
            {
                await ReturnError(context, HttpStatusCode.Unauthorized, "Invalid_Token", "El identificador de usuario en el token no es válido.");
                return;
            }

            var tokenCompanyIdStr = principal.FindFirst("company_id")?.Value;
            var routeCompanyStr = context.Request.RouteValues.TryGetValue("company_id", out var c1) ? c1?.ToString()
                : context.Request.RouteValues.TryGetValue("companie_id", out var c2) ? c2?.ToString()
                : null;

            if (!string.IsNullOrWhiteSpace(tokenCompanyIdStr) &&
                !string.IsNullOrWhiteSpace(routeCompanyStr) &&
                Guid.TryParse(tokenCompanyIdStr, out var tokenCompanyId) &&
                Guid.TryParse(routeCompanyStr, out var routeCompanyId) &&
                tokenCompanyId != routeCompanyId)
            {
                await ReturnError(context, HttpStatusCode.Forbidden, "Company_Mismatch", "No tiene autorización para operar en esta empresa.");
                return;
            }

            context.User = principal;
            context.Items["UserId"] = userId.ToString();
            context.Items["SessionId"] = principal.FindFirst("session_id")?.Value;
            context.Items["CompanyId"] = tokenCompanyIdStr;
            context.Items["BranchId"] = principal.FindFirst("branch_id")?.Value;
            context.Items["UserType"] = principal.FindFirst("user_type")?.Value;

            await _next(context);
        }

        private static (string? token, bool fromCookie) ExtractToken(HttpContext context)
        {
            if (context.Request.Cookies.TryGetValue(AccessTokenCookieName, out var cookieToken) &&
                !string.IsNullOrWhiteSpace(cookieToken))
            {
                return (cookieToken.Trim(), true);
            }

            var authHeader = context.Request.Headers.Authorization.ToString();
            if (!string.IsNullOrWhiteSpace(authHeader) &&
                authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return (authHeader["Bearer ".Length..].Trim(), false);
            }

            return (null, false);
        }

        private static bool ValidateCsrf(HttpContext context)
        {
            if (!context.Request.Cookies.TryGetValue(CsrfTokenCookieName, out var cookieCsrf) ||
                string.IsNullOrWhiteSpace(cookieCsrf))
            {
                return false;
            }

            var headerCsrf = context.Request.Headers[CsrfHeaderName].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(headerCsrf))
            {
                return false;
            }

            var cookieBytes = Encoding.UTF8.GetBytes(cookieCsrf.Trim());
            var headerBytes = Encoding.UTF8.GetBytes(headerCsrf.Trim());
            return cookieBytes.Length == headerBytes.Length &&
                   CryptographicOperations.FixedTimeEquals(cookieBytes, headerBytes);
        }

        private static readonly JsonSerializerOptions ErrorJsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private static async Task ReturnError(HttpContext context, HttpStatusCode statusCode, string typeError, string description)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)statusCode;

            var response = new
            {
                Status = (int)statusCode,
                Error = new
                {
                    TypeError = typeError,
                    Description = description
                },
                CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response, ErrorJsonOptions));
        }
    }
}
