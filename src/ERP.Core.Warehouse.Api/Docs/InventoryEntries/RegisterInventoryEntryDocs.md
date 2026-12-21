# Entradas de Inventario (Inventory Entries)

## Registrar Entrada de Inventario

Endpoint para registrar una entrada de inventario.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries/{inventory_entry_id}/register` |
| **Descripción** | Registra una entrada de inventario. Requiere autenticación con token. |
| **Tags** | `Inventario - Entradas` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `inventory_entry_id` | `guid` | Sí | Identificador de la entrada de inventario. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `Authorization` | `Bearer {token}` | Sí |
| `X-Api-Key` | `{api_key}` | Sí |
| `Content-Type` | `application/json` | No |

---

## Request Body

Opcional (`RegisterInventoryEntryCommand`).

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se registra la entrada de inventario.
3. Se devuelve `InventoryEntryDto`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "inventory_entry_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "Error de validación.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries/{inventory_entry_id}/register",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 401 Unauthorized

```json
{
  "typeError": "Unauthorized",
  "title": "Unauthorized",
  "status": 401,
  "detail": "No tienes acceso.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries/{inventory_entry_id}/register",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 404 Not Found

```json
{
  "typeError": "NotFoundError",
  "title": "Not Found",
  "status": 404,
  "detail": "La entrada de inventario no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries/{inventory_entry_id}/register",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries/{inventory_entry_id}/register",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Entrada registrada exitosamente. |
| 400 | Datos inválidos. |
| 401 | No autorizado. |
| 404 | Entrada no encontrada. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.
