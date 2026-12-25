using System;
using System.Collections.Generic;

namespace SteamWebApiLib.Tests.TestCases
{
    internal sealed class InvalidDetailsCases : List<Object[]>
    {
        private static readonly Dictionary<String, String> Responses = new Dictionary<String, String>
        {
            { "Wrong response ID", @"{""7"":{""success"":true,""data"":{""steam_appid"":$id,""name"":""Other""}}}" },
            { "Missing success flag", @"{""$id"":{""data"":{""steam_appid"":$id,""name"":""Requested""}}}" },
            { "Missing data", @"{""$id"":{""success"":true}}" },
            { "Null data", @"{""$id"":{""success"":true,""data"":null}}" },
            // Without a type check the reader would take the outer fields for the fields of the entry.
            { "Number instead of the entry", @"{""$id"":5,""success"":true,""data"":{""steam_appid"":$id}}" },
            { "Failure with unreadable data", @"{""$id"":{""success"":false,""data"":{""steam_appid"":[]}}}" },
            { "Failure with array data", @"{""$id"":{""success"":false,""data"":[]}}" },
            { "Numeric success flag", @"{""$id"":{""success"":2,""data"":{""steam_appid"":$id}}}" },
        };

        public InvalidDetailsCases()
        {
            foreach (var problem in Responses.Keys)
            {
                Add(new Object[] { problem });
            }
        }

        public static String GetBody(String problem)
        {
            return Responses[problem];
        }
    }
}
