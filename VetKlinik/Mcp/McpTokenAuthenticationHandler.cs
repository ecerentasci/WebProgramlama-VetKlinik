using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Data;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// "McpToken" kimlik doğrulama şeması: Authorization: Bearer vk_... başlığındaki anahtarın
// hash'ini veritabanında arar. Bulursa kullanıcıyı ve rollerini ClaimsPrincipal olarak kurar.
// Anahtar yok, yanlış ya da iptal edilmişse kimlik doğrulanmaz → /mcp 401 döner.
public class McpTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpToken";

    private readonly IMcpAnahtarService _anahtarService;
    private readonly UserManager<AppUser> _userManager;

    public McpTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
        IMcpAnahtarService anahtarService, UserManager<AppUser> userManager)
        : base(options, logger, encoder)
    {
        _anahtarService = anahtarService;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult(); // başlık yok → challenge (401)

        var kayit = await _anahtarService.DogrulaAsync(baslik["Bearer ".Length..].Trim());
        if (kayit == null)
            return AuthenticateResult.Fail("MCP erişim anahtarı geçersiz veya iptal edilmiş.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kayit.UserId),
            new(ClaimTypes.Name, kayit.User.Email ?? kayit.UserId)
        };
        foreach (var rol in await _userManager.GetRolesAsync(kayit.User))
            claims.Add(new Claim(ClaimTypes.Role, rol));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SemaAdi));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SemaAdi));
    }

    // 401 cevabına istemcinin ne göndermesi gerektiğini yaz
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = $"Bearer realm=\"VetKlinik MCP\"";
        return Task.CompletedTask;
    }
}
