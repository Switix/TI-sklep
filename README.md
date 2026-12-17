# TI-Sklep — Sklep internetowy z grami planszowymi

Aplikacja sklepu internetowego zrealizowana w oparciu o **.NET 10**, **gRPC / gRPC-Web**, **Keycloak (OIDC/PKCE)**, **PostgreSQL** oraz frontend **Vue 3 + Vuetify 3** hostowany bezpośrednio przez ASP.NET Core.

---

## Architektura i stos technologiczny

- **`TISklep.Service` (.NET 10, gRPC + gRPC-Web, EF Core, PostgreSQL)**
  - Katalog gier planszowych i kategorii produktów (automatyczne migracje i dane startowe EF Core).
  - Obsługa składania zamówień z kontrolą i aktualizacją stanów magazynowych oraz historii zamówień klienta.
  - Autoryzacja JWT z serwera **Keycloak** (`scope: TI-sklep:api` oraz mapowanie ról z `realm_access.roles` dla polityki `AdminOnly`).
  - Integracja z **Keycloak Admin REST API** umożliwiająca zmianę hasła (po weryfikacji obecnego hasła) oraz synchronizację danych profilu z poziomu panelu w aplikacji.
- **`TISklep.Client` (.NET 10 + Vue 3 + Vuetify 3 + Pinia + TypeScript)**
  - Hostuje wygenerowany produkcyjny build SPA z katalogu `wwwroot` (z fallbackiem routingu `index.html`).
  - Realizuje **serwerowy mechanizm koszyka w sesji ASP.NET Core** (`HttpContext.Session`, ciasteczko `.TISklep.Session`) pod endpointami `/api/cart`.
  - Frontend Vue 3 komunikuje się bezpośrednio z `TISklep.Service` przez protokół **gRPC-Web** (`@connectrpc/connect-web` + kod generowany z `protos/catalog.proto`).

---

## Zrealizowane funkcjonalności

1. **Menu i katalog produktów** — przeglądanie gier planszowych z podziałem na kategorie, wyszukiwarką, sortowaniem, filtrem dostępności i oknem szczegółów produktu.
2. **Koszyk zakupowy z sesją** — dodawanie i usuwanie produktów, zmiana ilości z kontrolą limitu magazynowego, zachowanie stanu w sesji serwerowej po odświeżeniu przeglądarki.
3. **Uwierzytelnianie użytkowników (Keycloak)** — logowanie i samodzielna rejestracja nowych kont w standardzie OpenID Connect (Authorization Code + PKCE `S256`) z automatycznym odświeżaniem tokenów JWT.
4. **Składanie zamówień i historia zakupów** — formularz dostawy (podpowiadany z profilu), finalizacja zamówienia po gRPC-Web oraz lista złożonych zamówień z wyszczególnieniem pozycji.
5. **Panel użytkownika** — edycja danych osobowych i domyślnego adresu dostawy oraz bezpieczna zmiana hasła konta.
6. **Panel administratora** — dodawanie, edycja i usuwanie gier planszowych, szybkie uzupełnianie stanów magazynowych oraz tworzenie nowych kategorii (dla użytkowników z rolą `Administrator`).

---

## Konta testowe (Keycloak — realm `TI-sklep`)

| Rola | Login | Hasło | Uprawnienia |
| :--- | :--- | :--- | :--- |
| **Klient** | `klient` | `klient123` | Zakupy, koszyk, historia zamówień, edycja profilu i zmiana hasła |
| **Administrator** | `admin` | `admin123` | Wszystkie funkcje klienta + **Panel administratora** (`/admin`) |
| *Konsola Keycloak* | `admin` | `admin` | Panel administracyjny Keycloak (`http://localhost:8080`) |

> Możliwa jest również rejestracja dowolnego nowego konta przyciskiem **Rejestracja** w górnym pasku sklepu.

---

## Uruchomienie projektu

### Wariant 1: Pełne uruchomienie przez Docker Compose (zalecane)

W katalogu `TISklep` uruchom:

```powershell
cd TISklep
docker compose up --build
```

> **Wskazówka:** Jeśli uruchamiałeś wcześniej starszą wersję bazy bez zaktualizowanego pliku `TI-sklep-realm.json`, wyczyść najpierw wolumen bazy komendą `docker compose down -v`, aby Keycloak zaimportował aktualny realm z kontami testowymi.

Po starcie kontenerów usługi będą dostępne pod adresami:
- **Sklep internetowy (`TISklep.Client` + Vue/Vuetify):** http://localhost:5000
- **Serwis gRPC / gRPC-Web (`TISklep.Service`):** http://localhost:5051
- **Keycloak (`TI-sklep`):** http://localhost:8080

---

### Wariant 2: Uruchomienie lokalne (Rider / .NET CLI)

1. Uruchom bazę PostgreSQL oraz serwer Keycloak w Dockerze:
   ```powershell
   cd TISklep
   docker compose up -d postgres keycloak
   ```
2. Zbuduj i uruchom serwis backendowy `TISklep.Service` (`http://localhost:5051`):
   ```powershell
   dotnet run --project TISklep/TISklep.Service
   ```
3. Uruchom host aplikacji webowej `TISklep.Client` (`http://localhost:5000` — podczas `dotnet build` automatycznie wykona się build aplikacji Vue + Vuetify do `wwwroot`):
   ```powershell
   dotnet run --project TISklep/TISklep.Client
   ```
