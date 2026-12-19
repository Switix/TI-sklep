namespace TISklep.Client.Models;

public sealed class CartSessionItem
{
    public int BoardGameId { get; set; }
    public int Quantity { get; set; }
}

public sealed record CartResponse(
    IReadOnlyList<CartSessionItem> Items,
    int TotalQuantity)
{
    public static CartResponse FromItems(IReadOnlyList<CartSessionItem> items) => new(
        items,
        items.Sum(i => i.Quantity));
}

public sealed record AddCartItemRequest(
    int BoardGameId,
    int Quantity = 1);

public sealed record UpdateCartItemQuantityRequest(
    int Quantity);

public sealed record FrontendConfigResponse(
    string GrpcServiceUrl,
    KeycloakFrontendConfig Keycloak);

public sealed record KeycloakFrontendConfig(
    string Url,
    string Realm,
    string ClientId);
