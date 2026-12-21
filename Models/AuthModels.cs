using System.Text.Json.Serialization;

namespace MarkssRetailSuite.Api.Models;

public sealed class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? ModuleName { get; set; }
}

public sealed class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public UserInfo User { get; set; } = new();
    public UserPermissions Permissions { get; set; } = new();
}

public sealed class UserInfo
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserConfigType { get; set; } = string.Empty;
    public string EmailId { get; set; } = string.Empty;
    public string DeptName { get; set; } = string.Empty;
    public string UserType { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string RoleId { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string StoreId { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public string WarehouseId { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
}

public sealed class UserPermissions
{
    public List<int> ModuleIds { get; set; } = [];
    public List<int> MenuIds { get; set; } = [];
    public List<int> SubMenuIds { get; set; } = [];
    [JsonIgnore]
    public List<ModuleAccessDto> Modules { get; set; } = [];
}

public sealed class ModuleAccessDto
{
    public int ModuleId { get; set; }
    public string ModuleName { get; set; } = string.Empty;
}
