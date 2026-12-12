using System.Net;
using InvestmentPortfolio.Infra.Services;
using Microsoft.Extensions.Configuration;

namespace InvestmentPortfolio.Tests.Services;

[TestClass]
public class YahooFinanceUrlTests
{
    private sealed class CapturaHandler : HttpMessageHandler
    {
        public List<Uri> Chamadas { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Chamadas.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    private sealed class FabricaFake(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
            => new(handler, disposeHandler: false) { BaseAddress = new Uri("https://exemplo.test/") };
    }

    [TestMethod]
    public async Task Dado_TickerComCaracteresDeUrl_Quando_ConsultadoNaApiExterna_Entao_VaiEscapado()
    {
        var captura = new CapturaHandler();
        var service = new YahooFinanceMarketDataService(new FabricaFake(captura), new ConfigurationBuilder().Build());

        await service.GetCurrentPriceAsync("../../x#");
        await service.GetHistoricalClosePricesAsync("../../x#", [new DateTime(2026, 1, 30)]);
        await service.GetDividendEventsAsync("../../x#", new DateTime(2026, 1, 1), new DateTime(2026, 1, 30));

        Assert.HasCount(3, captura.Chamadas);
        foreach (var uri in captura.Chamadas)
            Assert.AreEqual("/v8/finance/chart/..%2F..%2FX%23.SA", uri.AbsolutePath);
    }

    private sealed class RespostaDividendo : HttpMessageHandler
    {
        public List<Uri> Chamadas { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Chamadas.Add(request.RequestUri!);
            // 1768482000 = 15/01/2026 13:00 UTC
            const string json = """
                {"chart":{"result":[{"events":{"dividends":{"1768482000":{"date":1768482000,"amount":1.5}}}}]}}
                """;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }

    [TestMethod]
    [DataRow(DateTimeKind.Local)]
    [DataRow(DateTimeKind.Utc)]
    [DataRow(DateTimeKind.Unspecified)]
    public async Task Dado_QualquerTipoDeData_Quando_DividendosConsultados_Entao_ChamaApiERetornaDataSemFuso(DateTimeKind tipo)
    {
        var resposta = new RespostaDividendo();
        var service = new YahooFinanceMarketDataService(new FabricaFake(resposta), new ConfigurationBuilder().Build());

        var eventos = await service.GetDividendEventsAsync("PETR4",
            DateTime.SpecifyKind(new DateTime(2026, 1, 1), tipo), DateTime.SpecifyKind(new DateTime(2026, 1, 31), tipo));

        Assert.HasCount(1, resposta.Chamadas);
        StringAssert.Contains(resposta.Chamadas[0].Query, "period1=1767225600&period2=1769817600");
        Assert.AreEqual(new DateTime(2026, 1, 15), eventos.Single().Date);
        Assert.AreEqual(DateTimeKind.Unspecified, eventos.Single().Date.Kind);
    }
}
