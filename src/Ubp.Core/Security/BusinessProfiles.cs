namespace Ubp.Core.Security;

/// <summary>
/// نشاط الشركة (0221): يحدد الموديولات المتاحة في النسخة. «clinic» هو الافتراضي ويُبقي
/// كل الشاشات كما هي؛ «coffee» يخفي ويمنع على السيرفر شاشات الحجز والخدمات المحجوزة.
/// </summary>
public static class BusinessProfiles
{
    public const string Clinic = "clinic";
    public const string Coffee = "coffee";

    public static readonly IReadOnlyList<string> All = new[] { Clinic, Coffee };

    public static bool IsValid(string? value) => value is Clinic or Coffee;

    /// <summary>شاشات خاصة بالعيادة لا تُتاح في نشاط البن.</summary>
    private static readonly HashSet<string> ClinicOnlyScreens = new(StringComparer.OrdinalIgnoreCase)
    {
        ScreenCodes.SalesBookings,
        ScreenCodes.Reservations,
        ScreenCodes.SalesSettlements,
        ScreenCodes.SalesExpiredBookings
    };

    /// <summary>هل الشاشة متاحة في هذا النشاط؟ أي قيمة غير معروفة تُعامل كعيادة (لا تخفي شيئاً).</summary>
    public static bool IsScreenEnabled(string? profile, string screenCode) =>
        !string.Equals(profile?.Trim(), Coffee, StringComparison.OrdinalIgnoreCase)
        || !ClinicOnlyScreens.Contains(screenCode);
}
