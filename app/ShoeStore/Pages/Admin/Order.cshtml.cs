using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoeStore.Data;

namespace ShoeStore.Pages.Admin;

public class OrderModel(Store store) : PageModel
{
    public OrderRow Order { get; private set; } = null!;
    public List<OrderLine> Lines { get; private set; } = [];
    public List<Item> Statuses { get; private set; } = [];

    public IActionResult OnGet(int id)
    {
        var order = store.Orders().FirstOrDefault(o => o.Id == id);
        if (order is null) return NotFound();
        Order = order;
        Lines = store.Lines(id);
        Statuses = store.Lookup("order_statuses");
        return Page();
    }

    public IActionResult OnPostStatus(int id, int statusId) => Try(id, () => store.SetStatus(id, statusId), "Статус сохранён");

    public IActionResult OnPostQuantity(int id, int variantId, int quantity) =>
        Try(id, () => store.SetQuantity(id, variantId, quantity), "Количество изменено");

    private IActionResult Try(int id, Action action, string success)
    {
        try
        {
            action();
            TempData["Ok"] = success;
        }
        catch (BusinessException e)
        {
            TempData["Error"] = e.Message;
        }
        return RedirectToPage(new { id });
    }
}
