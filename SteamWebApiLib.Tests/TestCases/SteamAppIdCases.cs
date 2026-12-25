using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class SteamAppIdCases : List<Object[]>
    {
        public SteamAppIdCases()
        {
            const Int32 teamFortress = 440;
            const Int32 witcher = 292030;
            const Int32 mortalKombat = 976310;

            Add(new Object[] { teamFortress });
            Add(new Object[] { witcher });
            Add(new Object[] { mortalKombat });
        }
    }
}
