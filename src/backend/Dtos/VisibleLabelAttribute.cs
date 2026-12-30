using System.ComponentModel.DataAnnotations;
using Mms.Api.Domain;

namespace Mms.Api.Dtos;

public sealed class VisibleLabelAttribute(int limit) : ValidationAttribute
{
    public override bool IsValid(object? value) => VisibleText.IsValid(value as string, limit);
}

public sealed class OptionalLabelAttribute(int limit, bool multiline = false) : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is null || value is string text && (string.IsNullOrWhiteSpace(text) || VisibleText.IsValid(text, limit, multiline));
}
