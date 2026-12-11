using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using BibliotecaApi.Application.Api.Responses;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace BibliotecaApi.Infrastructure.Auth;


// Autenticação por API Token simples: o cliente envia "Authorization: Bearer &lt;token&gt;"
// e o token é comparado com o valor configurado em Auth:ApiToken.

public class ApiTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "ApiToken";
    private const string BearerPrefix = "Bearer ";

    private readonly IConfiguration _configuration;

    public ApiTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IConfiguration configuration) : base(options, logger, encoder)
    {
        _configuration = configuration;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string authorization = Request.Headers.Authorization.ToString();

        if (string.IsNullOrWhiteSpace(authorization))
            return Task.FromResult(AuthenticateResult.NoResult());

        if (!authorization.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.Fail("Esquema de autorização inválido."));

        string tokenRecebido = authorization.Substring(BearerPrefix.Length).Trim();
        string? tokenEsperado = _configuration["Auth:ApiToken"];

        if (string.IsNullOrEmpty(tokenEsperado) || !TokensIguais(tokenRecebido, tokenEsperado))
            return Task.FromResult(AuthenticateResult.Fail("Token inválido."));

        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "api-client") }, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        await Response.WriteAsJsonAsync(ApiResponse<object>.Falha("Token de autenticação ausente ou inválido."));
    }

    // Comparação em tempo constante para não vazar informação do token por timing.
    private static bool TokensIguais(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
