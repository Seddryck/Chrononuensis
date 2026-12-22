using Chrononuensis.Extensions;
using NUnit.Framework;

namespace Chrononuensis.Testing;

public class PeriodRecognitionTests
{
    [Test]
    public void Recognize_ExactBoundsAndExistingConcreteValues()
    {
        CheckExact(new Year(2025), new DateOnly(2025, 1, 1), new DateOnly(2026, 1, 1));
        CheckExact(new YearMonth(2024, 2), new DateOnly(2024, 2, 1), new DateOnly(2024, 3, 1));
        CheckExact(new YearQuarter(2025, 2), new DateOnly(2025, 4, 1), new DateOnly(2025, 7, 1));
        CheckExact(new YearSemester(2025, 2), new DateOnly(2025, 7, 1), new DateOnly(2026, 1, 1));
        CheckExact(new YearWeek(2020, 53), new DateOnly(2020, 12, 28), new DateOnly(2021, 1, 4));
        CheckExact(new YearWeek(2025, 1), new DateOnly(2024, 12, 30), new DateOnly(2025, 1, 6));
        CheckExact(new YearDay(2024, 60), new DateOnly(2024, 2, 29), new DateOnly(2024, 3, 1));
        CheckExact(new Decade(2020), new DateOnly(2020, 1, 1), new DateOnly(2030, 1, 1));
        CheckExact(new Century(21), new DateOnly(2001, 1, 1), new DateOnly(2101, 1, 1));
        CheckExact(new Olympiad(1), new DateOnly(1896, 1, 1), new DateOnly(1900, 1, 1));
        CheckExact(new Olympiad(40), new DateOnly(2052, 1, 1), new DateOnly(2056, 1, 1));
    }

    private static void CheckExact<T>(T expected, DateOnly start, DateOnly end)
        where T : struct, IRecognizablePeriod<T>
    {
        ICalendarPeriod custom = new CustomPeriod(start, end);
        CheckConversion(custom, expected);
        CheckConversion(expected, expected);
        CheckMismatch<T>(new CustomPeriod(start.AddDays(-1), end));
        CheckMismatch<T>(new CustomPeriod(start, end.AddDays(1)));
    }

    private static void CheckConversion<T>(ICalendarPeriod source, T expected)
        where T : struct, IRecognizablePeriod<T>
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(source.Is<T>(), Is.True);
            Assert.That(source.TryTo<T>(out var result), Is.True);
            Assert.That(result, Is.EqualTo(expected));
            Assert.That(source.To<T>(), Is.EqualTo(expected));
            Assert.That(T.TryRecognize(source, out var recognized), Is.True);
            Assert.That(recognized, Is.EqualTo(expected));
        }
    }

    private static void CheckMismatch<T>(ICalendarPeriod period) where T : struct, IRecognizablePeriod<T>
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(period.Is<T>(), Is.False);
            Assert.That(period.TryTo<T>(out _), Is.False);
            Assert.That(() => period.To<T>(), Throws.TypeOf<InvalidCastException>());
        }
    }

    [Test]
    public void Recognize_EqualDurationWithoutAlignmentDoesNotMatch()
    {
        CheckMismatch<YearQuarter>(new CustomPeriod(new DateOnly(2025, 2, 1), new DateOnly(2025, 5, 1)));
        CheckMismatch<YearMonth>(new YearQuarter(2025, 1));
        CheckMismatch<Olympiad>(new CustomPeriod(new DateOnly(1897, 1, 1), new DateOnly(1901, 1, 1)));

        ICalendarPeriod period = new CustomPeriod(new DateOnly(2025, 2, 1), new DateOnly(2025, 5, 1));
        Assert.That(period.TryTo<YearMonth>(out var result), Is.False);
        Assert.That(result.Year, Is.Zero);
        Assert.That(result.Month, Is.Zero);
    }

    [Test]
    public void Recognize_UnrepresentableTargetReturnsFalse()
    {
        CheckMismatch<Olympiad>(new CustomPeriod(new DateOnly(1892, 1, 1), new DateOnly(1896, 1, 1)));
        CheckMismatch<Olympiad>(new CustomPeriod(new DateOnly(2056, 1, 1), new DateOnly(2060, 1, 1)));
        CheckMismatch<Decade>(new CustomPeriod(new DateOnly(1, 1, 1), new DateOnly(10, 1, 1)));

        var lastDays = new CustomPeriod(new DateOnly(9999, 12, 27), DateOnly.MaxValue);
        CheckMismatch<Year>(lastDays);
        CheckMismatch<YearMonth>(lastDays);
        CheckMismatch<YearQuarter>(lastDays);
        CheckMismatch<YearSemester>(lastDays);
        CheckMismatch<YearWeek>(lastDays);
        CheckMismatch<Decade>(lastDays);
        CheckMismatch<Century>(lastDays);
    }

    [Test]
    public void Recognize_NullSourceThrows()
    {
        ICalendarPeriod? period = null;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => period!.Is<Year>(), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => period!.TryTo<Year>(out _), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => period!.To<Year>(), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => Year.TryRecognize(period!, out _), Throws.TypeOf<ArgumentNullException>());
        }
    }
}
