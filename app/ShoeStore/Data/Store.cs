using Npgsql;
using ShoeStore.Logic;

namespace ShoeStore.Data;

public record Item(int Id, string Name);
public record CatalogRow(int VariantId, string Article, string Name, string Brand, string Category, string Color, short? Size, decimal Price, int Stock);
public record CatalogFilter(string? Search, int? Brand, int? Category, decimal? MinPrice, decimal? MaxPrice, string? Sort);
public record ProductRow(int Id, string Article, string Name, int BrandId, int CategoryId, decimal Price, bool Active);
public record VariantRow(int Id, string Color, short? Size, int Stock);
public record OrderRow(int Id, DateOnly Date, string Customer, string Address, string Payment, string Status, decimal Total);
public record OrderLine(int VariantId, string Name, string Color, short? Size, int Quantity, decimal Price);

public class BusinessException(string message) : Exception(message);

public class Store(Db db)
{
    public static readonly Dictionary<string, string> Sorts = new()
    {
        ["name"] = "p.name, v.size",
        ["price_asc"] = "p.price, p.name",
        ["price_desc"] = "p.price DESC, p.name"
    };

    public UserAccount? FindUser(string login) => db.Query(
        "SELECT id, login, password_hash, role, customer_id FROM users WHERE lower(login) = lower($1)",
        r => new UserAccount(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.IsDBNull(4) ? null : r.GetInt32(4)),
        login).FirstOrDefault();

    public void Register(string login, string passwordHash, string fullName, string phone)
    {
        using var con = db.Open();
        using var tx = con.BeginTransaction();
        var customerId = Insert(con, "INSERT INTO customers (full_name) VALUES ($1) RETURNING id", fullName);
        Insert(con, "INSERT INTO customer_phones (customer_id, phone) VALUES ($1, $2) RETURNING id", customerId, phone);
        Insert(con, "INSERT INTO users (login, password_hash, role, customer_id) VALUES ($1, $2, 'customer', $3) RETURNING id",
            login, passwordHash, customerId);
        tx.Commit();
    }

    public List<Item> Lookup(string table)
    {
        if (table is not ("brands" or "categories" or "colors" or "payment_methods" or "order_statuses"))
            throw new ArgumentException("Неизвестный справочник");
        return db.Query($"SELECT id, name FROM {table} ORDER BY id", r => new Item(r.GetInt32(0), r.GetString(1)));
    }

