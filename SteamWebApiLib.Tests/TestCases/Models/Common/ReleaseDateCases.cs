using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases.Models.Common;

public sealed record ReleaseDateText(String Name, String? Date, Boolean ComingSoon, String Expected) : NamedCase(Name);

internal sealed class ReleaseDateCases : TestCaseSource<ReleaseDateText>
{
    public ReleaseDateCases()
    {
    }

    public override IEnumerable<ReleaseDateText> GetCases()
    {
        yield return new ReleaseDateText("No date", Date: null, ComingSoon: false, Expected: "");
        yield return new ReleaseDateText("Blank date", Date: " ", ComingSoon: false, Expected: "");
        yield return new ReleaseDateText("Coming soon without a date", Date: "", ComingSoon: true, Expected: "Coming Soon");
        yield return new ReleaseDateText("Coming soon with a quarter", Date: "Q3 2027", ComingSoon: true, Expected: "Q3 2027");
        yield return new ReleaseDateText("Released on a known day", Date: "18 May, 2015", ComingSoon: false, Expected: "18 May, 2015");
    }
}
