using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace SteamWebApiLib.Tests.TestCases;

/// <summary>
/// A table of typed rows for a theory. The array that xUnit needs stays in this class.
/// </summary>
internal abstract class TestCaseSource<TCase> : IEnumerable<Object[]>
    where TCase : notnull
{
    protected TestCaseSource()
    {
    }

    public abstract IEnumerable<TCase> GetCases();

    public IEnumerator<Object[]> GetEnumerator()
    {
        return GetCases()
            .Select((value, index) => new Object[] { new TestCase<TCase>(value, GetType(), index) })
            .GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
