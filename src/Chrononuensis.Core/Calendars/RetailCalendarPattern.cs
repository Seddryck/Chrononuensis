namespace Chrononuensis;

/// <summary>Determines the number of whole weeks in each of the three retail periods of a quarter.</summary>
public enum RetailCalendarPattern
{
    FourFourFive,
    FourFiveFour,
    FiveFourFour
}

/// <summary>The kind of subdivision represented by a retail calendar period.</summary>
public enum RetailPeriodKind
{
    Year,
    Semester,
    Quarter,
    Period,
    Week
}
