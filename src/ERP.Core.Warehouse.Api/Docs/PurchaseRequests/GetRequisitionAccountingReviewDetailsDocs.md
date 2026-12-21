# Revisiones Contables (Requisition Accounting Reviews)

## Obtener Detalle de Revisión Contable

Endpoint para obtener el detalle de una revisión contable de solicitud de compra.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/requisition-accounting-reviews/{requisition_accounting_review_id}` |
| **Descripción** | Devuelve el detalle de una revisión contable, incluyendo la solicitud, items, cotizaciones y recomendaciones. Requiere autenticación con token. |
| **Tags** | `Revisiones contables` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `requisition_accounting_review_id` | `guid` | Sí | Identificador de la revisión contable. |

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
2. Se consulta la revisión contable por ID.
3. Si no se encuentra o no es visible, se lanza `ERP:NOT_FOUND`.
4. Se devuelve un `PurchaseRequestsReviewedAccountingDetailsDto`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "requisition_accounting_review_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "code": "PR-001",
  "status": "Pending",
  "purchase_request": {},
  "items": [],
  "quotations": [],
  "recommendations": "Comentarios de la revisión"
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "No se encontró la revisión contable.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/requisition-accounting-reviews/{requisition_accounting_review_id}",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/requisition-accounting-reviews/{requisition_accounting_review_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Detalle obtenido exitosamente. |
| 400 | Revisión no encontrada (`ERP:NOT_FOUND`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `AccountingReviewStatus` | `Pending=1`, `Approved=2`, `Rejected=3`, `Returned=4` |