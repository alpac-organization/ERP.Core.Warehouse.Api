# Categorías de Servicios

## Registrar Categoría de Servicios

Endpoint para registrar una nueva categoría de servicios.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/services-categories` |
| **Descripción** | Registra una nueva categoría de servicios. Requiere autenticación con token. Solo roles Administrator y Manager. |
| **Tags** | `Categorías de servicios` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `Authorization` | `Bearer {token}` | Sí |
| `X-Api-Key` | `{api_key}` | Sí |
| `Content-Type` | `application/json` | Sí |

---

## Request Body

| Campo | Tipo | Requerido | Descripción |
|-------|------|-----------|-------------|
| `service_type` | `ServicesType` | Sí | Tipo de servicio. Valores: `Warehouse=1`, `Agency=2`. |
| `code` | `string` | Sí | Código de la categoría. Máximo 50 caracteres. |
| `name` | `string` | Sí | Nombre de la categoría. Máximo 150 caracteres. |
| `description` | `string` | No | Descripción. Máximo 500 caracteres. |

```json
{
  "service_type": "Warehouse",
  "code": "CAT-001",
  "name": "Servicios de Almacén",
  "description": "Categoría de servicios de almacén"
}
```

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica que el rol sea Administrator o Manager (`ERP:INVALID_ACCESS`).
3. Se verifica que no exista otra categoría con el mismo código y tipo de servicio (`ERP:SERVICES_CATEGORY_DUPLICATED`).
4. Se registra la nueva categoría.
5. Se devuelve el `ServicesCategoryIdResult`.

---

## Respuestas

### ✅ 201 Created

```json
{
  "services_category_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "El código de la categoría ya existe para este tipo de servicio.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 500 Internal Server Error

```json
{
  "typeError": "Server_Error",
  "title": "Internal Server Error",
  "status": 500,
  "detail": "Ocurrió un error inesperado.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 201 | Categoría registrada exitosamente. |
| 400 | Datos inválidos, rol no permitido (`ERP:INVALID_ACCESS`) o código duplicado (`ERP:SERVICES_CATEGORY_DUPLICATED`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `ServicesType` | `Warehouse=1`, `Agency=2` |