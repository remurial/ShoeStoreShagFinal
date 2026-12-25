namespace ShoeStore.Logic;

public record CartResult(bool Ok, string Message);

public static class CartLogic
{
    public static CartResult Add(IDictionary<int, int> cart, int variantId, int quantity, int? stock)
    {
        if (stock is null)
            return new(false, "Товар не найден");
        if (quantity <= 0)
            return new(false, "Количество должно быть больше нуля");

        cart.TryGetValue(variantId, out var inCart);
        if (quantity > stock.Value - inCart)
            return new(false, $"Недостаточно товара: на складе {stock}, в корзине уже {inCart}");

        cart[variantId] = inCart + quantity;
        return new(true, "Товар добавлен в корзину");
    }
}
