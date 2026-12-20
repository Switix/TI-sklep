FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["TISklep.Service/TISklep.Service.csproj", "TISklep.Service/"]
RUN dotnet restore "TISklep.Service/TISklep.Service.csproj"

COPY ["protos/", "protos/"]
COPY ["TISklep.Service/", "TISklep.Service/"]

WORKDIR "/src/TISklep.Service"
RUN dotnet publish "TISklep.Service.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 5051

COPY --from=build /app/publish .
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-5051} exec dotnet TISklep.Service.dll"]
