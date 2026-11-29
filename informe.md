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
