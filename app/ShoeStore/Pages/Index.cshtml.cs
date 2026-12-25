using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoeStore.Data;
using ShoeStore.Logic;

namespace ShoeStore.Pages;

public class IndexModel(Store store) : PageModel
{
    public CatalogFilter Filter { get; private set; } = new(null, null, null, null, null, null);
    public List<CatalogRow> Rows { get; private set; } = [];
    public List<Item> Brands { get; private set; } = [];
    public List<Item> Categories { get; private set; } = [];

    public void OnGet(string? search, int? brand, int? category, decimal? minPrice, decimal? maxPrice, string? sort)
    {
        Filter = new(search, brand, category, minPrice, maxPrice, sort);
        if (minPrice > maxPrice) TempData["Error"] = "Минимальная цена больше максимальной";
        Rows = store.Catalog(Filter);
        Brands = store.Lookup("brands");
        Categories = store.Lookup("categories");
    }

    public IActionResult OnPost(int variantId, int quantity)
    {
        if (!User.IsInRole("customer")) return RedirectToPage("/Login");
        var cart = HttpContext.Session.GetCart();
        var result = CartLogic.Add(cart, variantId, quantity, store.Stock(variantId));
        if (result.Ok) HttpContext.Session.SaveCart(cart);
        TempData[result.Ok ? "Ok" : "Error"] = result.Message;
        return Redirect("/" + Request.QueryString);
    }
}
