using System.Net;
using InvestmentPortfolio.Api.Handlers;
using InvestmentPortfolio.Core.Requests.Assets;
using InvestmentPortfolio.Infra.Services;
using InvestmentPortfolio.Tests.Fakes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace InvestmentPortfolio.Tests.Handlers;

[TestClass]
public class ErrorLoggingTests
{
    private sealed class LoggerCaptura<T> : ILogger<T>
    {
        public List<(LogLevel Nivel, Exception? Erro)> Registros { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Registros.Add((logLevel, exception));
    }

    private sealed class RespostaInvalida : HttpMessageHandler, IHttpClientFactory
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("nao e json") });

        public HttpClient CreateClient(string name) => new(this, false) { BaseAddress = new Uri("https://exemplo.test/") };
    }

    [TestMethod]
    public async Task Dado_FalhaNoBanco_Quando_HandlerChamado_Entao_RegistraExcecaoERetornaCode500()
    {
        var context = InvestmentContextFake.Create();
        context.Dispose();
        var logger = new LoggerCaptura<AssetHandler>();
        var handler = new AssetHandler(context, new MarketDataServiceFake(), new AssetPriceHistoryServiceFake(), logger);

        var response = await handler.GetByIdAsync(new GetAssetByIdRequest { Id = Guid.NewGuid() });

        Assert.AreEqual(500, response.Code);
        Assert.AreEqual(LogLevel.Error, logger.Registros.Single().Nivel);
        Assert.IsInstanceOfType<ObjectDisposedException>(logger.Registros.Single().Erro);
    }

    [TestMethod]
    public async Task Dado_RespostaInvalidaDaApiExterna_Quando_PrecoConsultado_Entao_RegistraExcecao()
    {
        var logger = new LoggerCaptura<YahooFinanceMarketDataService>();
        var service = new YahooFinanceMarketDataService(new RespostaInvalida(), new ConfigurationBuilder().Build(), logger);

        var price = await service.GetCurrentPriceAsync("PETR4");

        Assert.IsNull(price);
        Assert.AreEqual(LogLevel.Error, logger.Registros.Single().Nivel);
        Assert.IsNotNull(logger.Registros.Single().Erro);
    }
}
