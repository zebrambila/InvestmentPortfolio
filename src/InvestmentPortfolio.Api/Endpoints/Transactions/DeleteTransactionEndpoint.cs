using InvestmentPortfolio.Core.Entities;
using InvestmentPortfolio.Core.Handlers;
using InvestmentPortfolio.Core.Requests.Transactions;
using InvestmentPortfolio.Core.Responses;
using InvestmentPortfolio.Core.Responses.Commom;

namespace InvestmentPortfolio.Api.Endpoints.Transactions;

public static class DeleteTransactionEndpoint
{
    public static void Map(WebApplication app)
    {
        app.MapDelete("v1/transactions/DeleteTransaction/{id:guid}", async (Guid id, ITransactionHandler handler) =>
        {
            var result = await handler.DeleteAsync(new DeleteTransactionRequest { Id = id });
            return result.IsSuccess ? Results.Ok(result) : Results.Json(result, statusCode: result.Code);
        })
        .WithName("DeleteTransaction")
        .WithTags("Transactions")
        .WithSummary("Remover operação (soft delete)")
        .WithDescription("Marca a operação como excluída. O registro permanece no banco com IsDeleted = true.")
        .Produces<Response<Transaction>>(StatusCodes.Status200OK)
        .Produces<Response<Transaction>>(StatusCodes.Status400BadRequest)
        .Produces<Response<Transaction>>(StatusCodes.Status404NotFound);
    }
}
