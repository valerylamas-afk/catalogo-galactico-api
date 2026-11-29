using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonajesApi.Data;
using PersonajesApi.Models;
using PersonajesApi.Services;

namespace PersonajesApi.Controllers;

public record RegistroUsuarioDto(
    string Nombre,
    string Correo,
    string Password
);

public record NotaPrivadaDto(string Nota);

[ApiController]
[Route("api/usuarios")]
public class UsuariosController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CifradoService _cifrado;

    public UsuariosController(
        AppDbContext db,
        CifradoService cifrado)
    {
        _db = db;
        _cifrado = cifrado;
    }

    [AllowAnonymous]
    [HttpPost("registro")]
    public async Task<IActionResult> Registrar(RegistroUsuarioDto datos)
    {
        if (string.IsNullOrWhiteSpace(datos.Nombre))
            return BadRequest("El nombre es obligatorio");

        if (string.IsNullOrWhiteSpace(datos.Correo))
            return BadRequest("El correo es obligatorio");

        if (string.IsNullOrWhiteSpace(datos.Password) ||
            datos.Password.Length < 8)
            return BadRequest("La clave debe tener al menos 8 caracteres");

        string correo = datos.Correo.Trim().ToLowerInvariant();

        if (await _db.Usuarios.AnyAsync(u => u.Correo == correo))
            return BadRequest("El correo ya esta registrado");

        var usuario = new Usuario
        {
            Nombre = datos.Nombre,
            Correo = correo,
            Rol = "Usuario"
        };

        var hasher = new PasswordHasher<Usuario>();
        usuario.PasswordHash = hasher.HashPassword(usuario, datos.Password);

        _db.Usuarios.Add(usuario);
        await _db.SaveChangesAsync();

        return Created($"/api/usuarios/{usuario.Id}", new
        {
            usuario.Id,
            usuario.Nombre,
            usuario.Correo,
            usuario.Rol
        });
    }

    // Modificar una nota: propietario o administrador.
    [Authorize]
    [HttpPut("{id:int}/nota-privada")]
    public async Task<IActionResult> GuardarNota(int id, NotaPrivadaDto datos)
    {
        if (User.FindFirst("sub")?.Value != id.ToString()
            && !User.IsInRole("Administrador"))
            return Forbid();

        var usuario = await _db.Usuarios.FindAsync(id);

        if (usuario is null)
            return NotFound("Usuario no encontrado");

        if (string.IsNullOrWhiteSpace(datos.Nota))
            return BadRequest("La nota no puede estar vacia");

        usuario.NotaPrivadaCifrada = _cifrado.Cifrar(datos.Nota);

        await _db.SaveChangesAsync();

        return Ok("Nota guardada de forma cifrada");
    }

    // Consultar una nota: propietario o administrador.
    [Authorize]
    [HttpGet("{id:int}/nota-privada")]
    public async Task<IActionResult> ConsultarNota(int id)
    {
        if (User.FindFirst("sub")?.Value != id.ToString()
            && !User.IsInRole("Administrador"))
            return Forbid();

        var usuario = await _db.Usuarios.FindAsync(id);

        if (usuario is null)
            return NotFound("Usuario no encontrado");

        if (usuario.NotaPrivadaCifrada is null)
            return NotFound("No existe una nota privada");

        return Ok(new
        {
            nota = _cifrado.Descifrar(usuario.NotaPrivadaCifrada)
        });
    }
}
