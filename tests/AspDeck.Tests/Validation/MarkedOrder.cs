using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Validation;

namespace AspDeck.Tests.Validation;

/// <summary>
/// Order that AddValidation of ASP.NET knows by its mark.
/// </summary>
[ValidatableType]
public sealed record MarkedOrder([Range(1, 99)] int Count, OrderedTea Tea);
