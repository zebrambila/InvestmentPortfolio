using System.ComponentModel.DataAnnotations;
using InvestmentPortfolio.Core.Enums;

namespace InvestmentPortfolio.Core.Requests.Transactions;

public class GetAllTransactionsRequest
{
    [Range(1, Core.Configuration.MaxPageNumber, ErrorMessage = "A página deve estar entre {1} e {2}")]
    public int PageNumber { get; set; } = Core.Configuration.DefaultPageNumber;
    [Range(1, Core.Configuration.MaxPageSize, ErrorMessage = "O tamanho da página deve estar entre {1} e {2}")]
    public int PageSize { get; set; } = Core.Configuration.DefaultPageSize;
    public Guid? AssetId { get; set; }
    public ECustodian? Custodian { get; set; }
    public EOperationType? Type { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
}
