# Etapa 1: Compilacion
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ["PersonajesApi.csproj", "./"]

RUN dotnet restore "PersonajesApi.csproj"

COPY . .

RUN dotnet publish "PersonajesApi.csproj" -c Release -o /app/publish /p:UseAppHost=false


# Etapa 2: Ejecucion
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

RUN mkdir -p /app/logs

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "PersonajesApi.dll"]
