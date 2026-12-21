# Clientes (Customers)

## Eliminar Cliente

Endpoint para eliminar (soft-delete) un cliente.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `DELETE` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/customers/{customer_id}` |
| **Descripción** | Elimina (soft-delete) un cliente. Requiere autenticación con token. Solo rol Administrator. |
| **Tags** | `Clientes` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `customer_id` | `guid` | Sí | Identificador del cliente. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `Authorization` | `Bearer {token}` | Sí |
| `X-Api-Key` | `{api_key}` | Sí |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica rol Administrator (`ERP:INVALID_ACCESS`).
3. Se busca el cliente (`ERP:CUSTOMER_NOT_FOUND`).
4. Se realiza soft-delete (`IsActive = false`, `DeletedAt = now`).
5. Se devuelve `204 No Content`.

---

## Respuestas

### ✅ 204 No Content

### ❌ 401 Unauthorized

```json
{
  "typeError": "Unauthorized",
  "title": "Unauthorized",
  "status": 401,
  "detail": "No tienes acceso a realizar esta acción",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/customers/{customer_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 404 Not Found

```json
{
  "typeError": "NotFoundError",
  "title": "Not Found",
  "status": 404,
  "detail": "El cliente no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/customers/{customer_id}",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/customers/{customer_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 204 | Cliente eliminado exitosamente. |
| 401 | Rol no permitido (`ERP:INVALID_ACCESS`). |
| 404 | Cliente no encontrado (`ERP:CUSTOMER_NOT_FOUND`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.
