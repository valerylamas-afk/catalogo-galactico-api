# Etapa 1: Compilacion
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY PersonajesApi.csproj ./

RUN dotnet restore

COPY . .

RUN dotnet publish -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Etapa 2: Ejecucion
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

RUN mkdir -p /app/logs && chown $APP_UID /app/logs

COPY --from=build /app/publish .

USER $APP_UID

HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=3 \
  CMD bash -c 'exec 3<>/dev/tcp/127.0.0.1/8080 && printf "GET /health HTTP/1.0\r\nHost: localhost\r\n\r\n" >&3 && grep -q Healthy <&3'

ENTRYPOINT ["dotnet", "PersonajesApi.dll"]
