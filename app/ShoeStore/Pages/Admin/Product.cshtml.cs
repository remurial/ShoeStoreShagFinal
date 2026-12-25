using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;
using ShoeStore.Data;
using ShoeStore.Logic;

namespace ShoeStore.Pages.Admin;

public class ProductModel(Store store) : PageModel
{
    public int Id { get; private set; }
    public ProductInput Input { get; private set; } = new("", "", 0, 0, 0);
    public List<string> Errors { get; private set; } = [];
    public List<Item> Brands { get; private set; } = [];
    public List<Item> Categories { get; private set; } = [];
    public List<Item> Colors { get; private set; } = [];
    public List<VariantRow> Variants { get; private set; } = [];

    public IActionResult OnGet(int id)
    {
        if (id > 0)
        {
            var p = store.Products().FirstOrDefault(x => x.Id == id);
            if (p is null) return NotFound();
            Input = new(p.Article, p.Name, p.BrandId, p.CategoryId, p.Price);
        }
        return Show(id);
    }

    public IActionResult OnPost(int id, string? article, string? name, int brandId, int categoryId, string? price)
    {
        decimal.TryParse(price?.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var value);
        Input = new(article, name, brandId, categoryId, value);
        Errors = ProductLogic.Validate(Input);
        if (Errors.Count > 0) return Show(id);
        try
        {
            if (id > 0) store.UpdateProduct(id, Input);
            else id = store.AddProduct(Input);
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            Errors.Add("Товар с таким артикулом уже есть");
            return Show(id);
        }
        catch (BusinessException e)
        {
            Errors.Add(e.Message);
            return Show(id);
        }
        TempData["Ok"] = "Товар сохранён";
        return Redirect($"/Admin/Product?id={id}");
    }

    public IActionResult OnPostVariant(int id, int colorId, short? size, int stock)
    {
        try
        {
            if (!ModelState.IsValid) throw new BusinessException("Проверьте размер и остаток: нужны целые числа");
            store.SaveVariant(id, colorId, size, stock);
            TempData["Ok"] = "Остаток сохранён";
        }
        catch (BusinessException e)
        {
            TempData["Error"] = e.Message;
        }
        return Redirect($"/Admin/Product?id={id}");
    }

    private PageResult Show(int id)
    {
        Id = id;
        Brands = store.Lookup("brands");
        Categories = store.Lookup("categories");
        Colors = store.Lookup("colors");
        if (id > 0) Variants = store.Variants(id);
        return Page();
    }
}
