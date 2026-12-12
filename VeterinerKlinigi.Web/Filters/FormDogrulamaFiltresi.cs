using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace VeterinerKlinigi.Web.Filters;

public class FormDogrulamaFiltresi : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is AntiforgeryValidationFailedResult)
        {
            context.Result = new ViewResult
            {
                ViewName = "~/Views/Shared/FormGecersiz.cshtml",
                StatusCode = 400
            };
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}