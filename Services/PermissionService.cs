using System.Data;
using Dapper;
using MarkssRetailSuite.Api.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;

namespace MarkssRetailSuite.Api.Services;

public interface IPermissionService
{
    Task<UserPermissions> GetUserPermissionsAsync(string userId, bool forceRefresh = false);
    void InvalidateUserPermissions(string userId);
}

public sealed class PermissionService(
    IConfiguration configuration,
    IMemoryCache cache) : IPermissionService
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection is not configured.");

    private static string CacheKey(string userId) => $"user_perms_{userId}";

    public async Task<UserPermissions> GetUserPermissionsAsync(string userId, bool forceRefresh = false)
    {
        if (!forceRefresh && cache.TryGetValue(CacheKey(userId), out UserPermissions? cached) && cached is not null)
        {
            return cached;
        }

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();

        const string sql = @"
            SELECT MODULE_ID, MENU_ID, SUB_MENU_ID
            FROM dbo.TBL_USER_MASTER
            WHERE USER_ID = @UserId;

            SELECT MOD_ID AS ModuleId, MODULE_NAME AS ModuleName
            FROM dbo.TBL_MODULE_MASTER
            ORDER BY MOD_ID;";

        using var multi = await conn.QueryMultipleAsync(sql, new { UserId = userId });
        var userRow = await multi.ReadFirstOrDefaultAsync<(string? MODULE_ID, string? MENU_ID, string? SUB_MENU_ID)>();
        var allModules = (await multi.ReadAsync<ModuleAccessDto>()).ToList();

        var moduleIds = ParseIds(userRow.MODULE_ID);
        var menuIds = ParseIds(userRow.MENU_ID);
        var subMenuIds = ParseIds(userRow.SUB_MENU_ID);

        var perms = new UserPermissions
        {
            ModuleIds = moduleIds,
            MenuIds = menuIds,
            SubMenuIds = subMenuIds,
            Modules = allModules.Where(m => moduleIds.Contains(m.ModuleId)).ToList()
        };

        cache.Set(CacheKey(userId), perms, TimeSpan.FromMinutes(30));
        return perms;
    }

    public void InvalidateUserPermissions(string userId) => cache.Remove(CacheKey(userId));

    private static List<int> ParseIds(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv)) return [];
        return csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                  .Select(s => int.TryParse(s, out var id) ? id : (int?)null)
                  .Where(id => id.HasValue)
                  .Select(id => id!.Value)
                  .Distinct()
                  .ToList();
    }
}
