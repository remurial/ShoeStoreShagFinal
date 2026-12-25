using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace ShoeStore.Pages;

[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public string Message { get; private set; } = "Произошла непредвиденная ошибка. Повторите действие позже.";

    public void OnGet() => Fill();
    public void OnPost() => Fill();

    private void Fill()
    {
        var error = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
        if (error is NpgsqlException and not PostgresException || error is PostgresException { SqlState: ['5', '7', ..] })
            Message = "Нет связи с базой данных. Проверьте, запущен ли сервер PostgreSQL.";
    }
}
