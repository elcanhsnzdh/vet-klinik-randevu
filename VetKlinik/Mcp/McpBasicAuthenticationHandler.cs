using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Models;

namespace VetKlinik.Mcp;

/// <summary>
/// /mcp ucunu korur. MCP istemcileri (MCP Inspector, Claude Desktop) çerezle oturum açamaz; bu yüzden
/// "Authorization: Basic base64(e-posta:parola)" başlığı kabul edilir ve normal Identity hesabıyla doğrulanır.
/// Yeni bir parola veya anahtar saklanmaz. Üretimde yalnızca HTTPS üzerinden kullanılmalıdır.
/// </summary>
public class McpBasicAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpBasic";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public McpBasicAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
        : base(options, logger, encoder)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var header)
            || !"Basic".Equals(header.Scheme, StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(header.Parameter))
        {
            return AuthenticateResult.NoResult();
        }

        string credentials;
        try
        {
            credentials = Encoding.UTF8.GetString(Convert.FromBase64String(header.Parameter));
        }
        catch (FormatException)
        {
            return AuthenticateResult.Fail("Geçersiz Authorization başlığı.");
        }

        var separator = credentials.IndexOf(':');
        if (separator <= 0)
        {
            return AuthenticateResult.Fail("Geçersiz Authorization başlığı.");
        }

        var user = await _userManager.FindByEmailAsync(credentials[..separator]);
        // Aynı hata mesajı: hesabın var olup olmadığı dışarıya sızmaz. Yanlış parola hesabı kilitler (lockout).
        if (user is null
            || !(await _signInManager.CheckPasswordSignInAsync(user, credentials[(separator + 1)..], lockoutOnFailure: true)).Succeeded)
        {
            return AuthenticateResult.Fail("E-posta veya parola hatalı.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id)
        };
        claims.AddRange((await _userManager.GetRolesAsync(user)).Select(role => new Claim(ClaimTypes.Role, role)));

        var identity = new ClaimsIdentity(claims, SchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Basic realm=\"VetKlinik MCP\"";
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }
}
