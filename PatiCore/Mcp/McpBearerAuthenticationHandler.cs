using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using PatiCore.Models.Entities;

namespace PatiCore.Mcp;

public class McpBearerAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpBearer";
    public const string ProtectorPurpose = "PatiCore.McpAccessToken.v1";

    private readonly IDataProtector _protector;
    private readonly UserManager<ApplicationUser> _userManager;

    public McpBearerAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IDataProtectionProvider dataProtectionProvider,
        UserManager<ApplicationUser> userManager)
        : base(options, logger, encoder)
    {
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authHeaderValues))
            return AuthenticateResult.NoResult();

        var authHeader = authHeaderValues.ToString();
        if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var token = authHeader["Bearer ".Length..].Trim();
        if (string.IsNullOrEmpty(token))
            return AuthenticateResult.Fail("Boş Bearer token.");

        string payload;
        try
        {
            payload = _protector.Unprotect(token);
        }
        catch
        {
            return AuthenticateResult.Fail("Geçersiz veya bozulmuş MCP token.");
        }

        var parts = payload.Split('|');
        if (parts.Length != 2 || !long.TryParse(parts[1], out var expiresTicks))
            return AuthenticateResult.Fail("Geçersiz token formatı.");

        if (DateTimeOffset.UtcNow.UtcTicks > expiresTicks)
            return AuthenticateResult.Fail("MCP token süresi dolmuş. Lütfen web panelinden yeni bir token oluşturun.");

        var user = await _userManager.FindByIdAsync(parts[0]);
        if (user == null)
            return AuthenticateResult.Fail("Token sahibi kullanıcı bulunamadı.");

        var roles = await _userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }
}