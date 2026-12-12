namespace InvestmentPortfolio.Core;

public static class Configuration
{
    public const int DefaultPageNumber = 1;
    public const int DefaultPageSize = 25;

    // O frontend pede até 1000 itens por página.
    public const int MaxPageSize = 1000;
    public const int MaxPageNumber = 1_000_000;

    /// <summary>Maior período, em meses, aceito em consultas e cargas de histórico.</summary>
    public const int MaxPeriodMonths = 120;

    public const int MaxTickerLength = 10;
    public const string TickerPattern = "^[A-Za-z0-9]+$";
    public const int MaxNameLength = 200;

    /// <summary>Chamadas por minuto, por IP, aos endpoints que consultam a API externa em volume.</summary>
    public const int ExternalRequestsPerMinute = 20;
}