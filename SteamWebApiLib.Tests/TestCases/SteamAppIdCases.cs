using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class SteamAppIdCases : TestCaseSource<Int32>
    {
        public SteamAppIdCases()
        {
        }

        public override IEnumerable<Int32> GetCases()
        {
            const Int32 teamFortress = 440;
            const Int32 witcher = 292030;
            const Int32 mortalKombat = 976310;

            yield return teamFortress;
            yield return witcher;
            yield return mortalKombat;
        }
    }
}
