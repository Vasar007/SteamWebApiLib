using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    public sealed record RequiredAge(String Json, Int32 Expected);

    internal sealed class RequiredAgeCases : TestCaseSource<RequiredAge>
    {
        public RequiredAgeCases()
        {
        }

        public override IEnumerable<RequiredAge> GetCases()
        {
            yield return new RequiredAge("18", 18);
            yield return new RequiredAge(@"""18""", 18);
            yield return new RequiredAge(@""" 18 """, 18);
            yield return new RequiredAge(@"""17+""", 17);
            yield return new RequiredAge(@""" 17+ """, 17);
            yield return new RequiredAge(@"""""", 0);
            yield return new RequiredAge("null", 0);
        }
    }
}
