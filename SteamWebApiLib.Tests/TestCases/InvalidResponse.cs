using System;

namespace SteamWebApiLib.Tests.TestCases;

public sealed record InvalidResponse(String Name, String Body) : NamedCase(Name);
