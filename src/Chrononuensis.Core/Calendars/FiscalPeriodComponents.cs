namespace Chrononuensis;

/// <summary>Determines the Gregorian year used to label a fiscal year.</summary>
public enum FiscalYearLabel
{
    StartYear,
    EndYear
}

/// <summary>Determines which whole week is the first week of a fiscal week-year.</summary>
public enum FiscalWeekRule
{
    /// <summary>The week containing the fiscal year's first date.</summary>
    ContainsFirstDay,
    /// <summary>The first week wholly contained in the fiscal year.</summary>
    FirstFullWeek,
    /// <summary>The first week containing at least four dates of the fiscal year.</summary>
    FirstFourDayWeek
}

/// <summary>The kind of subdivision represented by a fiscal period.</summary>
public enum FiscalPeriodKind
{
    Year,
    Semester,
    Quarter,
    Month,
    Week
}

/// <summary>The labelled fiscal year and optional one-based subdivision number.</summary>
public readonly record struct FiscalPeriodComponents(int Year, int? Number = null);
