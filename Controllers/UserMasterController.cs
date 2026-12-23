using System.Data;
using System.Security.Claims;
using Dapper;
using MarkssRetailSuite.Api.Attributes;
using MarkssRetailSuite.Api.Models;
using MarkssRetailSuite.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace MarkssRetailSuite.Api.Controllers;

[ApiController]
[Route("api/config/users")]
[Authorize]
[RequirePermission(moduleId: 1)]
public sealed class UserMasterController(
    IConfiguration configuration,
    IPermissionService permissionService) : ControllerBase
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection is not configured.");

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        await using var conn = new SqlConnection(_connectionString);
        var rows = await conn.QueryAsync(
            "SP_MASTER1",
            new { ACTION = "SHOW_USER_MASTER" },
            commandType: CommandType.StoredProcedure);
        return Ok(rows);
    }

    [HttpGet("{userId:int}")]
    public async Task<IActionResult> GetById(int userId)
    {
        await using var conn = new SqlConnection(_connectionString);
        var rows = await conn.QueryAsync(
            "SP_MASTER1",
            new { ACTION = "GET_USER_CONFIG_DETAILS", USER_ID = userId },
            commandType: CommandType.StoredProcedure);
        return Ok(rows);
    }

    [HttpGet("{userId:int}/permissions-view")]
    public async Task<IActionResult> GetPermissionsView(int userId)
    {
        await using var conn = new SqlConnection(_connectionString);
        var rows = await conn.QueryAsync(
            "SP_MASTER1",
            new { ACTION = "VIEW_USER_CONFIG_DETAILS", USER_ID = userId },
            commandType: CommandType.StoredProcedure);
        return Ok(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId))
            return Unauthorized();

        await using var conn = new SqlConnection(_connectionString);
        var parameters = new DynamicParameters();
        parameters.Add("@ACTION", "INSERT_USER_MASTER");
        parameters.Add("@EMPLOYEE_ID", request.EmployeeId);
        parameters.Add("@USER_NAME", request.UserName.Trim());
        parameters.Add("@PASSWORD", request.Password.Trim());
        parameters.Add("@USER_MODULE_NAME", request.UserModuleName.Trim().TrimEnd(','));
        parameters.Add("@USER_MENU_NAME", request.UserMenuName.Trim().TrimEnd(','));
        parameters.Add("@USER_SUB_MENU_NAME", request.UserSubMenuName.Trim().TrimEnd(','));
        parameters.Add("@USER_ID", currentUserId);
        parameters.Add("@USER_CONFIG_TYPE", request.UserConfigType.Trim());
        parameters.Add("@STORE_ID", request.StoreId);
        parameters.Add("@WAREHOUSE_ID", request.WarehouseId);
        parameters.Add("@MESSAGE", dbType: DbType.String, size: 500, direction: ParameterDirection.Output);

        await conn.ExecuteAsync("SP_MASTER1", parameters, commandType: CommandType.StoredProcedure);
        var message = parameters.Get<string>("@MESSAGE");

        return Ok(new { message });
    }

    [HttpPut("{userRegId:int}")]
    public async Task<IActionResult> Update(int userRegId, [FromBody] UpdateUserRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId))
            return Unauthorized();

        await using var conn = new SqlConnection(_connectionString);
        var parameters = new DynamicParameters();
        parameters.Add("@ACTION", "UPDATE_USER_MASTER");
        parameters.Add("@EMPLOYEE_ID", request.EmployeeId);
        parameters.Add("@ROLE_ID", request.RoleId);
        parameters.Add("@DEPT_ID", request.DeptId);
        parameters.Add("@DESIGNATION_ID", request.DesignationId);
        parameters.Add("@DESIGNATION", request.Designation?.Trim() ?? string.Empty);
        parameters.Add("@USER_NAME", request.UserName.Trim());
        parameters.Add("@PASSWORD", request.Password.Trim());
        parameters.Add("@STATUS", request.Status.Trim());
        parameters.Add("@USER_MODULE_NAME", request.UserModuleName.Trim().TrimEnd(','));
        parameters.Add("@USER_MENU_NAME", request.UserMenuName.Trim().TrimEnd(','));
        parameters.Add("@USER_SUB_MENU_NAME", request.UserSubMenuName.Trim().TrimEnd(','));
        parameters.Add("@USER_CONFIG_TYPE", request.UserConfigType.Trim());
        parameters.Add("@USER_ID", currentUserId);
        parameters.Add("@User_Reg_ID", userRegId);
        parameters.Add("@STORE_ID", request.StoreId);
        parameters.Add("@WAREHOUSE_ID", request.WarehouseId);
        parameters.Add("@MESSAGE", dbType: DbType.String, size: 500, direction: ParameterDirection.Output);

        await conn.ExecuteAsync("SP_MASTER1", parameters, commandType: CommandType.StoredProcedure);
        var message = parameters.Get<string>("@MESSAGE");

        permissionService.InvalidateUserPermissions(userRegId.ToString());

        return Ok(new { message });
    }

    [HttpPatch("{userId:int}/status")]
    public async Task<IActionResult> ToggleStatus(int userId)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.ExecuteAsync(
            "SP_MASTER1",
            new { ACTION = "USER_STATUSUPDATE", USER_ID = userId },
            commandType: CommandType.StoredProcedure);

        permissionService.InvalidateUserPermissions(userId.ToString());

        return Ok(new { message = "User status updated." });
    }

    [HttpGet("dropdowns")]
    public async Task<IActionResult> GetDropdowns()
    {
        await using var conn = new SqlConnection(_connectionString);
        var roles = await conn.QueryAsync("SP_MASTER1", new { ACTION = "DD_ROLE_MASTER" }, commandType: CommandType.StoredProcedure);
        var departments = await conn.QueryAsync("SP_MASTER1", new { ACTION = "DD_DEPARTMENT_MASTER" }, commandType: CommandType.StoredProcedure);
        var designations = await conn.QueryAsync("SP_MASTER1", new { ACTION = "DD_DESIGNATION_MASTER" }, commandType: CommandType.StoredProcedure);
        var stores = await conn.QueryAsync("SP_MASTER1", new { ACTION = "DD_STORE_MASTER" }, commandType: CommandType.StoredProcedure);
        var warehouses = await conn.QueryAsync("SP_MASTER1", new { ACTION = "DD_WAREHOUSE_MASTER" }, commandType: CommandType.StoredProcedure);
        var employees = await conn.QueryAsync("SP_EMPLOYEE_MASTER", new { ACTION = "GET_DROPDOWN" }, commandType: CommandType.StoredProcedure);

        return Ok(new
        {
            roles,
            departments,
            designations,
            stores,
            warehouses,
            employees
        });
    }

    [HttpGet("employees/{empId:int}")]
    public async Task<IActionResult> GetEmployeeDetails(int empId)
    {
        await using var conn = new SqlConnection(_connectionString);
        var row = await conn.QueryFirstOrDefaultAsync(
            "SP_EMPLOYEE_MASTER",
            new { ACTION = "GET_EMPLOYEE_DETAILS", EMP_ID = empId },
            commandType: CommandType.StoredProcedure);
        return row is null ? NotFound(new { message = "Employee not found." }) : Ok(row);
    }
}
