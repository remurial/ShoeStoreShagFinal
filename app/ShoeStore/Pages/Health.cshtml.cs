using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoeStore.Data;

namespace ShoeStore.Pages;

public class HealthModel(Db db) : PageModel
{
    public string Version { get; private set; } = "";
    public string Database { get; private set; } = "";
    public long Tables { get; private set; }

    public void OnGet()
    {
        Version = "PostgreSQL " + db.Scalar("SELECT current_setting('server_version')");
        Database = (string)db.Scalar("SELECT current_database()::text")!;
        Tables = (long)db.Scalar("SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public'")!;
    }
}
