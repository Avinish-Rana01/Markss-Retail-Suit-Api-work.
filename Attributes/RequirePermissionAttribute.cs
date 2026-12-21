using System.Security.Claims;
using MarkssRetailSuite.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MarkssRetailSuite.Api.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute(int moduleId = 0, int subMenuId = 0) : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var userId = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var permissionService = context.HttpContext.RequestServices.GetRequiredService<IPermissionService>();
        var perms = await permissionService.GetUserPermissionsAsync(userId);

        if (moduleId > 0 && !perms.ModuleIds.Contains(moduleId))
        {
            context.Result = new ObjectResult(new { message = "Forbidden: You do not have access to this module." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
            return;
        }

        if (subMenuId > 0 && !perms.SubMenuIds.Contains(subMenuId))
        {
            context.Result = new ObjectResult(new { message = "Forbidden: You do not have access to this screen." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
            return;
        }

        await next();
    }
}
