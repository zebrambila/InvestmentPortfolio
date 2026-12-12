using InvestmentPortfolio.Api.Extensions;

namespace InvestmentPortfolio.Tests.Extensions;

[TestClass]
public class OriginCheckTests
{
    private static readonly string[] Permitidas = ["http://localhost:5173"];

    [TestMethod]
    [DataRow("POST", "http://site-malicioso.example", false)]
    [DataRow("DELETE", "null", false)]
    [DataRow("POST", "http://localhost:5173", true)]
    [DataRow("POST", "http://localhost:5099", true)]
    [DataRow("POST", null, true)]
    [DataRow("GET", "http://site-malicioso.example", true)]
    public void Dado_Origem_Quando_Verificada_Entao_PermiteOuRecusa(string metodo, string? origem, bool esperado)
    {
        var permitido = OriginCheckExtension.IsAllowed(metodo, origem, "http://localhost:5099", Permitidas);

        Assert.AreEqual(esperado, permitido);
    }
}
