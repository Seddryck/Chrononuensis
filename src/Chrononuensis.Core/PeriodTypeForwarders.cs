using System.Runtime.CompilerServices;
using Chrononuensis;
using Chrononuensis.Extensions;

// Preserve the public type identities for consumers compiled against the
// monolithic Chrononuensis assembly before the package split.
[assembly: TypeForwardedTo(typeof(IPeriod))]
[assembly: TypeForwardedTo(typeof(IPeriod<>))]
[assembly: TypeForwardedTo(typeof(ICalendarPeriod))]
[assembly: TypeForwardedTo(typeof(IInstantPeriod))]
[assembly: TypeForwardedTo(typeof(IRecognizablePeriod<>))]
[assembly: TypeForwardedTo(typeof(CustomPeriod))]
[assembly: TypeForwardedTo(typeof(InstantPeriod))]
[assembly: TypeForwardedTo(typeof(PeriodConversionExtensions))]