    public List<CatalogRow> Catalog(CatalogFilter f)
    {
        var where = new List<string> { "p.is_active" };
        var args = new List<object?>();
        void Add(string condition, object value)
        {
            args.Add(value);
            where.Add(condition.Replace("?", "$" + args.Count));
        }
        if (!string.IsNullOrWhiteSpace(f.Search)) Add("(p.name ILIKE ? OR p.article ILIKE ?)", "%" + f.Search.Trim() + "%");
        if (f.Brand is > 0) Add("p.brand_id = ?", f.Brand.Value);
        if (f.Category is > 0) Add("p.category_id = ?", f.Category.Value);
        if (f.MinPrice is not null) Add("p.price >= ?", f.MinPrice.Value);
        if (f.MaxPrice is not null) Add("p.price <= ?", f.MaxPrice.Value);
        var order = Sorts.GetValueOrDefault(f.Sort ?? "name", Sorts["name"]);

        return db.Query($"""
            SELECT v.id, p.article, p.name, b.name, c.name, col.name, v.size, p.price, v.stock
            FROM product_variants v
            JOIN products p ON p.id = v.product_id
            JOIN brands b ON b.id = p.brand_id
            JOIN categories c ON c.id = p.category_id
            JOIN colors col ON col.id = v.color_id
            WHERE {string.Join(" AND ", where)}
            ORDER BY {order}, v.id
            """,
            r => new CatalogRow(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5),
                r.IsDBNull(6) ? null : r.GetInt16(6), r.GetDecimal(7), r.GetInt32(8)),
            args.ToArray());
    }

    public int? Stock(int variantId) => (int?)db.Scalar(
        "SELECT v.stock FROM product_variants v JOIN products p ON p.id = v.product_id WHERE v.id = $1 AND p.is_active", variantId);

    public List<ProductRow> Products() => db.Query(
        "SELECT id, article, name, brand_id, category_id, price, is_active FROM products ORDER BY id",
        r => new ProductRow(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetInt32(4), r.GetDecimal(5), r.GetBoolean(6)));

    public void UpdateProduct(int id, ProductInput p)
    {
        var rows = db.Execute("UPDATE products SET article = $1, name = $2, brand_id = $3, category_id = $4, price = $5 WHERE id = $6",
            p.Article!.Trim(), p.Name!.Trim(), p.BrandId, p.CategoryId, p.Price, id);
        if (rows == 0) throw new BusinessException("Товар не найден");
    }

    public int AddProduct(ProductInput p) => (int)db.Scalar(
        "INSERT INTO products (article, name, brand_id, category_id, price) VALUES ($1, $2, $3, $4, $5) RETURNING id",
        p.Article!.Trim(), p.Name!.Trim(), p.BrandId, p.CategoryId, p.Price)!;

    public void SetActive(int id, bool active) => db.Execute("UPDATE products SET is_active = $1 WHERE id = $2", active, id);

    public List<VariantRow> Variants(int productId) => db.Query(
        "SELECT v.id, c.name, v.size, v.stock FROM product_variants v JOIN colors c ON c.id = v.color_id WHERE v.product_id = $1 ORDER BY v.id",
        r => new VariantRow(r.GetInt32(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetInt16(2), r.GetInt32(3)), productId);

    public void SaveVariant(int productId, int colorId, short? size, int stock)
    {
        if (stock < 0) throw new BusinessException("Остаток не может быть отрицательным");
        if (size is < 15 or > 50) throw new BusinessException("Размер должен быть от 15 до 50");
        db.Execute("""
            INSERT INTO product_variants (product_id, color_id, size, stock) VALUES ($1, $2, $3, $4)
            ON CONFLICT (product_id, color_id, size) DO UPDATE SET stock = excluded.stock
            """, productId, colorId, size, stock);
    }

    private const string OrderSelect = """
        SELECT o.id, o.order_date, c.full_name, a.address, pm.name, s.name, coalesce(sum(i.quantity * i.unit_price), 0)
        FROM orders o
        JOIN addresses a ON a.id = o.address_id
        JOIN customers c ON c.id = a.customer_id
        JOIN payment_methods pm ON pm.id = o.payment_method_id
        JOIN order_statuses s ON s.id = o.status_id
        LEFT JOIN order_items i ON i.order_id = o.id
        """;

    public List<OrderRow> Orders(int? customerId = null) => db.Query(
        OrderSelect + " WHERE $1::int IS NULL OR c.id = $1 GROUP BY o.id, c.full_name, a.address, pm.name, s.name ORDER BY o.id DESC",
        r => new OrderRow(r.GetInt32(0), r.GetFieldValue<DateOnly>(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5), r.GetDecimal(6)),
        customerId);

    public List<OrderLine> Lines(int orderId) => db.Query("""
        SELECT v.id, p.name, c.name, v.size, i.quantity, i.unit_price
        FROM order_items i
        JOIN product_variants v ON v.id = i.variant_id
        JOIN products p ON p.id = v.product_id
        JOIN colors c ON c.id = v.color_id
        WHERE i.order_id = $1 ORDER BY v.id
        """,
        r => new OrderLine(r.GetInt32(0), r.GetString(1), r.GetString(2), r.IsDBNull(3) ? null : r.GetInt16(3), r.GetInt32(4), r.GetDecimal(5)),
        orderId);

    public int Checkout(int customerId, string address, int paymentId, IDictionary<int, int> cart)
    {
        if (cart.Count == 0) throw new BusinessException("Корзина пуста");
        if (string.IsNullOrWhiteSpace(address) || address.Trim().Length > 200)
            throw new BusinessException("Укажите адрес доставки (до 200 символов)");

        using var con = db.Open();
        using var tx = con.BeginTransaction();
        var addressId = Insert(con,
            "INSERT INTO addresses (customer_id, address) VALUES ($1, $2) ON CONFLICT (customer_id, address) DO UPDATE SET address = excluded.address RETURNING id",
            customerId, address.Trim());
        var orderId = Insert(con,
            "INSERT INTO orders (order_date, address_id, payment_method_id, status_id) VALUES (current_date, $1, $2, (SELECT id FROM order_statuses WHERE name = 'Новый')) RETURNING id",
            addressId, paymentId);
        foreach (var (variantId, quantity) in cart.OrderBy(x => x.Key))
        {
            var taken = Run(con, "UPDATE product_variants SET stock = stock - $1 WHERE id = $2 AND stock >= $1", quantity, variantId);
            if (taken == 0) throw new BusinessException("Пока вы оформляли заказ, товар закончился. Проверьте корзину");
            Run(con, """
                INSERT INTO order_items (order_id, variant_id, quantity, unit_price)
                SELECT $1, v.id, $3, p.price FROM product_variants v JOIN products p ON p.id = v.product_id WHERE v.id = $2
                """, orderId, variantId, quantity);
        }
        tx.Commit();
        return orderId;
    }

    public void SetStatus(int orderId, int statusId)
    {
        using var con = db.Open();
        using var tx = con.BeginTransaction();
        var current = Text(con, "SELECT s.name FROM orders o JOIN order_statuses s ON s.id = o.status_id WHERE o.id = $1 FOR UPDATE OF o", orderId)
            ?? throw new BusinessException("Заказ не найден");
        var next = Text(con, "SELECT name FROM order_statuses WHERE id = $1", statusId)
            ?? throw new BusinessException("Неизвестный статус");
        if (current == "Отменён") throw new BusinessException("Отменённый заказ изменить нельзя");
        if (next == "Отменён")
            Run(con, "UPDATE product_variants v SET stock = v.stock + i.quantity FROM order_items i WHERE i.variant_id = v.id AND i.order_id = $1", orderId);
        Run(con, "UPDATE orders SET status_id = $1 WHERE id = $2", statusId, orderId);
        tx.Commit();
    }

    public void SetQuantity(int orderId, int variantId, int quantity)
    {
        if (quantity <= 0) throw new BusinessException("Количество должно быть больше нуля");
        using var con = db.Open();
        using var tx = con.BeginTransaction();
        var status = Text(con, "SELECT s.name FROM orders o JOIN order_statuses s ON s.id = o.status_id WHERE o.id = $1 FOR UPDATE OF o", orderId);
        if (status is not ("Новый" or "Оплачен" or "В обработке"))
            throw new BusinessException("Состав этого заказа уже нельзя изменить");
        var old = Value(con, "SELECT quantity FROM order_items WHERE order_id = $1 AND variant_id = $2", orderId, variantId)
            ?? throw new BusinessException("Позиция не найдена");
        var changed = Run(con, "UPDATE product_variants SET stock = stock - $1 WHERE id = $2 AND stock >= $1", quantity - old, variantId);
        if (changed == 0) throw new BusinessException("Недостаточно товара на складе");
        Run(con, "UPDATE order_items SET quantity = $1 WHERE order_id = $2 AND variant_id = $3", quantity, orderId, variantId);
        tx.Commit();
    }

    private static NpgsqlCommand Cmd(NpgsqlConnection con, string sql, object[] args)
    {
        var cmd = new NpgsqlCommand(sql, con);
        foreach (var a in args) cmd.Parameters.Add(new NpgsqlParameter { Value = a });
        return cmd;
    }

    private static int Run(NpgsqlConnection con, string sql, params object[] args)
    {
        using var cmd = Cmd(con, sql, args);
        return cmd.ExecuteNonQuery();
    }

    private static int? Value(NpgsqlConnection con, string sql, params object[] args)
    {
        using var cmd = Cmd(con, sql, args);
        return (int?)cmd.ExecuteScalar();
    }

    private static int Insert(NpgsqlConnection con, string sql, params object[] args) => Value(con, sql, args)!.Value;

    private static string? Text(NpgsqlConnection con, string sql, params object[] args)
    {
        using var cmd = Cmd(con, sql, args);
        return cmd.ExecuteScalar() as string;
    }
}
