# Informe EC4 – Catálogo Galáctico API

## Parte 1. Seguridad

### Riesgos identificados y correcciones

| Riesgo | Corrección |
|---|---|
| Endpoints de Cartas, Eventos y Escuadrones sin autenticación. | Incorporación del atributo `[Authorize]`. |
| Modificación de notas privadas sin comprobar el propietario. | Validación del identificador del usuario autenticado o del rol Administrador. |
| JWT sin información del rol del usuario. | Incorporación del campo Rol en la base de datos y del claim `role` en el JWT. |

### Resultados de las pruebas

| Operación | Resultado HTTP |
|---|---|
| Modificar nota propia | 200 OK |
| Consultar nota propia | 200 OK |
| Consultar nota ajena como usuario común | 403 Forbidden |
| Modificar nota ajena como usuario común | 403 Forbidden |
| Consultar nota ajena como administrador | 200 OK |
| Consultar sin token | 401 Unauthorized |

Las notas privadas se almacenan mediante cifrado y su acceso está restringido al propietario o administrador.

## Parte 2. Autenticación y autorización

Se implementó autenticación mediante JWT, almacenamiento de contraseñas con hash y autorización mediante los roles Usuario y Administrador.

Las 13 operaciones de escritura del catálogo están restringidas al administrador.

| Prueba realizada | Resultado |
|---|---|
| POST /personajes sin token | 401 Unauthorized |
| POST /personajes como Usuario | 403 Forbidden |
| POST /personajes como Administrador | 201 Created |
| Sexto intento de login por minuto | 429 Too Many Requests |
| Petición global número 61 por minuto | 429 Too Many Requests |
| CORS desde localhost:3000 | Origen permitido |
| CORS desde origen no autorizado | Sin cabecera de autorización CORS |

Se configuró Rate Limiting por IP mediante ventanas de un minuto y CORS mediante un origen configurable.

## Parte 3. Logs y manejo de errores

Se integró Serilog con salida en consola y archivos de rotación diaria. Cada petición registra su Correlation ID, IP, User-Agent, huella SHA-256 y duración.

### Evidencia real de una petición rechazada

Se realizó una petición POST a `/personajes` utilizando un usuario autenticado con rol Usuario. Como esta operación requiere el rol Administrador, la API rechazó la petición.

**Respuesta HTTP:**

```text
HTTP/1.1 403 Forbidden
X-Correlation-Id: 4911f800
```

**Fragmento del log de Serilog:**

```text
[WRN] cid=4911f800 ip=::ffff:172.18.0.1 ua=curl/8.22.0 huella=b9740e928b22 POST /personajes respondio 403 en 18 ms (usuario 1)
```

El registro demuestra que:

- La petición fue rechazada con HTTP 403.
- El rechazo se registró con nivel Warning (`WRN`).
- El recurso solicitado fue `POST /personajes`.
- Se identificó al usuario que realizó la petición.
- Se registraron la IP, el User-Agent, la huella y el tiempo de respuesta.
- El Correlation ID `4911f800` coincide con el devuelto en la respuesta HTTP.

Se configuró el manejo global de excepciones mediante ProblemDetails. En las pruebas se obtuvo una respuesta HTTP 500 con Content-Type `application/problem+json` y Correlation ID. Queda pendiente comprobar el contenido del cuerpo para confirmar que no se expone la pila de excepciones.

Los archivos de logs están excluidos del repositorio mediante `.gitignore`.

## Parte 4. Docker y despliegue

### Dockerfile y .dockerignore

Se creó un Dockerfile de dos etapas:

- Compilación utilizando la imagen `mcr.microsoft.com/dotnet/sdk:10.0`.
- Ejecución utilizando `mcr.microsoft.com/dotnet/aspnet:10.0`.

Se configuró el puerto 8080 para la API.

También se creó `.dockerignore` para excluir archivos y directorios innecesarios del contexto de construcción, como `.git`, `bin`, `obj`, archivos de configuración locales y logs.

### Docker Compose

Se creó `docker-compose.yml` con dos servicios:

- `api`: ejecuta la API del Catálogo Galáctico.
- `db`: ejecuta MySQL 8.4.

Se configuraron variables de entorno para las credenciales de MySQL, JWT y cifrado mediante un archivo `.env`, excluido del repositorio.

Se configuraron volúmenes persistentes para los datos de MySQL y los logs de la API.

**Comprobación local:**

Los dos contenedores se iniciaron correctamente y mostraron estado `healthy` mediante:

```powershell
docker compose ps
```

### Publicación en Docker Hub

Se publicó la imagen de la API en un repositorio público de Docker Hub.

Imagen:

```text
valerymarcela/catalogo-galactico-api:ec4
```

### Despliegue en Render

Se desplegó la imagen publicada en Docker Hub mediante Render.

URL del servicio:

https://catalogo-galactico-api-ec4.onrender.com

Se configuró `/health` como ruta de comprobación de estado.

**Resultado de la prueba:**

```text
GET /health respondio 200
```

El endpoint respondió correctamente y Render confirmó que el servicio estaba activo.

En este despliegue se verificó el funcionamiento de `/health`. No se desplegó una base de datos MySQL en Render, por lo que no se verificaron allí las operaciones que requieren acceso a la base de datos.