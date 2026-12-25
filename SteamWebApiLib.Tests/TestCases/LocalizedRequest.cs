using System;

namespace SteamWebApiLib.Tests.TestCases;

public sealed record LocalizedRequest(Int32 Id, StoreLocale Locale);
