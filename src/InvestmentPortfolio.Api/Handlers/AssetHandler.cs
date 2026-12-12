using Microsoft.Extensions.Logging.Abstractions;
using System.ComponentModel.DataAnnotations;
using InvestmentPortfolio.Core.Entities;
using InvestmentPortfolio.Core.Enums;
using InvestmentPortfolio.Core.Handlers;
using InvestmentPortfolio.Core.Queries;
using InvestmentPortfolio.Core.Requests.Assets;
using InvestmentPortfolio.Core.Responses;
using InvestmentPortfolio.Core.Responses.Assets;
using InvestmentPortfolio.Core.Responses.Commom;
using InvestmentPortfolio.Core.Services;
using InvestmentPortfolio.Infra.Data;
using Microsoft.EntityFrameworkCore;

namespace InvestmentPortfolio.Api.Handlers;

public class AssetHandler(
    InvestmentContext context,
    IMarketDataService marketDataService,
    IAssetPriceHistoryService priceHistoryService,
    ILogger<AssetHandler>? logger = null) : IAssetHandler
{
    private readonly ILogger _logger = logger ?? NullLogger<AssetHandler>.Instance;

    private const int MaxBulkAssets = 500;
    private const int DefaultDividendMonths = 12;

    public async Task<Response<Asset?>> CreateAsync(CreateAssetRequest request)
    {
        try
        {
            var exists = await context.Assets.AnyAsync(AssetQueries.GetByTicker(request.Ticker.ToUpper()));
            if (exists)
                return new Response<Asset?>(null, 400, "Ticker já cadastrado");

            var needsInfo = string.IsNullOrWhiteSpace(request.Name) || request.Price is null or 0;
            var info = needsInfo ? await marketDataService.GetAssetInfoAsync(request.Ticker) : null;

            var name = !string.IsNullOrWhiteSpace(request.Name) ? request.Name : info?.Name ?? request.Ticker;
            var price = (request.Price is null or 0) ? info?.Price ?? 0 : request.Price.Value;

            var asset = new Asset(request.Ticker, name, request.Type);
            asset.UpdateCurrentPrice(price);
            context.Assets.Add(asset);
            await context.SaveChangesAsync();

            return new Response<Asset?>(asset, 201, "Ativo criado com sucesso");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao criar ativo (Ticker: {Ticker})", request.Ticker);
            return new Response<Asset?>(null, 500, "Erro ao criar ativo");
        }
    }

    public async Task<Response<BulkCreateAssetsResponse?>> BulkCreateAsync(BulkCreateAssetsRequest request)
    {
        if (request.Assets.Count == 0)
            return new Response<BulkCreateAssetsResponse?>(null, 400, "A lista de ativos não pode ser vazia");

        if (request.Assets.Count > MaxBulkAssets)
            return new Response<BulkCreateAssetsResponse?>(null, 400, $"O lote não pode conter mais de {MaxBulkAssets} ativos");

        var result = new BulkCreateAssetsResponse();

        for (var row = 0; row < request.Assets.Count; row++)
        {
            var item = request.Assets[row];

            var validationError = ValidateBulkItem(item);
            if (validationError is not null)
            {
                result.Failed.Add(new BulkCreateAssetError { Row = row, Ticker = item.Ticker, Error = validationError });
                continue;
            }

            var created = await CreateAsync(item);
            if (created.IsSuccess && created.Data is not null)
                result.Created.Add(new BulkCreateAssetResult { Row = row, AssetId = created.Data.Id, Ticker = created.Data.Ticker });
            else
                result.Failed.Add(new BulkCreateAssetError { Row = row, Ticker = item.Ticker, Error = created.Message ?? "Erro ao criar ativo" });
        }

        return new Response<BulkCreateAssetsResponse?>(result, 200, $"{result.Created.Count} criado(s), {result.Failed.Count} falha(s)");
    }

    private static string? ValidateBulkItem(CreateAssetRequest item)
    {
        var validationResults = new List<ValidationResult>();
        if (!Validator.TryValidateObject(item, new ValidationContext(item), validationResults, validateAllProperties: true))
            return string.Join(" ", validationResults.Select(r => r.ErrorMessage));

        if (!Enum.IsDefined(item.Type))
            return "O tipo do ativo é inválido";

        return null;
    }

    public async Task<Response<Asset?>> UpdateAsync(UpdateAssetRequest request)
    {
        try
        {
            var asset = await context.Assets
                .FirstOrDefaultAsync(a => !a.IsDeleted && a.Id == request.Id);

            if (asset is null)
                return new Response<Asset?>(null, 404, "Ativo não encontrado");

            var needsInfo = string.IsNullOrWhiteSpace(request.Name) || request.Price is null or 0;
            var info = needsInfo ? await marketDataService.GetAssetInfoAsync(request.Ticker) : null;

            var name = !string.IsNullOrWhiteSpace(request.Name) ? request.Name : info?.Name ?? asset.Name;
            asset.Update(request.Ticker, name, request.Type);

            var price = request.Price is null or 0 ? info?.Price : request.Price;
            if (price is > 0)
                asset.UpdateCurrentPrice(price.Value);

            await context.SaveChangesAsync();

            return new Response<Asset?>(asset, 200, "Ativo atualizado com sucesso");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao atualizar ativo (AssetId: {AssetId})", request.Id);
            return new Response<Asset?>(null, 500, "Erro ao atualizar ativo");
        }
    }

    public async Task<Response<Asset?>> UpdatePriceAsync(UpdateAssetPriceRequest request)
    {
        try
        {
            var asset = await context.Assets
                .FirstOrDefaultAsync(a => !a.IsDeleted && a.Id == request.Id);

            if (asset is null)
                return new Response<Asset?>(null, 404, "Ativo não encontrado");

            var price = (request.CurrentPrice is null or 0)
                ? await marketDataService.GetCurrentPriceAsync(asset.Ticker)
                : request.CurrentPrice;

            // Sem cotação, mantém o preço anterior em vez de gravar 0.
            if (price is not > 0)
                return new Response<Asset?>(null, 502, "Cotação indisponível. O preço anterior foi mantido.");

            asset.UpdateCurrentPrice(price.Value);
            await context.SaveChangesAsync();

            return new Response<Asset?>(asset, 200, "Preço atualizado com sucesso");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao atualizar preço (AssetId: {AssetId})", request.Id);
            return new Response<Asset?>(null, 500, "Erro ao atualizar preço");
        }
    }

    public async Task<Response<Asset?>> DeleteAsync(DeleteAssetRequest request)
    {
        try
        {
            var asset = await context.Assets
                .FirstOrDefaultAsync(a => !a.IsDeleted && a.Id == request.Id);

            if (asset is null)
                return new Response<Asset?>(null, 404, "Ativo não encontrado");

            asset.Delete();
            await context.SaveChangesAsync();

            return new Response<Asset?>(asset, 200, "Ativo removido com sucesso");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao remover ativo (AssetId: {AssetId})", request.Id);
            return new Response<Asset?>(null, 500, "Erro ao remover ativo");
        }
    }

    public async Task<Response<Asset?>> GetByIdAsync(GetAssetByIdRequest request)
    {
        try
        {
            var asset = await context.Assets
                .FirstOrDefaultAsync(a => !a.IsDeleted && a.Id == request.Id);

            if (asset is null)
                return new Response<Asset?>(null, 404, "Ativo não encontrado");

            return new Response<Asset?>(asset, 200);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao buscar ativo (AssetId: {AssetId})", request.Id);
            return new Response<Asset?>(null, 500, "Erro ao buscar ativo");
        }
    }

    public async Task<AssetPagedResponse> GetAllAsync(GetAllAssetsRequest request)
    {
        try
        {
            var query = context.Assets.Where(AssetQueries.GetActive());

            if (request.Type.HasValue)
                query = query.Where(a => a.Type == request.Type.Value);

            var assets = await query.OrderBy(a => a.Ticker).ToListAsync();

            var assetIds = assets.Select(a => a.Id).ToList();

            var aggregations = await context.Transactions
                .Where(t => !t.IsDeleted && assetIds.Contains(t.AssetId))
                .GroupBy(t => t.AssetId)
                .Select(g => new
                {
                    AssetId       = g.Key,
                    QtyCompra     = g.Where(t => t.Side == EOperationType.Compra).Sum(t => (decimal?)t.Quantity) ?? 0,
                    QtyVenda      = g.Where(t => t.Side == EOperationType.Venda).Sum(t => (decimal?)t.Quantity) ?? 0,
                    TotalInvested = g.Where(t => t.Side == EOperationType.Compra).Sum(t => (decimal?)t.TotalValue) ?? 0,
                })
                .ToDictionaryAsync(x => x.AssetId);

            var positions = assets
                .Select(a =>
                {
                    aggregations.TryGetValue(a.Id, out var agg);
                    var positionQty   = agg != null ? agg.QtyCompra - agg.QtyVenda : 0m;
                    var totalInvested = agg?.TotalInvested ?? 0m;
                    var averagePrice  = agg?.QtyCompra > 0 ? totalInvested / agg!.QtyCompra : 0m;

                    return new AssetPositionResponse
                    {
                        AssetId           = a.Id,
                        Ticker            = a.Ticker,
                        Name              = a.Name,
                        Type              = a.Type,
                        CurrentPrice      = a.CurrentPrice,
                        PositionQuantity  = positionQty,
                        AveragePrice      = averagePrice,
                        TotalInvested     = totalInvested,
                        CurrentTotalValue = positionQty * a.CurrentPrice,
                    };
                })
                .Where(p => p.PositionQuantity >= 0)
                .ToList();

            var total = positions.Count;
            var paged = positions
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToList();

            return new AssetPagedResponse(paged, total, request.PageNumber, request.PageSize);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao buscar ativos");
            return new AssetPagedResponse { Code = 500, Message = "Erro ao buscar ativos" };
        }
    }

    public async Task<Response<int>> SyncPricesAsync(CancellationToken ct = default)
    {
        try
        {
            var assets = await context.Assets
                .Where(AssetQueries.GetActive())
                .ToListAsync(ct);

            if (assets.Count == 0)
            {
                await RecordExecutionAsync(EJobType.SyncPrices, true, "Nenhum ativo cadastrado", ct);
                return new Response<int>(0, 200, "Nenhum ativo cadastrado");
            }

            var tickers = assets.Select(a => a.Ticker);
            var prices = await marketDataService.GetCurrentPricesAsync(tickers, ct);

            var updated = 0;
            foreach (var asset in assets)
            {
                if (prices.TryGetValue(asset.Ticker.ToUpper(), out var price) && price is > 0)
                {
                    asset.UpdateCurrentPrice(price.Value);
                    updated++;
                }
            }

            if (updated > 0)
                await context.SaveChangesAsync(ct);

            var message = $"{updated} preço(s) atualizado(s)";
            await RecordExecutionAsync(EJobType.SyncPrices, true, message, ct);
            return new Response<int>(updated, 200, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao sincronizar preços");
            await RecordExecutionAsync(EJobType.SyncPrices, false, "Erro ao sincronizar preços", ct);
            return new Response<int>(0, 500, "Erro ao sincronizar preços");
        }
    }

    public async Task<Response<SyncStatusResponse?>> GetSyncStatusAsync(CancellationToken ct = default)
    {
        try
        {
            var executions = await context.JobExecutions.AsNoTracking().ToListAsync(ct);

            JobExecutionStatusResponse? Map(EJobType type) =>
                executions.FirstOrDefault(j => j.JobType == type) is { } j
                    ? new JobExecutionStatusResponse { ExecutedAt = j.ExecutedAt, Success = j.Success, Message = j.Message }
                    : null;

            var status = new SyncStatusResponse
            {
                SyncPrices = Map(EJobType.SyncPrices),
                BackfillPrices = Map(EJobType.BackfillPrices),
            };

            return new Response<SyncStatusResponse?>(status, 200);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao buscar status das sincronizações");
            return new Response<SyncStatusResponse?>(null, 500, "Erro ao buscar status das sincronizações");
        }
    }

    // Best effort: falha ao registrar a execução nunca deve quebrar a rotina em si.
    private async Task RecordExecutionAsync(EJobType jobType, bool success, string message, CancellationToken ct)
    {
        try
        {
            var execution = await context.JobExecutions.FirstOrDefaultAsync(j => j.JobType == jobType, ct);
            if (execution is null)
                context.JobExecutions.Add(new JobExecution(jobType, success, message));
            else
                execution.Register(success, message);

            await context.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao registrar a execução da rotina {JobType}", jobType);
        }
    }

    public async Task<Response<BackfillPricesResponse?>> BackfillPricesAsync(BackfillPricesRequest request, CancellationToken ct = default)
    {
        try
        {
            var result = await priceHistoryService.BackfillAsync(request.Months, ct);
            var message = $"{result.Processed.Count} ativo(s) processado(s), {result.Failed.Count} falha(s)";
            await RecordExecutionAsync(EJobType.BackfillPrices, true, message, ct);
            return new Response<BackfillPricesResponse?>(result, 200, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no backfill de histórico de preços");
            await RecordExecutionAsync(EJobType.BackfillPrices, false, "Erro no backfill de histórico de preços", ct);
            return new Response<BackfillPricesResponse?>(null, 500, "Erro no backfill de histórico de preços");
        }
    }

    public Task<Response<List<DividendEvent>?>> GetDividendEventsAsync(GetAssetDividendEventsRequest request, CancellationToken ct = default)
        => FetchDividendEventsAsync(request, persist: false, ct);

    public Task<Response<List<DividendEvent>?>> SyncDividendEventsAsync(GetAssetDividendEventsRequest request, CancellationToken ct = default)
        => FetchDividendEventsAsync(request, persist: true, ct);

    private async Task<Response<List<DividendEvent>?>> FetchDividendEventsAsync(GetAssetDividendEventsRequest request, bool persist, CancellationToken ct)
    {
        try
        {
            var asset = await context.Assets
                .FirstOrDefaultAsync(a => !a.IsDeleted && a.Ticker == request.Ticker.ToUpper(), ct);

            if (asset is null)
                return new Response<List<DividendEvent>?>(null, 404, "Ativo não encontrado");

            if (request.From.HasValue && request.To.HasValue && request.From.Value.Date > request.To.Value.Date)
                return new Response<List<DividendEvent>?>(null, 400, "A data inicial não pode ser posterior à data final");

            if (request.Months > Core.Configuration.MaxPeriodMonths
                || (request.From.HasValue && request.To.HasValue
                    && request.From.Value.Date < request.To.Value.Date.AddMonths(-Core.Configuration.MaxPeriodMonths)))
                return new Response<List<DividendEvent>?>(null, 400,
                    $"O período não pode passar de {Core.Configuration.MaxPeriodMonths} meses");

            DateTime periodFrom, periodTo;
            if (request.From.HasValue && request.To.HasValue)
            {
                periodFrom = request.From.Value.Date;
                periodTo = request.To.Value.Date;
            }
            else
            {
                var months = request.Months is > 0 ? request.Months.Value : DefaultDividendMonths;
                periodTo = DateTime.Now.Date;
                periodFrom = periodTo.AddMonths(-months);
            }

            var events = await marketDataService.GetDividendEventsAsync(asset.Ticker, periodFrom, periodTo, ct);

            if (persist && events.Count > 0)
                await PersistDividendEventsAsync(asset.Id, events, ct);

            return new Response<List<DividendEvent>?>(events, 200);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao buscar eventos de dividendos (Ticker: {Ticker})", request.Ticker);
            return new Response<List<DividendEvent>?>(null, 500, "Erro ao buscar eventos de dividendos");
        }
    }

    private async Task PersistDividendEventsAsync(Guid assetId, List<DividendEvent> events, CancellationToken ct)
    {
        var transactions = await context.Transactions
            .Where(t => !t.IsDeleted && t.AssetId == assetId)
            .Select(t => new { t.Side, t.Quantity, t.DateBuySell })
            .ToListAsync(ct);

        if (transactions.Count == 0)
            return;

        var earliestDate = events.Min(e => e.Date);
        var latestDate = events.Max(e => e.Date);

        var existingDates = await context.Dividends
            .Where(d => !d.IsDeleted && d.AssetId == assetId && d.Custodian == ECustodian.Itau
                        && d.ReceiptDate >= earliestDate && d.ReceiptDate <= latestDate)
            .Select(d => d.ReceiptDate.Date)
            .ToListAsync(ct);
        var existingKeys = existingDates.ToHashSet();

        var newDividends = new List<Dividend>();

        foreach (var evt in events)
        {
            if (evt.Amount <= 0 || !existingKeys.Add(evt.Date))
                continue;

            var quantity = transactions
                .Where(t => t.DateBuySell.Date <= evt.Date)
                .Sum(t => t.Side == EOperationType.Compra ? t.Quantity : -t.Quantity);

            if (quantity <= 0)
                continue;

            newDividends.Add(new Dividend(assetId, evt.Date, evt.Amount * quantity, ECustodian.Itau));
        }

        if (newDividends.Count == 0)
            return;

        context.Dividends.AddRange(newDividends);
        await context.SaveChangesAsync(ct);
    }
}
