namespace Mms.Api.Domain;

public sealed class SparePart
{
    public const int MaximumNameLength = 150;
    public const int MaximumDescriptionLength = 2000;

    private SparePart() { }

    public int SparePartId { get; private set; }
    public int Version { get; private set; } = 1;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int StockQuantity { get; private set; }

    public static SparePart Create(string name, string? description, decimal unitPrice, int stockQuantity)
    {
        var part = new SparePart();
        part.Set(name, description, unitPrice, stockQuantity);
        return part;
    }

    public bool Update(int expectedVersion, string name, string? description, decimal unitPrice, int stockQuantity)
    {
        if (Version != expectedVersion)
            throw new InvalidOperationException("The spare part changed.");
        var normalizedName = VisibleText.Require(name, MaximumNameLength);
        var normalizedDescription = VisibleText.Optional(description, MaximumDescriptionLength, multiline: true);
        ValidatePrice(unitPrice);
        if (stockQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(stockQuantity));
        if (Name == normalizedName && Description == normalizedDescription && UnitPrice == unitPrice
            && StockQuantity == stockQuantity)
            return false;
        Name = normalizedName;
        Description = normalizedDescription;
        UnitPrice = unitPrice;
        StockQuantity = stockQuantity;
        Version++;
        return true;
    }

    internal void Deduct(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        if (StockQuantity < quantity)
            throw new InvalidOperationException("There is not enough stock.");
        StockQuantity -= quantity;
        Version++;
    }

    public static bool IsValidPrice(decimal price) => WorkOrder.IsValidCost(price);

    private void Set(string name, string? description, decimal unitPrice, int stockQuantity)
    {
        Name = VisibleText.Require(name, MaximumNameLength);
        Description = VisibleText.Optional(description, MaximumDescriptionLength, multiline: true);
        ValidatePrice(unitPrice);
        if (stockQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(stockQuantity));
        UnitPrice = unitPrice;
        StockQuantity = stockQuantity;
    }

    private static void ValidatePrice(decimal price)
    {
        if (!IsValidPrice(price))
            throw new ArgumentOutOfRangeException(nameof(price));
    }
}
