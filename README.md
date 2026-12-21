# ERP.Core.Warehouse.Api

API del dominio de **Bodegas (Warehouse)** dentro del ERP Core. Expone los endpoints para la gestión de inventario, ubicaciones y operaciones relacionadas con almacenes.

## 🧱 Stack técnico

- **.NET** (ASP.NET Core Web API)
- **Swagger / OpenAPI** para documentación interactiva
- Arquitectura por capas:
  - `Domain` — entidades y modelo de negocio
  - `Application` — casos de uso, DTOs, lógica de aplicación
  - `Infrastructure` — repositorios, servicios externos, configuración
  - `ERP.Core.Warehouse.Api` — capa de presentación, controladores y documentación

## 📋 Requisitos previos

- [.NET SDK `10`](https://dotnet.microsoft.com/download)
- Un archivo `.env` en la raíz del repositorio (o del proyecto) con las variables necesarias

## ⚙️ Configuración

### Variables de entorno

El proyecto busca un archivo `.env` en la raíz del repo (dos niveles arriba del proyecto). Si no lo encuentra ahí, intenta cargarlo desde el directorio de trabajo actual.

Crea un archivo `.env` con al menos estas variables (ajustá según tu configuración real):

Variables mínimas (cargadas desde `.env` y/o `appsettings.json`):

- `ConnectionStrings__ErpConnectionDatabase` — cadena de conexión a la base de datos.
- `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience` — configuración de tokens JWT.
- `Authentication__ApiKey` — API key global de la API.
- `Cors__AllowedOrigins__*` — orígenes permitidos para CORS.
- `S3Storage__*` — configuración de almacenamiento S3 (imágenes/evidencias).
- `Firebase__*`, `AwsSns__*` — notificaciones push.
- `EmailSettings__*` — envío de correos (alertas de stock bajo, rechazos).
- `ScalesConfiguration__ScaleBaseUrl` — URL de la báscula.
- `BCNExchangeRate__*` — tasa de cambio oficial.

### CORS

Los orígenes permitidos se leen desde la sección `Cors:AllowedOrigins` de la configuración (típicamente `appsettings.json` o variables de entorno). Por defecto está pensado para consumo desde un frontend Vite en desarrollo local.

## 🚀 Cómo correr el proyecto

```bash
# Restaurar dependencias
dotnet restore

# Correr en modo desarrollo
dotnet run --project src/ERP.Core.Warehouse.Api

# O con hot reload
dotnet watch run --project src/ERP.Core.Warehouse.Api
```

La API quedará disponible en `https://localhost:7217` (ver `launchSettings.json` o `.env` para el puerto configurado).

## 📖 Documentación de la API (Swagger)

En entorno de **desarrollo**, la UI de Swagger está disponible en:

```
https://localhost:7217/swagger/docs
```

> El JSON de OpenAPI se sirve en `/swagger/v1/swagger.json`.

## 🔐 Seguridad

La API utiliza los siguientes middlewares, en este orden:

1. `RequestLoggingMiddleware` — logging de requests
2. `UseCors` — política de CORS
3. `ExceptionMiddleware` — captura y formatea errores no controlados
4. `ApiKeyMiddleware` — valida la API key en las cabeceras del request
5. `SecureCookieAuthMiddleware` — valida autenticación del usuario

Asegurate de incluir los headers correspondientes en tus requests:

```
X-Api-Key: <tu_api_key>
Authorization: Bearer <tu_token>
```

## 📂 Estructura del proyecto

```
ERP.Core.Warehouse.Api/
├── src/
│   ├── Domain/            # Entidades y modelo de negocio
│   ├── Application/       # Casos de uso, DTOs, lógica de negocio
│   ├── Infrastructure/    # Repositorios, servicios externos, configuración
│   └── ERP.Core.Warehouse.Api/  # Controladores y documentación
```

## 🧪 Testing

```bash
dotnet test
```

> Completa esta sección si tenés proyectos de test asociados (unitarios, integración).

## 📝 Notas adicionales

- El serializador JSON usa **snake_case** para las propiedades y convierte los `enum` a string automáticamente.
- Los logs de licencia de `LuckyPennySoftware.MediatE` están silenciados por configuración.

---

`<Agregá aquí info de contacto, convenciones de branching, CI/CD, o cualquier otra nota relevante para tu equipo>`