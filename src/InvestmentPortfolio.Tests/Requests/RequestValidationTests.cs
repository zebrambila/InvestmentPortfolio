using System.ComponentModel.DataAnnotations;
using InvestmentPortfolio.Core.Enums;
using InvestmentPortfolio.Core.Requests.Assets;
using InvestmentPortfolio.Core.Requests.Dividends;
using InvestmentPortfolio.Core.Requests.Transactions;

namespace InvestmentPortfolio.Tests.Requests;

[TestClass]
public class RequestValidationTests
{
    private static string[] CamposInvalidos(object request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results.SelectMany(r => r.MemberNames).Distinct().Order().ToArray();
    }

    [TestMethod]
    public void Dado_RequestsPreenchidos_Quando_Validados_Entao_NaoHaErros()
    {
        object[] requests =
        [
            new CreateAssetRequest { Ticker = "PETR4", Type = EAssetType.Ações },
            new UpdateAssetRequest { Ticker = "PETR4", Type = EAssetType.FIIs },
            new CreateTransactionRequest { AssetId = Guid.NewGuid(), Type = EOperationType.Compra, Quantity = 1, UnitPrice = 10, DateBuySell = DateTime.Today, Custodian = ECustodian.BTG },
            new UpdateTransactionRequest { Type = EOperationType.Venda, Quantity = 1, UnitPrice = 10, DateBuySell = DateTime.Today, Custodian = ECustodian.Itau },
            new CreateDividendRequest { AssetId = Guid.NewGuid(), ReceiptDate = DateTime.Today, TotalFinancial = 1, Custodian = ECustodian.BTG },
            new UpdateDividendRequest { ReceiptDate = DateTime.Today, TotalFinancial = 1, Custodian = ECustodian.Itau },
        ];

        foreach (var request in requests)
            CollectionAssert.AreEqual(Array.Empty<string>(), CamposInvalidos(request), request.GetType().Name);
    }

    [TestMethod]
    public void Dado_CamposOmitidos_Quando_Validados_Entao_SaoRejeitados()
    {
        CollectionAssert.AreEqual(new[] { "Ticker", "Type" }, CamposInvalidos(new CreateAssetRequest()));
        CollectionAssert.AreEqual(new[] { "Ticker", "Type" }, CamposInvalidos(new UpdateAssetRequest()));
        CollectionAssert.AreEqual(
            new[] { "AssetId", "Custodian", "DateBuySell", "Quantity", "Type", "UnitPrice" },
            CamposInvalidos(new CreateTransactionRequest()));
        CollectionAssert.AreEqual(
            new[] { "Custodian", "DateBuySell", "Quantity", "Type", "UnitPrice" },
            CamposInvalidos(new UpdateTransactionRequest()));
        CollectionAssert.AreEqual(
            new[] { "AssetId", "Custodian", "ReceiptDate", "TotalFinancial" },
            CamposInvalidos(new CreateDividendRequest()));
        CollectionAssert.AreEqual(
            new[] { "Custodian", "ReceiptDate", "TotalFinancial" },
            CamposInvalidos(new UpdateDividendRequest()));
    }

    [TestMethod]
    public void Dado_EnumInexistente_Quando_Validado_Entao_EhRejeitado()
    {
        var request = new CreateTransactionRequest
        {
            AssetId = Guid.NewGuid(), Type = (EOperationType)99, Quantity = 1, UnitPrice = 10,
            DateBuySell = DateTime.Today, Custodian = (ECustodian)99
        };

        CollectionAssert.AreEqual(new[] { "Custodian", "Type" }, CamposInvalidos(request));
    }

    [TestMethod]
    public void Dado_PaginacaoForaDoLimite_Quando_Validada_Entao_EhRejeitada()
    {
        var max = InvestmentPortfolio.Core.Configuration.MaxPageSize;

        CollectionAssert.AreEqual(Array.Empty<string>(), CamposInvalidos(new GetAllAssetsRequest { PageSize = max }));
        foreach (object request in new object[]
                 {
                     new GetAllAssetsRequest { PageNumber = 0, PageSize = max + 1 },
                     new GetAllDividendsRequest { PageNumber = 0, PageSize = max + 1 },
                     new GetAllTransactionsRequest { PageNumber = 0, PageSize = max + 1 },
                 })
            CollectionAssert.AreEqual(new[] { "PageNumber", "PageSize" }, CamposInvalidos(request), request.GetType().Name);
    }

    [TestMethod]
    public void Dado_MesesForaDoLimite_Quando_BackfillValidado_Entao_EhRejeitado()
    {
        var max = InvestmentPortfolio.Core.Configuration.MaxPeriodMonths;

        CollectionAssert.AreEqual(Array.Empty<string>(), CamposInvalidos(new BackfillPricesRequest()));
        CollectionAssert.AreEqual(Array.Empty<string>(), CamposInvalidos(new BackfillPricesRequest { Months = max }));
        CollectionAssert.AreEqual(new[] { "Months" }, CamposInvalidos(new BackfillPricesRequest { Months = max + 1 }));
    }

    [TestMethod]
    [DataRow("PETR4", true)]
    [DataRow("taee11", true)]
    [DataRow("AAPL#", false)]
    [DataRow("A?X=1", false)]
    [DataRow("../../X", false)]
    [DataRow("PETR 4", false)]
    public void Dado_Ticker_Quando_Validado_Entao_AceitaSomenteLetrasENumeros(string ticker, bool valido)
    {
        var esperado = valido ? Array.Empty<string>() : ["Ticker"];

        CollectionAssert.AreEqual(esperado, CamposInvalidos(new CreateAssetRequest { Ticker = ticker, Type = EAssetType.Ações }));
        CollectionAssert.AreEqual(esperado, CamposInvalidos(new UpdateAssetRequest { Ticker = ticker, Type = EAssetType.Ações }));
    }
}
