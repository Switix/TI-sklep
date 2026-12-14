using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TISklep.Service.Grpc;
using TISklep.Service.Model;

namespace TISklep.Service.Application;

[Authorize(Policy = "ApiScope")]
public class CatalogGrpcService(
    BoardGamesContext dbContext,
    IKeycloakAdminService keycloakAdminService,
    ILogger<CatalogGrpcService> logger) : Catalog.CatalogBase
{
    [AllowAnonymous]
    public override async Task<BoardGamesListResponse> GetBoardGames(GetBoardGamesRequest request, ServerCallContext context)
    {
        logger.LogInformation("Pobieranie gier planszowych. Kategoria: {Category}, Sortowanie rosnąco: {SortAsc}",
            request.Category, request.SortByCategoryAsc);

        var query = dbContext.BoardGames
            .AsNoTracking()
            .Include(b => b.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            var normalizedCategory = request.Category.Trim().ToLower();
            query = query.Where(b => b.Category.Name.ToLower() == normalizedCategory);
        }

        query = request.SortByCategoryAsc
            ? query.OrderBy(b => b.Category.Name).ThenBy(b => b.Title)
            : query.OrderByDescending(b => b.Category.Name).ThenBy(b => b.Title);

        var games = await query.ToListAsync(context.CancellationToken);

        var response = new BoardGamesListResponse();
        response.BoardGames.AddRange(games.Select(MapBoardGameDto));
        return response;
    }

    [AllowAnonymous]
    public override async Task<CategoryListResponse> GetCategories(EmptyRequest request, ServerCallContext context)
    {
        var categories = await dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(context.CancellationToken);

        var response = new CategoryListResponse();
        response.Categories.AddRange(categories.Select(c => new CategoryDto
        {
            Id = c.Id,
            Name = c.Name,
            Description = c.Description
        }));

        return response;
    }

    public override async Task<PurchaseResponse> PurchaseBoardGames(PurchaseRequest request, ServerCallContext context)
    {
        if (request.Items.Count == 0)
        {
            return new PurchaseResponse { Success = false, Message = "Koszyk jest pusty." };
        }

        var user = await dbContext.GetOrCreateUserAsync(context.GetHttpContext().User);

        var gameIds = request.Items.Select(i => i.BoardGameId).Distinct().ToList();
        var gamesInDb = await dbContext.BoardGames
            .Where(g => gameIds.Contains(g.Id))
            .ToDictionaryAsync(g => g.Id, context.CancellationToken);

        var shippingSummary = BuildShippingSummary(request, user);

        var order = new Order
        {
            User = user,
            CreatedAt = DateTime.UtcNow,
            ShippingSummary = shippingSummary
        };

        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0)
            {
                return new PurchaseResponse { Success = false, Message = "Ilość musi być większa od zera." };
            }

            if (!gamesInDb.TryGetValue(item.BoardGameId, out var game))
            {
                return new PurchaseResponse { Success = false, Message = $"Nie znaleziono gry o ID {item.BoardGameId}." };
            }

            if (game.Stock < item.Quantity)
            {
                return new PurchaseResponse
                {
                    Success = false,
                    Message = $"Brak wystarczającej ilości gry '{game.Title}'. Dostępne: {game.Stock} szt."
                };
            }

            game.Stock -= item.Quantity;

            order.Items.Add(new OrderItem
            {
                BoardGameId = game.Id,
                Quantity = item.Quantity,
                UnitPrice = game.Price
            });

            order.TotalPrice += game.Price * item.Quantity;
        }

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation("Użytkownik {Username} ({KeycloakId}) złożył zamówienie #{OrderId} na kwotę {Total} zł.",
            user.Username, user.KeycloakId, order.Id, order.TotalPrice);

        return new PurchaseResponse
        {
            Success = true,
            Message = "Zakup zakończony pomyślnie!",
            OrderId = order.Id
        };
    }

    public override async Task<OrderListResponse> GetMyOrders(EmptyRequest request, ServerCallContext context)
    {
        var user = await dbContext.GetOrCreateUserAsync(context.GetHttpContext().User);

        var orders = await dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .ThenInclude(i => i.BoardGame)
            .Where(o => o.UserId == user.Id)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(context.CancellationToken);

        var response = new OrderListResponse();
        foreach (var order in orders)
        {
            var dto = new OrderDto
            {
                Id = order.Id,
                CreatedAt = order.CreatedAt.ToString("O"),
                TotalPrice = (double)order.TotalPrice,
                ShippingSummary = order.ShippingSummary
            };

            dto.Items.AddRange(order.Items.Select(i => new OrderItemDto
            {
                BoardGameId = i.BoardGameId,
                BoardGameTitle = i.BoardGame?.Title ?? $"Gra #{i.BoardGameId}",
                Quantity = i.Quantity,
                UnitPrice = (double)i.UnitPrice,
                LineTotal = (double)(i.UnitPrice * i.Quantity)
            }));

            response.Orders.Add(dto);
        }

        return response;
    }

    public override async Task<UserProfileDto> GetUserProfile(EmptyRequest request, ServerCallContext context)
    {
        var user = await dbContext.GetOrCreateUserAsync(context.GetHttpContext().User);

        return new UserProfileDto
        {
            Username = user.Username,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Phone = user.Phone,
            Street = user.Street,
            City = user.City,
            PostalCode = user.PostalCode
        };
    }

    public override async Task<OperationStatusResponse> UpdateUserProfile(
        UpdateUserProfileRequest request,
        ServerCallContext context)
    {
        var user = await dbContext.GetOrCreateUserAsync(context.GetHttpContext().User);

        var email = request.Email.Trim();
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            return new OperationStatusResponse
            {
                Success = false,
                Message = "Podaj prawidłowy adres e-mail."
            };
        }

        var kcSync = await keycloakAdminService.UpdateUserBasicsAsync(
            user.KeycloakId,
            firstName,
            lastName,
            email,
            context.CancellationToken);

        if (!kcSync.Success)
        {
            return new OperationStatusResponse
            {
                Success = false,
                Message = kcSync.Message
            };
        }

        user.Email = email;
        user.FirstName = firstName;
        user.LastName = lastName;
        user.Phone = request.Phone.Trim();
        user.Street = request.Street.Trim();
        user.City = request.City.Trim();
        user.PostalCode = request.PostalCode.Trim();

        await dbContext.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation("Zaktualizowano profil użytkownika {Username} ({KeycloakId}).",
            user.Username, user.KeycloakId);

        return new OperationStatusResponse
        {
            Success = true,
            Message = "Dane profilu oraz adres dostawy zostały zapisane."
        };
    }

    public override async Task<OperationStatusResponse> ChangeUserPassword(
        ChangePasswordRequest request,
        ServerCallContext context)
    {
        var user = await dbContext.GetOrCreateUserAsync(context.GetHttpContext().User);

        var result = await keycloakAdminService.ChangePasswordAsync(
            user.KeycloakId,
            user.Username,
            request.CurrentPassword,
            request.NewPassword,
            context.CancellationToken);

        if (result.Success)
        {
            logger.LogInformation("Użytkownik {Username} ({KeycloakId}) zmienił hasło.",
                user.Username, user.KeycloakId);
        }

        return new OperationStatusResponse
        {
            Success = result.Success,
            Message = result.Message
        };
    }

    [Authorize(Policy = "AdminOnly")]
    public override async Task<SaveBoardGameResponse> SaveBoardGame(
        SaveBoardGameRequest request,
        ServerCallContext context)
    {
        var title = request.Title.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            return new SaveBoardGameResponse { Success = false, Message = "Tytuł gry jest wymagany." };
        }

        if (request.Price < 0)
        {
            return new SaveBoardGameResponse { Success = false, Message = "Cena nie może być ujemna." };
        }

        if (request.Stock < 0)
        {
            return new SaveBoardGameResponse { Success = false, Message = "Stan magazynowy nie może być ujemny." };
        }

        var category = await dbContext.Categories
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId, context.CancellationToken);
        if (category is null)
        {
            return new SaveBoardGameResponse { Success = false, Message = "Wybrana kategoria nie istnieje." };
        }

        BoardGame game;
        if (request.Id <= 0)
        {
            game = new BoardGame();
            dbContext.BoardGames.Add(game);
        }
        else
        {
            var existing = await dbContext.BoardGames
                .FirstOrDefaultAsync(g => g.Id == request.Id, context.CancellationToken);
            if (existing is null)
            {
                return new SaveBoardGameResponse
                {
                    Success = false,
                    Message = $"Nie znaleziono gry o ID {request.Id}."
                };
            }

            game = existing;
        }

        game.Title = title;
        game.Description = request.Description.Trim();
        game.Price = Math.Round((decimal)request.Price, 2);
        game.Stock = request.Stock;
        game.CategoryId = category.Id;
        game.Category = category;
        game.ImageUrl = request.ImageUrl.Trim();

        await dbContext.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation("Zapisano grę planszową #{GameId} '{Title}' (stan: {Stock}, cena: {Price} zł).",
            game.Id, game.Title, game.Stock, game.Price);

        return new SaveBoardGameResponse
        {
            Success = true,
            Message = request.Id <= 0 ? "Dodano nową grę planszową." : "Zaktualizowano dane gry planszowej.",
            BoardGame = MapBoardGameDto(game)
        };
    }

    [Authorize(Policy = "AdminOnly")]
    public override async Task<OperationStatusResponse> DeleteBoardGame(
        DeleteBoardGameRequest request,
        ServerCallContext context)
    {
        var game = await dbContext.BoardGames
            .FirstOrDefaultAsync(g => g.Id == request.Id, context.CancellationToken);
        if (game is null)
        {
            return new OperationStatusResponse
            {
                Success = false,
                Message = $"Nie znaleziono gry o ID {request.Id}."
            };
        }

        var hasOrders = await dbContext.OrderItems
            .AnyAsync(oi => oi.BoardGameId == request.Id, context.CancellationToken);
        if (hasOrders)
        {
            return new OperationStatusResponse
            {
                Success = false,
                Message = "Nie można usunąć gry widniejącej na złożonych zamówieniach. Zmień jej stan magazynowy na 0."
            };
        }

        dbContext.BoardGames.Remove(game);
        await dbContext.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation("Usunięto grę planszową #{GameId} '{Title}'.", game.Id, game.Title);

        return new OperationStatusResponse
        {
            Success = true,
            Message = $"Usunięto grę '{game.Title}'."
        };
    }

    [Authorize(Policy = "AdminOnly")]
    public override async Task<CreateCategoryResponse> CreateCategory(
        CreateCategoryRequest request,
        ServerCallContext context)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return new CreateCategoryResponse { Success = false, Message = "Nazwa kategorii jest wymagana." };
        }

        var exists = await dbContext.Categories
            .AnyAsync(c => c.Name.ToLower() == name.ToLower(), context.CancellationToken);
        if (exists)
        {
            return new CreateCategoryResponse
            {
                Success = false,
                Message = $"Kategoria '{name}' już istnieje."
            };
        }

        var category = new Category
        {
            Name = name,
            Description = request.Description.Trim()
        };

        dbContext.Categories.Add(category);
        await dbContext.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation("Dodano nową kategorię #{CategoryId} '{Name}'.", category.Id, category.Name);

        return new CreateCategoryResponse
        {
            Success = true,
            Message = $"Utworzono kategorię '{category.Name}'.",
            Category = new CategoryDto
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description
            }
        };
    }

    private static BoardGamesDto MapBoardGameDto(BoardGame game) => new()
    {
        Id = game.Id,
        Title = game.Title,
        Category = game.Category.Name,
        CategoryId = game.CategoryId,
        Price = (double)game.Price,
        Description = game.Description,
        Stock = game.Stock,
        ImageUrl = game.ImageUrl
    };

    private static string BuildShippingSummary(PurchaseRequest request, User user)
    {
        var recipient = !string.IsNullOrWhiteSpace(request.RecipientName)
            ? request.RecipientName.Trim()
            : $"{user.FirstName} {user.LastName}".Trim();

        if (string.IsNullOrWhiteSpace(recipient))
        {
            recipient = user.Username;
        }

        var street = !string.IsNullOrWhiteSpace(request.Street) ? request.Street.Trim() : user.Street;
        var postalCode = !string.IsNullOrWhiteSpace(request.PostalCode) ? request.PostalCode.Trim() : user.PostalCode;
        var city = !string.IsNullOrWhiteSpace(request.City) ? request.City.Trim() : user.City;
        var phone = !string.IsNullOrWhiteSpace(request.Phone) ? request.Phone.Trim() : user.Phone;

        var parts = new List<string> { recipient };
        if (!string.IsNullOrWhiteSpace(street))
        {
            parts.Add(street);
        }

        var cityPart = $"{postalCode} {city}".Trim();
        if (!string.IsNullOrWhiteSpace(cityPart))
        {
            parts.Add(cityPart);
        }

        if (!string.IsNullOrWhiteSpace(phone))
        {
            parts.Add($"tel. {phone}");
        }

        return string.Join(", ", parts);
    }
}
