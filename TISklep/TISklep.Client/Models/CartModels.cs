namespace TISklep.Client.Models;

public sealed class CartItem
{
    public int BoardGameId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int MaxStock { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public decimal LineTotal => UnitPrice * Quantity;
}

public sealed record CartResponse(
    IReadOnlyList<CartItem> Items,
    int TotalQuantity,
    decimal TotalPrice)
{
    public static CartResponse FromItems(IReadOnlyList<CartItem> items) => new(
        items,
        items.Sum(i => i.Quantity),
        items.Sum(i => i.LineTotal));
}

public sealed record AddCartItemRequest(
    int BoardGameId,
    string Title,
    string? Category,
    decimal UnitPrice,
    int Quantity = 1,
    int MaxStock = 0,
    string? ImageUrl = null);

public sealed record UpdateCartItemQuantityRequest(
    int Quantity,
    int MaxStock = 0);

public sealed record FrontendConfigResponse(
    string GrpcServiceUrl,
    KeycloakFrontendConfig Keycloak);

public sealed record KeycloakFrontendConfig(
    string Url,
    string Realm,
    string ClientId);
