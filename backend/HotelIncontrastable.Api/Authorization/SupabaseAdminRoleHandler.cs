using Microsoft.AspNetCore.Authorization;
using Npgsql;

namespace HotelIncontrastable.Api.Authorization;

public sealed class SupabaseAdminRoleHandler(
    NpgsqlDataSource dataSource,
    IHttpContextAccessor httpContextAccessor)
    : AuthorizationHandler<AdminRoleRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AdminRoleRequirement requirement)
    {
        var userIdValue = context.User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return;
        }

        var cancellationToken = httpContextAccessor.HttpContext?.RequestAborted ?? CancellationToken.None;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT role FROM public.user_roles WHERE user_id = @user_id;",
            connection);
        command.Parameters.AddWithValue("user_id", userId);

        if (await command.ExecuteScalarAsync(cancellationToken) is string role &&
            string.Equals(role, "admin", StringComparison.Ordinal))
        {
            context.Succeed(requirement);
        }
    }
}
