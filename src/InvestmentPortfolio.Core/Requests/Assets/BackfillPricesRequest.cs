using System.ComponentModel.DataAnnotations;
namespace InvestmentPortfolio.Core.Requests.Assets;

public class BackfillPricesRequest
{
    [Range(1, Core.Configuration.MaxPeriodMonths, ErrorMessage = "A quantidade de meses deve estar entre {1} e {2}")]
    public int? Months { get; set; }
}
