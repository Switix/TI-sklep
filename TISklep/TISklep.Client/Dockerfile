FROM node:22-alpine AS frontend-build
WORKDIR /build/TISklep.Client/ClientApp

COPY ["TISklep.Client/ClientApp/package*.json", "./"]
RUN npm ci

COPY ["protos/", "/build/protos/"]
COPY ["TISklep.Client/ClientApp/", "./"]
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS dotnet-build
WORKDIR /src

COPY ["TISklep.Client/TISklep.Client.csproj", "TISklep.Client/"]
RUN dotnet restore "TISklep.Client/TISklep.Client.csproj"

COPY ["TISklep.Client/", "TISklep.Client/"]
WORKDIR "/src/TISklep.Client"
RUN dotnet publish "TISklep.Client.csproj" -c Release -o /app/publish /p:UseAppHost=false /p:SkipClientBuild=true

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 5000

COPY --from=dotnet-build /app/publish .
COPY --from=frontend-build /build/TISklep.Client/wwwroot ./wwwroot
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-5000} exec dotnet TISklep.Client.dll"]
