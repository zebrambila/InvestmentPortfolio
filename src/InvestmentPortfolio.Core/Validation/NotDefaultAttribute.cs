using System.ComponentModel.DataAnnotations;

namespace InvestmentPortfolio.Core.Validation;

/// <summary>
/// Rejeita o valor padrão de tipos por valor (ex.: <see cref="Guid.Empty"/>, 01/01/0001),
/// que <see cref="RequiredAttribute"/> aceita.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NotDefaultAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
        => value is not null && !value.Equals(Activator.CreateInstance(value.GetType()));
}
