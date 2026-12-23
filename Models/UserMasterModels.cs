namespace MarkssRetailSuite.Api.Models;

public sealed class CreateUserRequest
{
    public int EmployeeId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string UserConfigType { get; set; } = string.Empty;
    public string UserModuleName { get; set; } = string.Empty;
    public string UserMenuName { get; set; } = string.Empty;
    public string UserSubMenuName { get; set; } = string.Empty;
    public long? StoreId { get; set; }
    public long? WarehouseId { get; set; }
}

public sealed class UpdateUserRequest
{
    public int EmployeeId { get; set; }
    public int? RoleId { get; set; }
    public int? DeptId { get; set; }
    public int? DesignationId { get; set; }
    public string? Designation { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string UserConfigType { get; set; } = string.Empty;
    public string UserModuleName { get; set; } = string.Empty;
    public string UserMenuName { get; set; } = string.Empty;
    public string UserSubMenuName { get; set; } = string.Empty;
    public long? StoreId { get; set; }
    public long? WarehouseId { get; set; }
}
