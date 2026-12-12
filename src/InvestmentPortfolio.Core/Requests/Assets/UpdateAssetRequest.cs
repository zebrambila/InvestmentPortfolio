using System.ComponentModel.DataAnnotations;
using InvestmentPortfolio.Core.Enums;

namespace InvestmentPortfolio.Core.Requests.Assets;

public class UpdateAssetRequest
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "O ticker é obrigatório")]
    [MaxLength(Core.Configuration.MaxTickerLength, ErrorMessage = "O ticker deve ter no máximo {1} caracteres")]
    [RegularExpression(Core.Configuration.TickerPattern, ErrorMessage = "O ticker deve conter apenas letras e números")]
    public string Ticker { get; set; } = string.Empty;

    [MaxLength(Core.Configuration.MaxNameLength, ErrorMessage = "O nome deve ter no máximo {1} caracteres")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "O tipo é obrigatório")]
    [EnumDataType(typeof(EAssetType), ErrorMessage = "O tipo do ativo é inválido")]
    public EAssetType Type { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "O preço deve ser maior que zero")]
    public decimal? Price { get; set; }
}