# Entradas de Inventario (Inventory Entries)

## Listar Entradas de Inventario

Endpoint para listar las entradas de inventario.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries` |
| **Descripción** | Devuelve el listado paginado de entradas de inventario. Requiere autenticación con token. |
| **Tags** | `Inventario - Entradas` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |

---

## Query Params

| Parámetro | Tipo | Requerido | Default | Descripción |
|-----------|------|-----------|---------|-------------|
| `branch_id` | `guid` | No | — | Filtra por sucursal. |
| `work_area_id` | `guid` | No | — | Filtra por área de trabajo. |
| `entry_status` | `EntryStatus` | No | — | Filtra por estado. |
| `entry_code` | `string` | No | — | Filtra por código de entrada. |
| `purchase_request_code` | `string` | No | — | Filtra por código de solicitud de compra. |
| `page_number` | `int` | No | `1` | Número de página. |
| `page_size` | `int` | No | `10` | Tamaño de página. |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se consulta el listado paginado de entradas de inventario con los filtros indicados.
3. Se devuelve un `PagedResponse<InventoryEntryDto>`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "data": [],
  "page_number": 1,
  "page_size": 10,
  "total": 0
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "Error de validación.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-entries",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Listado obtenido exitosamente. |
| 400 | Parámetros inválidos. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.
