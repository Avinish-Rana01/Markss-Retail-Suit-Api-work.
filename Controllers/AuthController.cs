using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Dapper;
using MarkssRetailSuite.Api.Models;
using MarkssRetailSuite.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;

namespace MarkssRetailSuite.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(
    IConfiguration configuration,
    IPermissionService permissionService) : ControllerBase
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection is not configured.");

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Username and password are required." });
        }

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();

        var moduleName = request.ModuleName?.Trim();
        if (string.IsNullOrEmpty(moduleName))
        {
            const string firstModSql = @"
                SELECT TOP 1 MM.MODULE_NAME
                FROM dbo.TBL_USER_MASTER U
                CROSS APPLY STRING_SPLIT(U.MODULE_ID, ',') S
                INNER JOIN dbo.TBL_MODULE_MASTER MM ON MM.MOD_ID = TRY_CAST(S.value AS INT)
                WHERE U.USER_NAME = @UserName";

            moduleName = await conn.QueryFirstOrDefaultAsync<string>(firstModSql, new { UserName = request.Username.Trim() }) ?? string.Empty;
        }

        var parameters = new DynamicParameters();
        parameters.Add("@Action", "LOGIN_CHECK");
        parameters.Add("@USER_NAME", request.Username.Trim());
        parameters.Add("@PASSWORD", request.Password.Trim());
        parameters.Add("@USER_MODULE_NAME", moduleName);

        var row = await conn.QueryFirstOrDefaultAsync<dynamic>(
            "SP_MASTER1",
            parameters,
            commandType: CommandType.StoredProcedure);

        if (row is null)
        {
            return Unauthorized(new { message = "Invalid Username or Password." });
        }

        var dict = (IDictionary<string, object>)row;
        string GetVal(string key) => dict.TryGetValue(key, out var val) && val is not null ? val.ToString() ?? string.Empty : string.Empty;

        var code = GetVal("CODE");
        var msg = GetVal("MSG");

        if (code != "1")
        {
            return Unauthorized(new { message = string.IsNullOrWhiteSpace(msg) ? "Invalid credentials or no module access." : msg });
        }

        var user = new UserInfo
        {
            UserId = GetVal("USER_ID"),
            UserName = GetVal("USER_NAME"),
            UserConfigType = GetVal("USER_CONFIG_TYPE"),
            EmailId = GetVal("EMAIL_ID"),
            DeptName = GetVal("DEPT_NAME"),
            UserType = GetVal("USER_TYPE"),
            Designation = GetVal("DESIGNATION"),
            VendorName = GetVal("VENDOR_NAME"),
            RoleName = GetVal("ROLE_NAME"),
            StoreName = GetVal("STORE_NAME"),
            RoleId = GetVal("ROLE_ID"),
            StoreId = GetVal("STORE_ID"),
            WarehouseId = GetVal("WAREHOUSE_ID")
        };

        var permissions = await permissionService.GetUserPermissionsAsync(user.UserId, forceRefresh: true);
        var token = GenerateJwtToken(user);

        return Ok(new LoginResponse
        {
            Token = token,
            User = user,
            Permissions = permissions
        });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var permissions = await permissionService.GetUserPermissionsAsync(userId);
        return Ok(new
        {
            userId,
            userName = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            userType = User.FindFirstValue("userType") ?? string.Empty,
            roleId = User.FindFirstValue("roleId") ?? string.Empty,
            roleName = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
            storeId = User.FindFirstValue("storeId") ?? string.Empty,
            warehouseId = User.FindFirstValue("warehouseId") ?? string.Empty,
            vendorName = User.FindFirstValue("vendorName") ?? string.Empty,
            permissions
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public IActionResult Logout()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
        {
            permissionService.InvalidateUserPermissions(userId);
        }
        return Ok(new { message = "Logged out." });
    }

    private string GenerateJwtToken(UserInfo user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key missing.")));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.Role, user.RoleName),
            new("userType", user.UserType),
            new("roleId", user.RoleId),
            new("storeId", user.StoreId),
            new("warehouseId", user.WarehouseId),
            new("vendorName", user.VendorName)
        };

        var expiryMinutes = int.TryParse(configuration["Jwt:ExpiryMinutes"], out var mins) ? mins : 480;

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
