using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TISklep.Service.Migrations
{
    /// <inheritdoc />
    public partial class AddUserProfileOrdersAndCatalogAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "Users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FirstName",
                table: "Users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "LastName",
                table: "Users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "Users",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                table: "Users",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Street",
                table: "Users",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ShippingSummary",
                table: "Orders",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "BoardGames",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "ImageUrl" },
                values: new object[] { "Zmień Czerwoną Planetę w raj, rozwijając korporację i projekty planetarne.", "" });

            migrationBuilder.UpdateData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "ImageUrl" },
                values: new object[] { "Zarządzaj frakcją i potężnymi mechami w alternatywnej Europie lat 20.", "" });

            migrationBuilder.UpdateData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Description", "ImageUrl" },
                values: new object[] { "Buduj trasy kolejowe łączące wielkie metropolie całej Europy.", "" });

            migrationBuilder.UpdateData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Description", "ImageUrl" },
                values: new object[] { "Handluj surowcami, buduj drogi oraz osady na wyspie Catan.", "" });

            migrationBuilder.UpdateData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Description", "ImageUrl" },
                values: new object[] { "Odgadnij tożsamość swoich agentów na podstawie jednowyrazowych skojarzeń.", "" });

            migrationBuilder.InsertData(
                table: "BoardGames",
                columns: new[] { "Id", "CategoryId", "Description", "ImageUrl", "Price", "Stock", "Title" },
                values: new object[,]
                {
                    { 6, 1, "Poprowadź starożytną cywilizację przez trzy ery rozwoju i wznieś cud architektury.", "", 179.90m, 8, "7 Cudów Świata" },
                    { 7, 2, "Kreatywna gra skojarzeń z pięknie ilustrowanymi, surrealistycznymi kartami.", "", 129.00m, 14, "Dixit" },
                    { 8, 3, "Dynamiczna karciana wersja rosyjskiej ruletki pełna humoru i negatywnej interakcji.", "", 79.90m, 18, "Eksplodujące Kotki" }
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Description", "Name" },
                values: new object[] { 4, "Wspólna walka drużyny przeciwko mechanice gry.", "Kooperacyjne" });

            migrationBuilder.InsertData(
                table: "BoardGames",
                columns: new[] { "Id", "CategoryId", "Description", "ImageUrl", "Price", "Stock", "Title" },
                values: new object[] { 9, 4, "Połączcie siły jako zespół specjalistów, by powstrzymać cztery globalne epidemie.", "", 159.00m, 9, "Pandemic" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DropColumn(
                name: "City",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "FirstName",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LastName",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "PostalCode",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Street",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ShippingSummary",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "BoardGames");

            migrationBuilder.UpdateData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 1,
                column: "Description",
                value: "Zmień Czerwoną Planetę w raj.");

            migrationBuilder.UpdateData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 2,
                column: "Description",
                value: "Zarządzaj frakcją w alternatywnej Europie lat 20.");

            migrationBuilder.UpdateData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 3,
                column: "Description",
                value: "Buduj trasy kolejowe przez całą Europę.");

            migrationBuilder.UpdateData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 4,
                column: "Description",
                value: "Handluj i buduj osady na wyspie Catan.");

            migrationBuilder.UpdateData(
                table: "BoardGames",
                keyColumn: "Id",
                keyValue: 5,
                column: "Description",
                value: "Odgadnij tożsamość swoich agentów na podstawie haseł.");
        }
    }
}
