using NUnit.Framework;

namespace Chrononuensis.Testing;

public class PeriodNavigationTests
{
    [Test]
    public void AdjacentPeriods_ImplementSharedContract()
    {
        Check(new Year(2025), new Year(2026));
        Check(new YearMonth(2025, 6), new YearMonth(2025, 7));
        Check(new YearMonth(2025, 12), new YearMonth(2026, 1));
        Check(new YearQuarter(2025, 4), new YearQuarter(2026, 1));
        Check(new YearSemester(2025, 2), new YearSemester(2026, 1));
        Check(new YearWeek(2020, 52), new YearWeek(2020, 53));
        Check(new YearWeek(2020, 53), new YearWeek(2021, 1));
        Check(new YearWeek(2021, 52), new YearWeek(2022, 1));
        Check(new YearDay(2024, 365), new YearDay(2024, 366));
        Check(new YearDay(2024, 366), new YearDay(2025, 1));
        Check(new YearDay(2025, 365), new YearDay(2026, 1));
        Check(new Decade(2020), new Decade(2030));
        Check(new Century(20), new Century(21));
        Check(new Olympiad(1), new Olympiad(2));
        Check(new Olympiad(39), new Olympiad(40));
    }

    private static void Check<T>(T period, T next) where T : struct, INavigablePeriod<T>
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.Next(), Is.EqualTo(next));
            Assert.That(period.Navigate(1), Is.EqualTo(next));
            Assert.That(next.Navigate(-1), Is.EqualTo(period));
            Assert.That(period.Navigate(0), Is.EqualTo(period));
            Assert.That(next.Previous(), Is.EqualTo(period));
            Assert.That(period.Next().Previous(), Is.EqualTo(period));
            Assert.That(next.Previous().Next(), Is.EqualTo(next));
            Assert.That(period.EndDateExclusive, Is.EqualTo(next.StartDate));
        }
    }

    [Test]
    public void Navigate_SupportsSignedOffsets()
    {
        CheckOffset(new Year(2025), 3, new Year(2028));
        CheckOffset(new YearMonth(2025, 11), 14, new YearMonth(2027, 1));
        CheckOffset(new YearQuarter(2025, 4), 2, new YearQuarter(2026, 2));
        CheckOffset(new YearSemester(2025, 2), 3, new YearSemester(2027, 1));
        CheckOffset(new YearDay(2024, 365), 3, new YearDay(2025, 2));
        CheckOffset(new YearWeek(2020, 52), 3, new YearWeek(2021, 2));
        CheckOffset(new Decade(2020), 3, new Decade(2050));
        CheckOffset(new Century(19), 2, new Century(21));
        CheckOffset(new Olympiad(1), 39, new Olympiad(40));
    }

    private static void CheckOffset<T>(T period, int count, T expected) where T : struct, INavigablePeriod<T>
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.Navigate(count), Is.EqualTo(expected));
            Assert.That(expected.Navigate(-count), Is.EqualTo(period));
            Assert.That(period.Navigate(count).Navigate(-count), Is.EqualTo(period));
        }
    }

    [Test]
    public void Navigate_ExtremeOffsetsCannotWrap()
    {
        CheckExtremeOffsets(new Year(2025));
        CheckExtremeOffsets(new YearMonth(2025, 1));
        CheckExtremeOffsets(new YearQuarter(2025, 1));
        CheckExtremeOffsets(new YearSemester(2025, 1));
        CheckExtremeOffsets(new YearDay(2025, 1));
        CheckExtremeOffsets(new YearWeek(2025, 1));
        CheckExtremeOffsets(new Decade(2020));
        CheckExtremeOffsets(new Century(21));
        CheckExtremeOffsets(new Olympiad(20));
    }

    private static void CheckExtremeOffsets<T>(T period) where T : struct, INavigablePeriod<T>
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => period.Navigate(int.MinValue), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => period.Navigate(int.MaxValue), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }

    [Test]
    public void Navigation_RejectsUnrepresentablePeriods()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => new Year(1).Previous(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new Year(9998).Next(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearMonth(1, 1).Previous(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearMonth(9999, 11).Next(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearQuarter(1, 1).Previous(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearSemester(1, 1).Previous(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearDay(1, 1).Previous(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearDay(9999, 364).Next(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new YearWeek(1, 1).Previous(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new Decade(10).Previous(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new Century(1).Previous(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new Olympiad(1).Previous(), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new Olympiad(40).Next(), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }

    [Test]
    public void NonNavigablePeriods_DoNotExposeNavigationContract()
    {
        Assert.That(typeof(CustomPeriod).GetInterfaces().Any(IsNavigationInterface), Is.False);
        Assert.That(typeof(MonthDay).GetInterfaces().Any(IsNavigationInterface), Is.False);
    }

    private static bool IsNavigationInterface(Type type)
        => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(INavigablePeriod<>);
}
