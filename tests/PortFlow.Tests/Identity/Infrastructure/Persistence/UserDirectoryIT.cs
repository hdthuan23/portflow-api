using Microsoft.Extensions.DependencyInjection;
using PortFlow.Identity.Api;
using PortFlow.Tests.Support;
using PortFlow.Tests.Support.Security;

namespace PortFlow.Tests.Identity.Infrastructure.Persistence;

public class UserDirectoryIT(IntegrationFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task FindsSeededUserWhoNeverLoggedIn()
    {
        var user = await Directory(d => d.FindAsync(SeedUser.LEGAL01.Id));
        Assert.NotNull(user);
        Assert.Equal("legal01", user.Username);
        Assert.Equal("Hoàng Văn Em", user.FullName);
        Assert.Equal(SeedUser.DEPT_PC, user.DepartmentId);
        Assert.Equal("em.hv@abc.vn", user.Email);
        Assert.Null(await Directory(d => d.FindAsync(Guid.NewGuid())));
    }

    [Fact]
    public async Task FindsActiveUsersByRole()
    {
        var directors = (await Directory(d => d.FindActiveByRoleAsync("DIRECTOR"))).Select(u => u.Id).ToList();
        Assert.Contains(SeedUser.DIRECTOR.Id, directors);
        Assert.Contains(SeedUser.DIRECTOR2.Id, directors);
        Assert.DoesNotContain(SeedUser.DIRECTOR.Id, (await Directory(d => d.FindActiveByRoleAsync("ADMIN"))).Select(u => u.Id));
    }

    [Fact]
    public async Task FindsActiveUsersByRoleInDepartment()
    {
        Assert.Contains(SeedUser.SALES01.Id,
            (await Directory(d => d.FindActiveByRoleInDepartmentAsync("SALES", SeedUser.DEPT_KD))).Select(u => u.Id));
        Assert.Empty(await Directory(d => d.FindActiveByRoleInDepartmentAsync("SALES", SeedUser.DEPT_PC)));
    }

    [Fact]
    public async Task ResolvesHeadOfDepartment()
    {
        Assert.Equal(SeedUser.SALESMGR.Id, (await Directory(d => d.HeadOfDepartmentAsync(SeedUser.DEPT_KD)))?.Id);
        Assert.Equal(SeedUser.SALESMGR.Id, (await Directory(d => d.HeadOfDepartmentOfAsync(SeedUser.SALES01.Id)))?.Id);
        Assert.Null(await Directory(d => d.HeadOfDepartmentAsync(SeedUser.DEPT_PC)));
    }

    [Fact]
    public async Task ReportsActivityAndNames()
    {
        Assert.True(await Directory(d => d.IsActiveAsync(SeedUser.ACC01.Id)));
        Assert.False(await Directory(d => d.IsActiveAsync(Guid.NewGuid())));
        var names = await Directory(d => d.FullNamesAsync([SeedUser.SALES01.Id, SeedUser.DIRECTOR.Id, SeedUser.SALES01.Id]));
        Assert.Equal(2, names.Count);
        Assert.Equal("Nguyễn Văn An", names[SeedUser.SALES01.Id]);
        Assert.Equal("Võ Thị Giang", names[SeedUser.DIRECTOR.Id]);
        Assert.Empty(await Directory(d => d.FullNamesAsync([])));
    }

    [Fact]
    public async Task ExposesDepartmentCodeAndRolePermissions()
    {
        Assert.Equal("KD", await Directory(d => d.DepartmentCodeOfAsync(SeedUser.SALES01.Id)));
        Assert.Contains("Contract.Submit", (await Directory(d => d.PermissionsOfRoleAsync("SALES")))!);
        Assert.Null(await Directory(d => d.PermissionsOfRoleAsync("NOPE")));
    }

    [Fact]
    public async Task FindsDistinctActivePermissionHoldersAcrossRolesAndDepartments()
    {
        const string permission = "ESign.Admin";
        var suffix = Guid.NewGuid().ToString("N");
        var firstRole = "test-first-" + suffix;
        var secondRole = "test-second-" + suffix;
        var roles = new[] { firstRole, secondRole };
        var ids = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
        try
        {
            await ExecuteAsync("""
                INSERT INTO identity.role(code, name, permissions)
                SELECT code, code, ARRAY[CAST(@permission AS text)] FROM unnest(@roles) AS r(code)
                """, new { roles, permission });
            await SeedPermissionUserAsync(ids[0], SeedUser.DEPT_KD, true, roles);
            await SeedPermissionUserAsync(ids[1], SeedUser.DEPT_PC, true, [secondRole]);
            await SeedPermissionUserAsync(ids[2], SeedUser.DEPT_KD, false, [firstRole]);
            await SeedPermissionUserAsync(ids[3], SeedUser.DEPT_KD, true, []);
            await SeedPermissionUserAsync(ids[4], null, true, [firstRole]);

            var recipients = await Directory(d => d.FindActiveUserIdsByPermissionAsync(permission));
            Assert.Contains(SeedUser.ADMIN.Id, recipients);
            Assert.Equal(new[] { ids[0], ids[1], ids[4] }.Order(), recipients.Where(ids.Contains).Order());
            var provisioned = await Directory(d => d.FindProvisionedActiveUserIdsByPermissionAsync(permission));
            Assert.Contains(SeedUser.ADMIN.Id, provisioned);
            Assert.Equal(new[] { ids[0], ids[1] }.Order(), provisioned.Where(ids.Contains).Order());
            Assert.Empty(await Directory(d => d.FindProvisionedActiveUserIdsByPermissionAsync("unknown-" + suffix)));
            Assert.Empty(await Directory(d => d.FindActiveUserIdsByPermissionAsync("unknown-" + suffix)));

            var unassignedPermission = "unassigned-" + suffix;
            await ExecuteAsync("INSERT INTO identity.role(code, name, permissions) VALUES(@code, @code, ARRAY[CAST(@code AS text)])",
                new { code = unassignedPermission });
            Assert.Empty(await Directory(d => d.FindActiveUserIdsByPermissionAsync(unassignedPermission)));

            await ExecuteAsync("UPDATE identity.role SET permissions = '{}' WHERE code = @firstRole", new { firstRole });
            recipients = await Directory(d => d.FindActiveUserIdsByPermissionAsync(permission));
            Assert.Equal(new[] { ids[0], ids[1] }.Order(), recipients.Where(ids.Contains).Order());
        }
        finally
        {
            await ExecuteAsync("DELETE FROM identity.app_user WHERE id = ANY(@ids)", new { ids });
            await ExecuteAsync("DELETE FROM identity.role WHERE code = ANY(@roles)",
                new { roles = new[] { firstRole, secondRole, "unassigned-" + suffix } });
        }
    }

    private Task SeedPermissionUserAsync(Guid id, Guid? department, bool active, string[] roles) =>
        ExecuteAsync("""
            INSERT INTO identity.app_user(id, username, full_name, department_id, active)
            VALUES(@id, @name, @name, @department, @active);
            INSERT INTO identity.user_role(user_id, role_code)
            SELECT @id, unnest(@roles);
            """, new { id, name = "permission-" + id.ToString("N"), department, active, roles });

    private async Task<T> Directory<T>(Func<IUserDirectory, Task<T>> query)
    {
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<IUserDirectory>());
    }
}
