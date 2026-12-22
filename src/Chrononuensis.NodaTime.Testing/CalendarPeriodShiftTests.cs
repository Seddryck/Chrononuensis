using Chrononuensis.Extensions;
using NodaTime;
using NUnit.Framework;

namespace Chrononuensis.Testing;

public class CalendarPeriodShiftTests
{
    [Test]
    public void Shift_MonthQuarterAndYear()
    {
        Check(new YearMonth(2025, 1), Period.FromMonths(1), new DateOnly(2025, 2, 1), new DateOnly(2025, 3, 1));
        Check(new YearQuarter(2025, 1), Period.FromMonths(1), new DateOnly(2025, 2, 1), new DateOnly(2025, 5, 1));
        Check(new Year(2025), Period.FromYears(1), new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1));
        Check(new YearMonth(2025, 12), Period.FromMonths(1), new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 1));
    }

    [Test]
    public void Shift_NegativeZeroAndCompoundOffsets()
    {
        Check(new YearMonth(2025, 1), Period.FromMonths(-2), new DateOnly(2024, 11, 1), new DateOnly(2024, 12, 1));
        Check(new YearMonth(2025, 1), Period.Zero, new DateOnly(2025, 1, 1), new DateOnly(2025, 2, 1));
        var compound = Period.FromYears(1) + Period.FromMonths(1) + Period.FromWeeks(-1) + Period.FromDays(3);
        Check(new YearMonth(2025, 1), compound, new DateOnly(2026, 1, 28), new DateOnly(2026, 2, 25));
    }

    [Test]
    public void Shift_MonthEndAndLeapYear()
    {
        Check(new CustomPeriod(new DateOnly(2024, 1, 31), new DateOnly(2024, 2, 2)),
            Period.FromMonths(1), new DateOnly(2024, 2, 29), new DateOnly(2024, 3, 2));
        Check(new CustomPeriod(new DateOnly(2024, 2, 29), new DateOnly(2024, 3, 1)),
            Period.FromYears(1), new DateOnly(2025, 2, 28), new DateOnly(2025, 3, 1));
    }

    [Test]
    public void Shift_RecognizesAlignedResults()
    {
        ICalendarPeriod period = new YearQuarter(2025, 1);
        Assert.That(period.Shift(Period.FromMonths(3)).To<YearQuarter>(), Is.EqualTo(new YearQuarter(2025, 2)));
        Assert.That(period.Shift(Period.FromMonths(1)).Is<YearQuarter>(), Is.False);
    }

    [Test]
    public void Shift_RejectsSubDayOffsets()
    {
        Period[] offsets =
        [
            Period.FromHours(24), Period.FromMinutes(-1), Period.FromSeconds(1),
            Period.FromMilliseconds(1), Period.FromTicks(1), Period.FromNanoseconds(1),
            Period.FromDays(2) + Period.FromHours(1)
        ];
        foreach (var offset in offsets)
            Assert.That(() => new Year(2025).Shift(offset), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Shift_RejectsCollapsedOrUnrepresentableRanges()
    {
        var monthEnd = new CustomPeriod(new DateOnly(2025, 1, 30), new DateOnly(2025, 1, 31));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => monthEnd.Shift(Period.FromMonths(1)), Throws.TypeOf<InvalidOperationException>());
            Assert.That(() => new Year(1).Shift(Period.FromYears(-1)), Throws.TypeOf<InvalidOperationException>());
            Assert.That(() => new Year(9998).Shift(Period.FromYears(2)), Throws.TypeOf<InvalidOperationException>());
            Assert.That(() => new Year(2025).Shift(Period.FromDays(int.MaxValue)), Throws.TypeOf<InvalidOperationException>());
        }
    }

    [Test]
    public void Shift_RejectsNullArguments()
    {
        ICalendarPeriod? period = null;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => period!.Shift(Period.Zero), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => new Year(2025).Shift(null!), Throws.TypeOf<ArgumentNullException>());
        }
    }

    private static void Check(ICalendarPeriod original, Period offset, DateOnly start, DateOnly end)
    {
        var originalStart = original.StartDate;
        var originalEnd = original.EndDateExclusive;
        var shifted = original.Shift(offset);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(shifted.StartDate, Is.EqualTo(start));
            Assert.That(shifted.EndDateExclusive, Is.EqualTo(end));
            Assert.That(shifted.Contains(start), Is.True);
            Assert.That(shifted.Contains(end), Is.False);
            Assert.That(original.StartDate, Is.EqualTo(originalStart));
            Assert.That(original.EndDateExclusive, Is.EqualTo(originalEnd));
        }
    }
}
