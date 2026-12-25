using System;

namespace SteamWebApiLib.Tests.TestCases;

/// <summary>
/// A row that the test list shows by its name instead of all its values.
/// </summary>
public abstract record NamedCase(String Name)
{
    public sealed override String ToString()
    {
        return Name;
    }
}
