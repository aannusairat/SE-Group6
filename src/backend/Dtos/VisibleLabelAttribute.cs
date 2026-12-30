using System.ComponentModel.DataAnnotations;
using Mms.Api.Domain;

namespace Mms.Api.Dtos;

public sealed class VisibleLabelAttribute(int limit) : ValidationAttribute
{
    public override bool IsValid(object? value) => VisibleText.IsValid(value as string, limit);
}

public sealed class TrimmedLengthAttribute(int limit) : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is null || value is string text && text.Trim().Length <= limit;
}
