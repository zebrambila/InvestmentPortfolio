using InvestmentPortfolio.Core.Responses.Commom;

namespace InvestmentPortfolio.Api.Extensions;

/// <summary>
/// Recusa escritas disparadas por páginas de outras origens. O CORS só impede a leitura da resposta,
/// não a execução. Chamadas sem o cabeçalho Origin (curl, scripts) não vêm de um navegador e passam.
/// </summary>
public static class OriginCheckExtension
{
    public static void UseOriginCheck(this WebApplication app)
    {
        var allowedOrigins = app.Configuration.GetAllowedOrigins();

        app.Use(async (context, next) =>
        {
            var request = context.Request;
            if (!IsAllowed(request.Method, request.Headers.Origin, $"{request.Scheme}://{request.Host}", allowedOrigins))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(
                    new Response<object?>(null, StatusCodes.Status403Forbidden, "Origem não permitida"));
                return;
            }

            await next(context);
        });
    }

    public static bool IsAllowed(string method, string? origin, string selfOrigin, string[] allowedOrigins)
        => HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method)
           || string.IsNullOrEmpty(origin)
           || string.Equals(origin, selfOrigin, StringComparison.OrdinalIgnoreCase)
           || allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase);
}
