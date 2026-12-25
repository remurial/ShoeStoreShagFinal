using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoeStore.Data;

namespace ShoeStore.Pages.Admin;

public class OrdersModel(Store store) : PageModel
{
    public List<OrderRow> Orders { get; private set; } = [];

    public void OnGet() => Orders = store.Orders();
}
