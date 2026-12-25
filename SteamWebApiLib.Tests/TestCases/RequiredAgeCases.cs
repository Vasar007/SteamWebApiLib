using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class RequiredAgeCases : List<Object[]>
    {
        public RequiredAgeCases()
        {
            Add(new Object[] { "18", 18 });
            Add(new Object[] { @"""18""", 18 });
            Add(new Object[] { @""" 18 """, 18 });
            Add(new Object[] { @"""17+""", 17 });
            Add(new Object[] { @""" 17+ """, 17 });
            Add(new Object[] { @"""""", 0 });
            Add(new Object[] { "null", 0 });
        }
    }
}
