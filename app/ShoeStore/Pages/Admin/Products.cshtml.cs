using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoeStore.Data;

namespace ShoeStore.Pages.Admin;

public class ProductsModel(Store store) : PageModel
{
    public List<ProductRow> Products { get; private set; } = [];

    public void OnGet() => Products = store.Products();

    public IActionResult OnPost(int id, bool active)
    {
        store.SetActive(id, active);
        TempData["Ok"] = active ? "Товар возвращён в продажу" : "Товар снят с продажи";
        return RedirectToPage();
    }
}
