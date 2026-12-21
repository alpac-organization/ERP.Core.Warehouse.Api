# Ajustes de Inventario (Inventory Adjustments)

## Revisar Solicitud de Ajuste

Endpoint para revisar (aprobar/rechazar) una solicitud de ajuste de inventario.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/inventory-adjustments/{adjustment_request_id}/review` |
| **Descripción** | Revisa una solicitud de ajuste de inventario. Requiere autenticación con token. |
| **Tags** | `Inventario - Ajustes de Inventario` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `adjustment_request_id` | `guid` | Sí | Identificador de la solicitud de ajuste. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `Authorization` | `Bearer {token}` | Sí |
| `X-Api-Key` | `{api_key}` | Sí |
| `Content-Type` | `application/json` | Sí |

---

## Request Body

Ver `ReviewInventoryAdjustmentRequestCommand`.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se revisa la solicitud de ajuste (aprobar/rechazar).
3. Se devuelve `ReviewInventoryAdjustmentRequestResponse`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "adjustment_request_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "Approved"
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "Error de validación.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-adjustments/{adjustment_request_id}/review",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 403 Forbidden

```json
{
  "typeError": "Forbidden",
  "title": "Forbidden",
  "status": 403,
  "detail": "No tienes acceso.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-adjustments/{adjustment_request_id}/review",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory-adjustments/{adjustment_request_id}/review",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Solicitud revisada exitosamente. |
| 400 | Datos inválidos. |
| 403 | Acceso denegado. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.
