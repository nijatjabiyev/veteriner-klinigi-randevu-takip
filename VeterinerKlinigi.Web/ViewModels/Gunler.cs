using Microsoft.AspNetCore.Mvc.Rendering;
using System.Globalization;

namespace VeterinerKlinigi.Web.ViewModels;

public static class Gunler
{
    public static string Ad(DayOfWeek? gun)
    {
        if (!gun.HasValue)
            return "—";

        return CultureInfo.GetCultureInfo("tr-TR").DateTimeFormat.GetDayName(gun.Value);
    }

    public static IEnumerable<SelectListItem> Secenekler()
    {
        // Pazartesi ile başla. DayOfWeek içinde pazar günü 0 değerindedir.
        for (int i = 1; i <= 7; i++)
        {
            int gun = i % 7;
            yield return new SelectListItem(Ad((DayOfWeek)gun), gun.ToString());
        }
    }
}
