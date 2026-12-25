using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases.Models;

/// <summary>
/// A model, a copy that must be equal although other fields differ, and models with another key.
/// </summary>
public sealed record ModelEquality<TModel>(
    String Name,
    TModel Model,
    TModel Same,
    IReadOnlyList<TModel> Different
) : NamedCase(Name), IModelEquality
    where TModel : class
{
    Object IModelEquality.Model => Model;

    Object IModelEquality.Same => Same;

    IReadOnlyList<Object> IModelEquality.Different => Different;
}
