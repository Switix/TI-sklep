using System.Security.Claims;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using TISklep.Service.Model;

namespace TISklep.Service.Application;

public class BoardGamesContext(DbContextOptions<BoardGamesContext> options) : DbContext(options)
{
    public DbSet<BoardGame> BoardGames { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.Description)
                .HasMaxLength(500);
        });

        modelBuilder.Entity<BoardGame>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Title)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(e => e.Description)
                .HasMaxLength(1000);

            entity.Property(e => e.Price)
                .IsRequired()
                .HasPrecision(18, 2);

            entity.Property(e => e.Stock)
                .IsRequired();

            entity.Property(e => e.ImageUrl)
                .HasMaxLength(500);

            entity.HasOne(e => e.Category)
                .WithMany(c => c.BoardGames)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.KeycloakId)
                .IsUnique();

            entity.Property(e => e.KeycloakId)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.Username)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.Email)
                .HasMaxLength(200);

            entity.Property(e => e.FirstName)
                .HasMaxLength(100);

            entity.Property(e => e.LastName)
                .HasMaxLength(100);

            entity.Property(e => e.Phone)
                .HasMaxLength(30);

            entity.Property(e => e.Street)
                .HasMaxLength(200);

            entity.Property(e => e.City)
                .HasMaxLength(100);

            entity.Property(e => e.PostalCode)
                .HasMaxLength(20);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.TotalPrice)
                .IsRequired()
                .HasPrecision(18, 2);

            entity.Property(e => e.ShippingSummary)
                .HasMaxLength(500);

            entity.HasOne(e => e.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.UnitPrice)
                .IsRequired()
                .HasPrecision(18, 2);

            entity.HasOne(e => e.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(e => e.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.BoardGame)
                .WithMany()
                .HasForeignKey(e => e.BoardGameId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Strategiczne", Description = "Gry wymagające planowania i taktyki." },
            new Category { Id = 2, Name = "Familijne", Description = "Idealne do gry z rodziną i dziećmi." },
            new Category { Id = 3, Name = "Imprezowe", Description = "Szybkie, proste zasady, dużo śmiechu." },
            new Category { Id = 4, Name = "Kooperacyjne", Description = "Wspólna walka drużyny przeciwko mechanice gry." }
        );

        modelBuilder.Entity<BoardGame>().HasData(
            new BoardGame
            {
                Id = 1, CategoryId = 1, Title = "Terraformacja Marsa", Price = 199.99m, Stock = 10,
                Description = "Zmień Czerwoną Planetę w raj, rozwijając korporację i projekty planetarne."
            },
            new BoardGame
            {
                Id = 2, CategoryId = 1, Title = "Scythe", Price = 319.00m, Stock = 5,
                Description = "Zarządzaj frakcją i potężnymi mechami w alternatywnej Europie lat 20."
            },
            new BoardGame
            {
                Id = 3, CategoryId = 2, Title = "Wsiąść do Pociągu: Europa", Price = 169.50m, Stock = 15,
                Description = "Buduj trasy kolejowe łączące wielkie metropolie całej Europy."
            },
            new BoardGame
            {
                Id = 4, CategoryId = 2, Title = "Catan", Price = 149.00m, Stock = 12,
                Description = "Handluj surowcami, buduj drogi oraz osady na wyspie Catan."
            },
            new BoardGame
            {
                Id = 5, CategoryId = 3, Title = "Tajniacy", Price = 69.99m, Stock = 20,
                Description = "Odgadnij tożsamość swoich agentów na podstawie jednowyrazowych skojarzeń."
            },
            new BoardGame
            {
                Id = 6, CategoryId = 1, Title = "7 Cudów Świata", Price = 179.90m, Stock = 8,
                Description = "Poprowadź starożytną cywilizację przez trzy ery rozwoju i wznieś cud architektury."
            },
            new BoardGame
            {
                Id = 7, CategoryId = 2, Title = "Dixit", Price = 129.00m, Stock = 14,
                Description = "Kreatywna gra skojarzeń z pięknie ilustrowanymi, surrealistycznymi kartami."
            },
            new BoardGame
            {
                Id = 8, CategoryId = 3, Title = "Eksplodujące Kotki", Price = 79.90m, Stock = 18,
                Description = "Dynamiczna karciana wersja rosyjskiej ruletki pełna humoru i negatywnej interakcji."
            },
            new BoardGame
            {
                Id = 9, CategoryId = 4, Title = "Pandemic", Price = 159.00m, Stock = 9,
                Description = "Połączcie siły jako zespół specjalistów, by powstrzymać cztery globalne epidemie."
            }
        );
    }

    public async Task<User> GetOrCreateUserAsync(ClaimsPrincipal principal)
    {
        var keycloakId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? principal.FindFirstValue("sub")
                         ?? throw new RpcException(new Status(StatusCode.Unauthenticated, "Brak identyfikatora sub w tokenie."));

        var username = principal.FindFirstValue("preferred_username")
                       ?? principal.Identity?.Name
                       ?? "Gracz";

        var email = principal.FindFirstValue(ClaimTypes.Email)
                    ?? principal.FindFirstValue("email")
                    ?? string.Empty;

        var firstName = principal.FindFirstValue(ClaimTypes.GivenName)
                        ?? principal.FindFirstValue("given_name")
                        ?? string.Empty;

        var lastName = principal.FindFirstValue(ClaimTypes.Surname)
                       ?? principal.FindFirstValue("family_name")
                       ?? string.Empty;

        var user = await Users.FirstOrDefaultAsync(u => u.KeycloakId == keycloakId);
        if (user is not null)
        {
            var changed = false;
            if (string.IsNullOrWhiteSpace(user.Email) && !string.IsNullOrWhiteSpace(email))
            {
                user.Email = email;
                changed = true;
            }
            if (string.IsNullOrWhiteSpace(user.FirstName) && !string.IsNullOrWhiteSpace(firstName))
            {
                user.FirstName = firstName;
                changed = true;
            }
            if (string.IsNullOrWhiteSpace(user.LastName) && !string.IsNullOrWhiteSpace(lastName))
            {
                user.LastName = lastName;
                changed = true;
            }
            if (changed)
            {
                await SaveChangesAsync();
            }

            return user;
        }

        user = new User
        {
            KeycloakId = keycloakId,
            Username = username,
            Email = email,
            FirstName = firstName,
            LastName = lastName
        };

        Users.Add(user);
        await SaveChangesAsync();
        return user;
    }
}
