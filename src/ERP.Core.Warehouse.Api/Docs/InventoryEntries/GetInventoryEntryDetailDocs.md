# Entradas de Inventario (Inventory Entries)

## Detalle de Entrada de Inventario

Endpoint para obtener el detalle de una entrada de inventario.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries/{inventory_entry_id}/details` |
| **Descripción** | Devuelve el detalle de una entrada de inventario. Requiere autenticación con token. |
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

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se consulta el detalle de la entrada de inventario.
3. Si no existe, se devuelve `404`.
4. Se devuelve `InventoryEntryDetailDto`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "inventory_entry_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### ❌ 404 Not Found

```json
{
  "typeError": "NotFoundError",
  "title": "Not Found",
  "status": 404,
  "detail": "La entrada de inventario no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries/{inventory_entry_id}/details",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "Error de validación.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries/{inventory_entry_id}/details",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries/{inventory_entry_id}/details",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Detalle obtenido exitosamente. |
| 400 | Parámetros inválidos. |
| 404 | Entrada no encontrada. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.
