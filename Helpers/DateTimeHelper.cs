using System;

namespace MatheeBookingSystem.Helpers;

public static class DateTimeHelper
{
    private static Func<DateTime> nowProvider = () => DateTime.Now;

    public static DateTime GetCurrentEditDateTime()
    {
        return nowProvider();
    }

    public static void SetNowProvider(Func<DateTime> provider)
    {
        nowProvider = provider ?? throw new ArgumentNullException(nameof(provider));
    }

    public static void ResetNowProvider()
    {
        nowProvider = () => DateTime.Now;
    }
}

