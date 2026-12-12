using InvestmentPortfolio.Api.Extensions;
using InvestmentPortfolio.Core.Handlers;
using InvestmentPortfolio.Core.Requests.Assets;
using InvestmentPortfolio.Core.Responses.Commom;
using InvestmentPortfolio.Core.Services;

namespace InvestmentPortfolio.Api.Endpoints.Assets;

public static class SyncAssetDividendsEndpoint
{
    public static void Map(WebApplication app)
    {
        app.MapPost("v1/assets/{ticker}/dividends/sync", async (string ticker, int? months, DateTime? from, DateTime? to, IAssetHandler handler, CancellationToken ct) =>
        {
            var result = await handler.SyncDividendEventsAsync(new GetAssetDividendEventsRequest { Ticker = ticker, Months = months, From = from, To = to }, ct);
            return result.IsSuccess ? Results.Ok(result) : Results.Json(result, statusCode: result.Code);
        })
        .RequireRateLimiting(BuilderExtension.ExternalApiRateLimit)
        .WithName("SyncAssetDividends")
        .WithTags("Assets")
        .WithSummary("Gravar dividendos de um ativo")
        .WithDescription("Consulta os eventos de dividendos na API externa e grava os que ainda não existem, conforme a posição em cada data.")
        .Produces<Response<List<DividendEvent>>>(StatusCodes.Status200OK)
        .Produces<Response<List<DividendEvent>>>(StatusCodes.Status400BadRequest)
        .Produces<Response<List<DividendEvent>>>(StatusCodes.Status404NotFound);
    }
}
