using System.Data;
using System.Reflection;
using Dapper;

namespace DataAccess.Core.Configuration;

public static class DapperConfiguration
{
    private static bool _initialized = false;

    public static void Initialize()
    {
        if (_initialized) return;

        // Set Dapper to match columns with underscores to properties
        DefaultTypeMap.MatchNamesWithUnderscores = true;

        _initialized = true;
    }
}
