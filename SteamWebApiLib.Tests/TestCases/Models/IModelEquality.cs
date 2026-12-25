using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases.Models;

/// <summary>
/// The common view of <see cref="ModelEquality{TModel}"/>, so that one theory covers all models.
/// </summary>
public interface IModelEquality
{
    String Name { get; }

    Object Model { get; }

    Object Same { get; }

    IReadOnlyList<Object> Different { get; }
}
