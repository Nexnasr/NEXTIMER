namespace NEXTimer.Models;

/// <summary>
/// A calculation method as exposed by the Aladhan API. Only the parameters needed by the
/// offline calculator are kept here; the API is always queried with <see cref="Id"/>.
/// </summary>
public sealed class CalculationMethod
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string NameArabic { get; init; } = string.Empty;
    public double FajrAngle { get; init; }
    public double IshaAngle { get; init; }

    /// <summary>When greater than zero, Isha = Maghrib + this many minutes (instead of an angle).</summary>
    public int IshaMinutes { get; init; }

    /// <summary>Minutes added to sunset for Maghrib (Jordan adds 5).</summary>
    public int MaghribMinutes { get; init; }

    public static readonly CalculationMethod Jordan = new()
    {
        Id = 23,
        Name = "Ministry of Awqaf, Islamic Affairs and Holy Places, Jordan",
        NameArabic = "وزارة الأوقاف الأردنية",
        FajrAngle = 18,
        IshaAngle = 18,
        MaghribMinutes = 5
    };

    public static readonly CalculationMethod MuslimWorldLeague = new()
    {
        Id = 3,
        Name = "Muslim World League",
        NameArabic = "رابطة العالم الإسلامي",
        FajrAngle = 18,
        IshaAngle = 17
    };

    public static readonly CalculationMethod UmmAlQura = new()
    {
        Id = 4,
        Name = "Umm al-Qura University, Makkah",
        NameArabic = "أم القرى - مكة المكرمة",
        FajrAngle = 18.5,
        IshaMinutes = 90
    };

    public static readonly CalculationMethod Karachi = new()
    {
        Id = 1,
        Name = "University of Islamic Sciences, Karachi",
        NameArabic = "جامعة العلوم الإسلامية - كراتشي",
        FajrAngle = 18,
        IshaAngle = 18
    };

    public static readonly CalculationMethod Egyptian = new()
    {
        Id = 5,
        Name = "Egyptian General Authority of Survey",
        NameArabic = "الهيئة المصرية العامة للمساحة",
        FajrAngle = 19.5,
        IshaAngle = 17.5
    };

    public static readonly CalculationMethod NorthAmerica = new()
    {
        Id = 2,
        Name = "Islamic Society of North America",
        NameArabic = "الجمعية الإسلامية لأمريكا الشمالية",
        FajrAngle = 15,
        IshaAngle = 15
    };

    public static readonly IReadOnlyList<CalculationMethod> All = new[]
    {
        Jordan, MuslimWorldLeague, UmmAlQura, Karachi, Egyptian, NorthAmerica
    };

    public static CalculationMethod ById(int id) => All.FirstOrDefault(m => m.Id == id) ?? Jordan;
}
