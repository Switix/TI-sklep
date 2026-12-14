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

            if (request.UnitPrice < 0)
            {
                return Results.BadRequest(new { message = "Cena produktu nie może być ujemna." });
            }

            if (string.IsNullOrWhiteSpace(request.Title))
            {
                return Results.BadRequest(new { message = "Nazwa produktu jest wymagana." });
            }

            var items = LoadCart(httpContext.Session);
            var existing = items.FirstOrDefault(i => i.BoardGameId == request.BoardGameId);

            if (existing is not null)
            {
                var maxStock = request.MaxStock > 0 ? request.MaxStock : existing.MaxStock;
                var targetQuantity = existing.Quantity + request.Quantity;

                if (maxStock > 0 && targetQuantity > maxStock)
                {
                    return Results.BadRequest(new
                    {
                        message = $"Osiągnięto limit dostępności w magazynie ({maxStock} szt.)."
                    });
                }

                existing.Quantity = targetQuantity;
                existing.Title = request.Title.Trim();
                existing.Category = request.Category?.Trim() ?? existing.Category;
                existing.UnitPrice = Math.Round(request.UnitPrice, 2);
                existing.MaxStock = maxStock;
                if (request.ImageUrl is not null)
                {
                    existing.ImageUrl = request.ImageUrl.Trim();
                }
            }
            else
            {
                if (request.MaxStock > 0 && request.Quantity > request.MaxStock)
                {
                    return Results.BadRequest(new
                    {
                        message = $"Dostępne w magazynie maksymalnie {request.MaxStock} szt."
                    });
                }

                items.Add(new CartItem
                {
                    BoardGameId = request.BoardGameId,
                    Title = request.Title.Trim(),
                    Category = request.Category?.Trim() ?? string.Empty,
                    UnitPrice = Math.Round(request.UnitPrice, 2),
                    Quantity = request.Quantity,
                    MaxStock = Math.Max(0, request.MaxStock),
                    ImageUrl = request.ImageUrl?.Trim() ?? string.Empty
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
                SaveCart(httpContext.Session, items);
                return Results.Ok(CartResponse.FromItems(items));
            }

            var maxStock = request.MaxStock > 0 ? request.MaxStock : existing.MaxStock;
            if (maxStock > 0 && request.Quantity > maxStock)
            {
                return Results.BadRequest(new
                {
                    message = $"Dostępne w magazynie maksymalnie {maxStock} szt."
                });
            }

            existing.Quantity = request.Quantity;
            if (request.MaxStock > 0)
            {
                existing.MaxStock = request.MaxStock;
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

    private static List<CartItem> LoadCart(ISession session)
    {
        var json = session.GetString(SessionCartKey);
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<CartItem>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static void SaveCart(ISession session, List<CartItem> items)
    {
        var json = JsonSerializer.Serialize(items, JsonOptions);
        session.SetString(SessionCartKey, json);
    }
}
