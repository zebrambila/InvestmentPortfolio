using System.ComponentModel.DataAnnotations;
using InvestmentPortfolio.Core.Enums;
using InvestmentPortfolio.Core.Validation;

namespace InvestmentPortfolio.Core.Requests.Dividends;

public class UpdateDividendRequest
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "A data de recebimento é obrigatória")]
    [NotDefault(ErrorMessage = "A data de recebimento é obrigatória")]
    public DateTime ReceiptDate { get; set; }

    [Range(0.0001, double.MaxValue, ErrorMessage = "O valor total deve ser maior que zero")]
    public decimal TotalFinancial { get; set; }

    [Required(ErrorMessage = "A custodiante é obrigatória (BTG/Itau)")]
    [EnumDataType(typeof(ECustodian), ErrorMessage = "A custodiante é inválida (BTG/Itau)")]
    public ECustodian Custodian { get; set; }
}