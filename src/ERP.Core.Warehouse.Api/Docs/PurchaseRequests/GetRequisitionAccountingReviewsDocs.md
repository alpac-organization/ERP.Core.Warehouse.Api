# Revisiones Contables (Requisition Accounting Reviews)

## Listar Revisiones Contables

Endpoint para listar las revisiones contables de solicitudes de compra, de forma paginada.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/requisition-accounting-reviews` |
| **Descripción** | Devuelve el listado paginado de revisiones contables. Requiere autenticación con token. |
| **Tags** | `Revisiones contables` |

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

---

## Query Params

| Parámetro | Tipo | Requerido | Default | Descripción |
|-----------|------|-----------|---------|-------------|
| `area_id` | `guid` | No | — | Filtra por área. |
| `branch_id` | `guid` | No | — | Filtra por sucursal. |
| `status` | `AccountingReviewStatus` | No | — | Filtra por estado. Valores: `Pending=1`, `Approved=2`, `Rejected=3`, `Returned=4`. |
| `code` | `string` | No | — | Filtra por código de solicitud de compra. |
| `priority_level` | `PriorityLevel` | No | — | Filtra por nivel de prioridad. |
| `request_type` | `PurchaseRequestType` | No | — | Filtra por tipo de solicitud. Valores: `Requisition=1`, `Eventual=2`, `Monthly=3`. |
| `page_number` | `int` | No | `1` | Número de página. |
| `page_size` | `int` | No | `10` | Tamaño de página. |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se aplica visibilidad por rol (Manager/Supervisor filtran por sucursal/área).
3. Se consulta el listado paginado de revisiones contables con los filtros aplicados.
4. Se devuelve un `PagedResponse<PurchaseRequestsReviewedAccountingDto>`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "data": [
    {
      "requisition_accounting_review_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "code": "PR-001",
      "status": "Pending",
      "priority_level": "Normal",
      "request_type": "Requisition",
      "created_at": "2026-01-01T00:00:00Z"
    }
  ],
  "page_number": 1,
  "page_size": 10,
  "total": 1
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "Error de validación.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/requisition-accounting-reviews",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/requisition-accounting-reviews",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Listado obtenido exitosamente. |
| 400 | Parámetros inválidos o error de validación de acceso. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `AccountingReviewStatus` | `Pending=1`, `Approved=2`, `Rejected=3`, `Returned=4` |
| `PriorityLevel` | `None=0`, `Critical=1`, `Unforeseen=2`, `Normal=3`, `PrintedStationery=4` |
| `PurchaseRequestType` | `Requisition=1`, `Eventual=2`, `Monthly=3` |