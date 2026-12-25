using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoeStore.Data;

namespace ShoeStore.Pages;

public class MyOrdersModel(Store store) : PageModel
{
    public List<OrderRow> Orders { get; private set; } = [];

    public void OnGet() => Orders = store.Orders(int.Parse(User.FindFirst("customer")!.Value));
}
