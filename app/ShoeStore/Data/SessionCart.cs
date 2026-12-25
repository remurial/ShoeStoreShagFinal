using System.Text.Json;

namespace ShoeStore.Data;

public static class SessionCart
{
    public static Dictionary<int, int> GetCart(this ISession session) =>
        JsonSerializer.Deserialize<Dictionary<int, int>>(session.GetString("cart") ?? "{}")!;

    public static void SaveCart(this ISession session, Dictionary<int, int> cart) =>
        session.SetString("cart", JsonSerializer.Serialize(cart));
}
