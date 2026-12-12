using InvestmentPortfolio.Api.Handlers;
using InvestmentPortfolio.Core.Entities;
using InvestmentPortfolio.Core.Enums;
using InvestmentPortfolio.Core.Requests.Assets;
using InvestmentPortfolio.Core.Requests.Patrimony;
using InvestmentPortfolio.Tests.Fakes;

namespace InvestmentPortfolio.Tests.Handlers;

[TestClass]
public class PeriodLimitTests
{
    [TestMethod]
    public async Task Dado_PeriodoLongoDemais_Quando_EvolucaoPatrimonialChamada_Entao_RetornaCode400()
    {
        using var context = InvestmentContextFake.Create();
        var handler = new PatrimonyHandler(context);

        var response = await handler.GetEvolutionByMonthAsync(new GetPatrimonyEvolutionRequest
        {
            DateFrom = new DateTime(1, 1, 1),
            DateTo = new DateTime(2026, 1, 1)
        });

        Assert.AreEqual(400, response.Code);
    }

    [TestMethod]
    public async Task Dado_PeriodoLongoDemais_Quando_EventosDeDividendosChamados_Entao_RetornaCode400()
    {
        using var context = InvestmentContextFake.Create();
        context.Assets.Add(new Asset("PETR4", "Petrobras", EAssetType.Ações));
        await context.SaveChangesAsync();
        var handler = new AssetHandler(context, new MarketDataServiceFake(), new AssetPriceHistoryServiceFake());

        var porMeses = await handler.GetDividendEventsAsync(new GetAssetDividendEventsRequest { Ticker = "PETR4", Months = 121 });
        var porDatas = await handler.GetDividendEventsAsync(new GetAssetDividendEventsRequest
        {
            Ticker = "PETR4", From = new DateTime(1900, 1, 1), To = new DateTime(2026, 1, 1)
        });

        Assert.AreEqual(400, porMeses.Code);
        Assert.AreEqual(400, porDatas.Code);
    }
}
