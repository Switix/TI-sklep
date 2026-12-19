using System.Text.Json;
using TISklep.Client.Models;

namespace TISklep.Client.Endpoints;

public static class CartEndpoints
{
    private const string SessionCartKey = "ShoppingCart";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static RouteGroupBuilder MapCartEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cart");

        group.MapGet("/", (HttpContext httpContext) =>
        {
            var items = LoadCart(httpContext.Session);
            return Results.Ok(CartResponse.FromItems(items));
        });

        group.MapPost("/items", (AddCartItemRequest request, HttpContext httpContext) =>
        {
            if (request.BoardGameId <= 0)
            {
                return Results.BadRequest(new { message = "Nieprawidłowy identyfikator produktu." });
            }

            if (request.Quantity <= 0)
            {
                return Results.BadRequest(new { message = "Ilość musi być większa od zera." });
            }

            var items = LoadCart(httpContext.Session);
            var existing = items.FirstOrDefault(i => i.BoardGameId == request.BoardGameId);

            if (existing is not null)
            {
                existing.Quantity += request.Quantity;
            }
            else
            {
                items.Add(new CartSessionItem
                {
                    BoardGameId = request.BoardGameId,
                    Quantity = request.Quantity
                });
            }

            SaveCart(httpContext.Session, items);
            return Results.Ok(CartResponse.FromItems(items));
        });

        group.MapPut("/items/{boardGameId:int}", (int boardGameId, UpdateCartItemQuantityRequest request, HttpContext httpContext) =>
        {
            var items = LoadCart(httpContext.Session);
            var existing = items.FirstOrDefault(i => i.BoardGameId == boardGameId);

            if (existing is null)
            {
                return Results.NotFound(new { message = "Nie znaleziono produktu w koszyku." });
            }

            if (request.Quantity <= 0)
            {
                items.Remove(existing);
            }
            else
            {
                existing.Quantity = request.Quantity;
            }

            SaveCart(httpContext.Session, items);
            return Results.Ok(CartResponse.FromItems(items));
        });

        group.MapDelete("/items/{boardGameId:int}", (int boardGameId, HttpContext httpContext) =>
        {
            var items = LoadCart(httpContext.Session);
            items.RemoveAll(i => i.BoardGameId == boardGameId);
            SaveCart(httpContext.Session, items);
            return Results.Ok(CartResponse.FromItems(items));
        });

        group.MapDelete("/", (HttpContext httpContext) =>
        {
            httpContext.Session.Remove(SessionCartKey);
            return Results.Ok(CartResponse.FromItems([]));
        });

        return group;
    }

    private static List<CartSessionItem> LoadCart(ISession session)
    {
        var json = session.GetString(SessionCartKey);
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<CartSessionItem>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static void SaveCart(ISession session, List<CartSessionItem> items)
    {
        var json = JsonSerializer.Serialize(items, JsonOptions);
        session.SetString(SessionCartKey, json);
    }
}
