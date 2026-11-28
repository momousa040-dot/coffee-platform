using Microsoft.Extensions.Caching.Memory;
using Ubp.Application.Services;
using Ubp.Core.Models;
using Ubp.Core.Results;
using Ubp.Core.Security;
using Ubp.Infrastructure.Repositories;
using Xunit;

namespace Ubp.Tests;

/// <summary>نشاط الشركة (0221): «coffee» يخفي ويمنع شاشات العيادة، و«clinic» لا يغيّر شيئاً.</summary>
public sealed class BusinessProfileTests
{
    private static readonly string[] ClinicOnly =
    {
        ScreenCodes.SalesBookings, ScreenCodes.Reservations,
        ScreenCodes.SalesSettlements, ScreenCodes.SalesExpiredBookings
    };

    private sealed class NoGrants : IPermissionRepository
    {
        public Task<IReadOnlyList<PermissionEntry>> GetRoleGrantsForUserAsync(Guid userId,
            CancellationToken ct = default) => Task.FromResult<IReadOnlyList<PermissionEntry>>([]);

        public Task<IReadOnlyList<PermissionEntry>> GetUserOverridesAsync(Guid userId,
            CancellationToken ct = default) => Task.FromResult<IReadOnlyList<PermissionEntry>>([]);

        public Task ReplaceUserPermissionsAsync(Guid userId, IEnumerable<PermissionEntry> permissions,
            CancellationToken ct = default) => Task.CompletedTask;

        public Task CopyUserPermissionsAsync(Guid sourceUserId, Guid targetUserId,
            CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FixedSettings(string profile) : ISettingsRepository
    {
        public Task<AppSettings?> GetAsync(CancellationToken ct = default) =>
            Task.FromResult<AppSettings?>(new AppSettings { BusinessProfile = profile });

        public Task<AppSettings?> UpdateAsync(AppSettings settings, CancellationToken ct = default) =>
            Task.FromResult<AppSettings?>(settings);

        public Task<bool> ExistsAsync(CancellationToken ct = default) => Task.FromResult(true);

        public Task EnsureAsync(string companyName, string language, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private static ActorContext Admin() => new()
    {
        UserId = Guid.NewGuid(), Username = "admin", IsAdmin = true, Language = "ar", TraceId = "test"
    };

    private static PermissionService Service(string profile) =>
        new(new NoGrants(), new MemoryCache(new MemoryCacheOptions()), null, new FixedSettings(profile));

    [Theory]
    [InlineData(BusinessProfiles.Clinic, true)]
    [InlineData(BusinessProfiles.Coffee, true)]
    [InlineData("shop", false)]
    [InlineData(null, false)]
    public void Only_known_profiles_are_valid(string? value, bool expected) =>
        Assert.Equal(expected, BusinessProfiles.IsValid(value));

    [Fact]
    public void Clinic_and_unknown_profiles_keep_every_screen()
    {
        foreach (var screen in AppRegistry.Screens)
        {
            Assert.True(BusinessProfiles.IsScreenEnabled(BusinessProfiles.Clinic, screen.Code));
            Assert.True(BusinessProfiles.IsScreenEnabled(null, screen.Code));
        }
    }

    [Fact]
    public void Coffee_hides_only_clinic_screens()
    {
        foreach (var code in ClinicOnly)
            Assert.False(BusinessProfiles.IsScreenEnabled(BusinessProfiles.Coffee, code));
        Assert.True(BusinessProfiles.IsScreenEnabled(BusinessProfiles.Coffee, ScreenCodes.PosTerminal));
        Assert.True(BusinessProfiles.IsScreenEnabled(BusinessProfiles.Coffee, ScreenCodes.SalesInvoices));
        Assert.True(BusinessProfiles.IsScreenEnabled(BusinessProfiles.Coffee, ScreenCodes.Items));
    }

    [Fact]
    public async Task Coffee_profile_blocks_clinic_screens_even_for_admin()
    {
        var service = Service(BusinessProfiles.Coffee);
        var actor = Admin();

        var visible = await service.GetVisibleScreenCodesAsync(actor);
        foreach (var code in ClinicOnly)
        {
            Assert.DoesNotContain(code, visible);
            Assert.False(await service.HasAsync(actor, code, ActionCodes.View));
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                service.RequireAsync(actor, code, ActionCodes.View));
        }
        Assert.Contains(ScreenCodes.PosTerminal, visible);
    }

    [Fact]
    public async Task Clinic_profile_keeps_admin_access_to_clinic_screens()
    {
        var service = Service(BusinessProfiles.Clinic);
        var actor = Admin();

        var visible = await service.GetVisibleScreenCodesAsync(actor);
        foreach (var code in ClinicOnly)
        {
            Assert.Contains(code, visible);
            Assert.True(await service.HasAsync(actor, code, ActionCodes.View));
        }
    }
}
