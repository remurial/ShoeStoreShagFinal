namespace ShoeStore.Logic;

public record ProductInput(string? Article, string? Name, int BrandId, int CategoryId, decimal Price);

public static class ProductLogic
{
    public static List<string> Validate(ProductInput p)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(p.Article) || p.Article.Trim().Length > 20)
            errors.Add("Артикул обязателен и не длиннее 20 символов");
        if (string.IsNullOrWhiteSpace(p.Name) || p.Name.Trim().Length > 100)
            errors.Add("Название обязательно и не длиннее 100 символов");
        if (p.BrandId <= 0) errors.Add("Выберите бренд");
        if (p.CategoryId <= 0) errors.Add("Выберите категорию");
        if (p.Price <= 0 || p.Price > 1_000_000)
            errors.Add("Цена должна быть больше 0 и не больше 1 000 000");
        return errors;
    }
}
