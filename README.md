# Catálogo Galáctico API

API REST desarrollada con .NET 10 y ASP.NET Core para administrar un catálogo galáctico de personajes, cartas, escuadrones y eventos.

La aplicación utiliza MySQL para el almacenamiento de datos y Entity Framework Core para el acceso a la base de datos.

## Tecnologías

- .NET 10
- C#
- ASP.NET Core Controllers
- Entity Framework Core
- MySQL 8.4
- Swagger / OpenAPI
- JWT para autenticación
- Serilog para registros
- Docker y Docker Compose
- Git y GitHub

## Estructura del proyecto

- Controllers: controladores y endpoints de la API.
- Data: contexto y acceso a la base de datos.
- Migrations: migraciones de Entity Framework Core.
- Models: modelos y DTOs.
- Services: servicios y lógica auxiliar.
- Middleware: procesamiento de contexto de peticiones y manejo de errores.
- Program.cs: configuración principal de la aplicación.

## Funcionalidades

La API permite administrar personajes, cartas, escuadrones y eventos.

Incluye:

- Filtros de personajes por facción y sensibilidad a la Fuerza.
- Relación entre personajes y eventos.
- Una carta por personaje.
- Ranking de personajes por poder.
- MVP de cada evento.
- Simulación de eventos según el poder de las facciones.
- Control de fallecimiento de personajes.
- Validaciones para mantener la coherencia entre personajes, cartas y eventos.

## Seguridad

La aplicación incorpora:

- Autenticación mediante JWT.
- Contraseñas almacenadas mediante hash.
- Autorización basada en los roles Usuario y Administrador.
- Protección de operaciones de escritura para administradores.
- Restricción de acceso a notas privadas por propietario o administrador.
- Cifrado AES-GCM para notas privadas.
- Limitación de intentos de login mediante Rate Limiting.
- Configuración de CORS mediante variables de entorno.

## Logs y manejo de errores

Se utiliza Serilog para registrar información en consola y archivos con rotación diaria.

El middleware registra:

- Identificador de correlación.
- Dirección IP.
- User-Agent.
- Huella de la petición.
- Tiempo de respuesta.

Los accesos denegados se registran con nivel Warning.

También se implementó un manejador global de excepciones mediante ProblemDetails.

## Ejecución con Docker Compose

### Requisitos

- Docker Desktop instalado y funcionando.
- Archivo `.env` configurado en la raíz del proyecto.

### Variables necesarias

El archivo `.env` debe contener las siguientes variables:

```env
MYSQL_DATABASE=catalogo_galactico_db
MYSQL_USER=galactico_app
MYSQL_PASSWORD=TU_PASSWORD_MYSQL
MYSQL_ROOT_PASSWORD=TU_PASSWORD_ROOT

JWT_KEY=TU_CLAVE_JWT_BASE64
ENCRYPTION_KEY=TU_CLAVE_AES_BASE64

CORS_ORIGIN=http://localhost:3000
```

Las claves JWT y AES deben corresponder a claves válidas de 32 bytes codificadas en Base64.

No se deben publicar las credenciales ni subir el archivo `.env` al repositorio.

### Iniciar la aplicación

Desde la carpeta del proyecto:

```powershell
docker compose up -d --build
```

Comprobar los contenedores:

```powershell
docker compose ps
```

Consultar los registros:

```powershell
docker compose logs -f api
```

### Acceso a la API

Swagger:

http://localhost:5200/swagger/index.html

Health Check:

http://localhost:5200/health

### Detener los servicios

```powershell
docker compose down
```

Los datos de MySQL se conservan en el volumen persistente.

## Publicación y despliegue

La imagen de la API está publicada en Docker Hub:

```text
valerymarcela/catalogo-galactico-api:ec4
```

También se realizó el despliegue en Render.

URL:

https://catalogo-galactico-api-ec4.onrender.com

Comprobación de estado:

https://catalogo-galactico-api-ec4.onrender.com/health

El endpoint `/health` responde correctamente. El despliegue de Render no dispone actualmente de una instancia MySQL conectada.