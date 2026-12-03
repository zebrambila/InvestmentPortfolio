using InvestmentPortfolio.Api.Handlers;
using InvestmentPortfolio.Core.Entities;
using InvestmentPortfolio.Core.Enums;
using InvestmentPortfolio.Core.Requests.Transactions;
using InvestmentPortfolio.Infra.Data;
using InvestmentPortfolio.Tests.Fakes;

namespace InvestmentPortfolio.Tests.Handlers;

[TestClass]
public class TransactionHandlerTests
{
    private static async Task<Guid> SeedAssetAsync(InvestmentContext ctx)
    {
        var asset = new Asset("PETR4", "Petrobras", EAssetType.Ações);
        ctx.Assets.Add(asset);
        await ctx.SaveChangesAsync();
        return asset.Id;
    }

    [TestMethod]
    public async Task Dado_RequestValido_Quando_CreateAsyncChamado_Entao_TotalValueCalculado()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);

        var response = await handler.CreateAsync(new CreateTransactionRequest
        {
            AssetId = assetId,
            Type = EOperationType.Compra,
            Quantity = 100m,
            UnitPrice = 35m,
            DateBuySell = DateTime.UtcNow,
            Custodian = ECustodian.BTG
        });

        Assert.AreEqual(201, response.Code);
        Assert.AreEqual(3500m, response.Data!.TotalValue);
    }

    [TestMethod]
    public async Task Dado_AssetInexistente_Quando_CreateAsyncChamado_Entao_RetornaCode404()
    {
        using var ctx = InvestmentContextFake.Create();
        var handler = new TransactionHandler(ctx);

        var response = await handler.CreateAsync(new CreateTransactionRequest
        {
            AssetId = Guid.NewGuid(),
            Type = EOperationType.Compra,
            Quantity = 100m,
            UnitPrice = 35m,
            DateBuySell = DateTime.UtcNow,
            Custodian = ECustodian.BTG
        });

        Assert.AreEqual(404, response.Code);
    }

    [TestMethod]
    public async Task Dado_TransactionExistente_Quando_UpdateAsyncChamado_Entao_TotalValueRecalculado()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);
        var created = await handler.CreateAsync(new CreateTransactionRequest
        {
            AssetId = assetId, Type = EOperationType.Compra, Quantity = 100m, UnitPrice = 35m,
            DateBuySell = DateTime.UtcNow, Custodian = ECustodian.BTG
        });

        var response = await handler.UpdateAsync(new UpdateTransactionRequest
        {
            Id = created.Data!.Id,
            Type = EOperationType.Compra,
            Quantity = 50m,
            UnitPrice = 40m,
            DateBuySell = DateTime.UtcNow,
            Custodian = ECustodian.Itau
        });

        Assert.AreEqual(200, response.Code);
        Assert.AreEqual(2000m, response.Data!.TotalValue);
    }

    [TestMethod]
    public async Task Dado_TransactionInexistente_Quando_UpdateAsyncChamado_Entao_RetornaCode404()
    {
        using var ctx = InvestmentContextFake.Create();
        var handler = new TransactionHandler(ctx);

        var response = await handler.UpdateAsync(new UpdateTransactionRequest
        {
            Id = Guid.NewGuid(), Type = EOperationType.Compra, Quantity = 10m, UnitPrice = 10m,
            DateBuySell = DateTime.UtcNow, Custodian = ECustodian.BTG
        });

        Assert.AreEqual(404, response.Code);
    }

    [TestMethod]
    public async Task Dado_TransactionExistente_Quando_DeleteAsyncChamado_Entao_ExclusaoLogicaAplicada()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);
        var created = await handler.CreateAsync(new CreateTransactionRequest
        {
            AssetId = assetId, Type = EOperationType.Compra, Quantity = 100m, UnitPrice = 35m,
            DateBuySell = DateTime.UtcNow, Custodian = ECustodian.BTG
        });

        var response = await handler.DeleteAsync(new DeleteTransactionRequest { Id = created.Data!.Id });

        Assert.AreEqual(200, response.Code);
        var inDb = await ctx.Transactions.FindAsync(created.Data!.Id);
        Assert.IsTrue(inDb!.IsDeleted);
    }

    [TestMethod]
    public async Task Dado_TransactionExistente_Quando_GetByIdAsyncChamado_Entao_RetornaTransaction()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);
        var created = await handler.CreateAsync(new CreateTransactionRequest
        {
            AssetId = assetId, Type = EOperationType.Compra, Quantity = 100m, UnitPrice = 35m,
            DateBuySell = DateTime.UtcNow, Custodian = ECustodian.BTG
        });

        var response = await handler.GetByIdAsync(new GetTransactionByIdRequest { Id = created.Data!.Id });

        Assert.AreEqual(200, response.Code);
        Assert.AreEqual(created.Data!.Id, response.Data!.Id);
    }

    [TestMethod]
    public async Task Dado_TransactionsAtivas_Quando_GetAllAsyncChamado_Entao_RetornaListaPaginada()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);
        await handler.CreateAsync(new CreateTransactionRequest
        {
            AssetId = assetId, Type = EOperationType.Compra, Quantity = 100m, UnitPrice = 35m,
            DateBuySell = DateTime.UtcNow, Custodian = ECustodian.BTG
        });
        var t2 = await handler.CreateAsync(new CreateTransactionRequest
        {
            AssetId = assetId, Type = EOperationType.Venda, Quantity = 20m, UnitPrice = 40m,
            DateBuySell = DateTime.UtcNow, Custodian = ECustodian.Itau
        });
        await handler.DeleteAsync(new DeleteTransactionRequest { Id = t2.Data!.Id });

        var response = await handler.GetAllAsync(new GetAllTransactionsRequest { PageNumber = 1, PageSize = 25 });

        Assert.AreEqual(200, response.Code);
        Assert.AreEqual(1, response.TotalCount);
    }

    private static CreateTransactionRequest Tx(Guid assetId, EOperationType type, decimal qty, DateTime date) => new()
    {
        AssetId = assetId, Type = type, Quantity = qty, UnitPrice = 10m,
        DateBuySell = date, Custodian = ECustodian.BTG
    };

    [TestMethod]
    public async Task Dado_VendaMaiorQuePosicao_Quando_CreateAsyncChamado_Entao_RetornaCode400()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);
        await handler.CreateAsync(Tx(assetId, EOperationType.Compra, 100m, new DateTime(2025, 1, 10)));

        var response = await handler.CreateAsync(Tx(assetId, EOperationType.Venda, 101m, new DateTime(2025, 2, 1)));

        Assert.AreEqual(400, response.Code);
        Assert.AreEqual(1, ctx.Transactions.Count());
    }

    [TestMethod]
    public async Task Dado_VendaIgualAPosicao_Quando_CreateAsyncChamado_Entao_RetornaCode201()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);
        await handler.CreateAsync(Tx(assetId, EOperationType.Compra, 100m, new DateTime(2025, 1, 10)));

        var response = await handler.CreateAsync(Tx(assetId, EOperationType.Venda, 100m, new DateTime(2025, 2, 1)));

        Assert.AreEqual(201, response.Code);
    }

    [TestMethod]
    public async Task Dado_VendaRetroativaAnteriorACompra_Quando_CreateAsyncChamado_Entao_RetornaCode400()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);
        await handler.CreateAsync(Tx(assetId, EOperationType.Compra, 100m, new DateTime(2025, 3, 1)));

        var response = await handler.CreateAsync(Tx(assetId, EOperationType.Venda, 10m, new DateTime(2025, 1, 1)));

        Assert.AreEqual(400, response.Code);
    }

    [TestMethod]
    public async Task Dado_CompraEVendaNoMesmoDia_Quando_CreateAsyncChamado_Entao_CompraContaPrimeiro()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);
        var day = new DateTime(2025, 5, 5);
        await handler.CreateAsync(Tx(assetId, EOperationType.Compra, 50m, day));

        var response = await handler.CreateAsync(Tx(assetId, EOperationType.Venda, 50m, day));

        Assert.AreEqual(201, response.Code);
    }

    [TestMethod]
    public async Task Dado_PosicaoEmOutroAtivo_Quando_CreateAsyncChamado_Entao_NaoConsideraOutroAtivo()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetA = await SeedAssetAsync(ctx);
        var other = new Asset("VALE3", "Vale", EAssetType.Ações);
        ctx.Assets.Add(other);
        await ctx.SaveChangesAsync();
        var handler = new TransactionHandler(ctx);
        await handler.CreateAsync(Tx(assetA, EOperationType.Compra, 100m, new DateTime(2025, 1, 1)));

        var response = await handler.CreateAsync(Tx(other.Id, EOperationType.Venda, 1m, new DateTime(2025, 2, 1)));

        Assert.AreEqual(400, response.Code);
    }

    [TestMethod]
    public async Task Dado_UpdateQueTornaPosicaoNegativa_Quando_UpdateAsyncChamado_Entao_RetornaCode400()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);
        var buy = await handler.CreateAsync(Tx(assetId, EOperationType.Compra, 100m, new DateTime(2025, 1, 1)));
        await handler.CreateAsync(Tx(assetId, EOperationType.Venda, 80m, new DateTime(2025, 2, 1)));

        var response = await handler.UpdateAsync(new UpdateTransactionRequest
        {
            Id = buy.Data!.Id, Type = EOperationType.Compra, Quantity = 50m, UnitPrice = 10m,
            DateBuySell = new DateTime(2025, 1, 1), Custodian = ECustodian.BTG
        });

        Assert.AreEqual(400, response.Code);
        Assert.AreEqual(100m, ctx.Transactions.Single(t => t.Id == buy.Data.Id).Quantity);
    }

    [TestMethod]
    public async Task Dado_UpdateValido_Quando_UpdateAsyncChamado_Entao_NaoContaATransacaoAntiga()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);
        var buy = await handler.CreateAsync(Tx(assetId, EOperationType.Compra, 100m, new DateTime(2025, 1, 1)));

        var response = await handler.UpdateAsync(new UpdateTransactionRequest
        {
            Id = buy.Data!.Id, Type = EOperationType.Compra, Quantity = 200m, UnitPrice = 10m,
            DateBuySell = new DateTime(2025, 1, 1), Custodian = ECustodian.BTG
        });

        Assert.AreEqual(200, response.Code);
    }

    [TestMethod]
    public async Task Dado_CompraQueSustentaVenda_Quando_DeleteAsyncChamado_Entao_RetornaCode400()
    {
        using var ctx = InvestmentContextFake.Create();
        var assetId = await SeedAssetAsync(ctx);
        var handler = new TransactionHandler(ctx);
        var buy = await handler.CreateAsync(Tx(assetId, EOperationType.Compra, 100m, new DateTime(2025, 1, 1)));
        await handler.CreateAsync(Tx(assetId, EOperationType.Venda, 80m, new DateTime(2025, 2, 1)));

        var response = await handler.DeleteAsync(new DeleteTransactionRequest { Id = buy.Data!.Id });

        Assert.AreEqual(400, response.Code);
        Assert.IsFalse(ctx.Transactions.Single(t => t.Id == buy.Data.Id).IsDeleted);
    }
}
