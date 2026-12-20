using System.ComponentModel.DataAnnotations;

namespace DemoApi.Controllers;

/// <summary>Дата не раньше сегодняшней (UTC). Пустое значение разрешено: срок у задачи необязателен.</summary>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
public sealed class NotInPastAttribute() : ValidationAttribute("Срок не может быть в прошлом")
{
    public override bool IsValid(object? value) =>
        value is not DateOnly date || date >= DateOnly.FromDateTime(DateTime.UtcNow);
}
