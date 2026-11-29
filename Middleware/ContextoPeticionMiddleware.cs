using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Serilog.Context;

namespace PersonajesApi.Middleware;

public class ContextoPeticionMiddleware
{
    private readonly RequestDelegate _siguiente;
    private readonly ILogger<ContextoPeticionMiddleware> _logger;

    public ContextoPeticionMiddleware(
        RequestDelegate siguiente,
        ILogger<ContextoPeticionMiddleware> logger)
    {
        _siguiente = siguiente;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        string cid = Guid.NewGuid().ToString("N")[..8];

        contexto.Response.OnStarting(() =>
        {
            contexto.Response.Headers["X-Correlation-Id"] = cid;
            return Task.CompletedTask;
        });

        string ip = contexto.Connection.RemoteIpAddress?
            .ToString() ?? "desconocido";

        string ua = contexto.Request.Headers.UserAgent.ToString();

        byte[] bytes = SHA256.HashData(
            Encoding.UTF8.GetBytes($"{ip}|{ua}")
        );

        string huella = Convert.ToHexString(bytes)
            [..12].ToLowerInvariant();

        using var propiedadCid = LogContext.PushProperty("Cid", cid);
        using var propiedadIp = LogContext.PushProperty("Ip", ip);
        using var propiedadUa = LogContext.PushProperty("Ua", ua);
        using var propiedadHuella = LogContext.PushProperty("Huella", huella);

        var reloj = Stopwatch.StartNew();

        try
        {
            await _siguiente(contexto);
        }
        finally
        {
            reloj.Stop();

            string usuario = contexto.User
                .FindFirst("sub")?.Value ?? "anonimo";

            var nivel = contexto.Response.StatusCode switch
            {
                >= 500 => LogLevel.Error,
                403 => LogLevel.Warning,
                _ => LogLevel.Information
            };

            _logger.Log(
                nivel,
                "{Metodo} {Ruta} respondio {Estado} en {Duracion} ms (usuario {Usuario})",
                contexto.Request.Method,
                contexto.Request.Path.Value,
                contexto.Response.StatusCode,
                reloj.ElapsedMilliseconds,
                usuario
            );
        }
    }
}
