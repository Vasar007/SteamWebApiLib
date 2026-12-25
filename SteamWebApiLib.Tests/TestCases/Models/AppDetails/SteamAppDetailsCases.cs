using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases.Models.AppDetails;

internal sealed class SteamAppDetailsCases : TestCaseSource<LocalizedRequest>
{
    public SteamAppDetailsCases()
    {
    }

    public override IEnumerable<LocalizedRequest> GetCases()
    {
        var locales = new StoreLocaleCases();
        foreach (var appId in new SteamAppIdCases().GetCases())
        {
            foreach (var locale in locales.GetCases())
            {
                yield return new LocalizedRequest(appId, locale);
            }
        }
    }
}
