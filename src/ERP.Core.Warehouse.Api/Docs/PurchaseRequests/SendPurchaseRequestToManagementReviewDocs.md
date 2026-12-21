# Revisiones Contables (Requisition Accounting Reviews)

## Enviar a Revisión de Gerencia

Endpoint para enviar una revisión contable a revisión de gerencia.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/requisition-accounting-reviews/{requisition_accounting_review_id}/send-management-review` |
| **Descripción** | Envía una revisión contable a revisión de gerencia. Requiere autenticación con token. Solo roles Administrator y Supervisor. |
| **Tags** | `Solicitudes de compras` |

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
| `Content-Type` | `application/json` | Sí |

---

## Request Body

| Campo | Tipo | Requerido | Descripción |
|-------|------|-----------|-------------|
| `is_approved` | `bool` | Sí | Indica si la revisión contable es aprobada. |
| `comments` | `string` | No | Comentarios de la revisión. |

```json
{
  "is_approved": true,
  "comments": "Aprobado para revisión de gerencia"
}
```

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica que el rol sea Administrator o Supervisor (`ERP:INVALID_ACCESS`).
3. Se verifica que la revisión contable exista y esté en estado `Pending` (`ERP:NOT_FOUND`, `ERP:REVIEW_ALREADY_EXISTS`).
4. Si `is_approved = true`:
   - Se valida que cada item tenga al menos 2 cotizaciones activas (`ERP:ITEMS_WITHOUT_TWO_QUOTATIONS`).
   - Se valida que cada item tenga al menos una cotización aceptada (`ERP:ITEM_WITHOUT_ACCEPTED_QUOTATION`).
   - Se valida la consistencia del método de pago del proveedor.
   - Se crea o actualiza la revisión de gerencia.
   - La revisión contable pasa a estado `Approved`.
5. Si `is_approved = false`:
   - La revisión contable pasa a estado `Rejected`.
6. Se devuelve `NoContentResult` (204).

---

## Respuestas

### ✅ 204 No Content

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "La revisión contable no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/requisition-accounting-reviews/{requisition_accounting_review_id}/send-management-review",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/requisition-accounting-reviews/{requisition_accounting_review_id}/send-management-review",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 204 | Enviado a revisión de gerencia exitosamente. |
| 400 | Datos inválidos, rol no permitido (`ERP:INVALID_ACCESS`), revisión no encontrada (`ERP:NOT_FOUND`), revisión ya procesada (`ERP:REVIEW_ALREADY_EXISTS`), items sin cotizaciones suficientes (`ERP:ITEMS_WITHOUT_TWO_QUOTATIONS`), o item sin cotización aceptada (`ERP:ITEM_WITHOUT_ACCEPTED_QUOTATION`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `ManagementReviewStatus` | `Pending=1`, `Approved=2`, `Rejected=3` |