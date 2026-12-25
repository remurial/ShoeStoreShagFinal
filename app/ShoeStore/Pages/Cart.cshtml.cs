using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoeStore.Data;

namespace ShoeStore.Pages;

public class CartModel(Store store) : PageModel
{
    public List<(CatalogRow Row, int Quantity)> Lines { get; private set; } = [];
    public List<Item> Payments { get; private set; } = [];

    public void OnGet()
    {
        var cart = HttpContext.Session.GetCart();
        Lines = store.Catalog(new(null, null, null, null, null, null))
            .Where(r => cart.ContainsKey(r.VariantId)).Select(r => (r, cart[r.VariantId])).ToList();
        Payments = store.Lookup("payment_methods");
    }

    public IActionResult OnPostRemove(int variantId)
    {
        var cart = HttpContext.Session.GetCart();
        cart.Remove(variantId);
        HttpContext.Session.SaveCart(cart);
        return RedirectToPage();
    }

    public IActionResult OnPost(string? address, int paymentId)
    {
        try
        {
            var customerId = int.Parse(User.FindFirst("customer")!.Value);
            var id = store.Checkout(customerId, address ?? "", paymentId, HttpContext.Session.GetCart());
            HttpContext.Session.Remove("cart");
            TempData["Ok"] = $"Заказ №{id} оформлен";
            return RedirectToPage("/MyOrders");
        }
        catch (BusinessException e)
        {
            TempData["Error"] = e.Message;
            return RedirectToPage();
        }
    }
}
