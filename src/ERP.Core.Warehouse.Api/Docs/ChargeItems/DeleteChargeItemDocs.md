# Rubros (Charge Items)

## Eliminar Rubro

Endpoint para eliminar (soft-delete) un rubro de una categoría de servicios.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `DELETE` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items/{charge_item_id}` |
| **Descripción** | Elimina (soft-delete) un rubro. Requiere autenticación con token. Solo rol Administrator. |
| **Tags** | `Rubros` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `services_category_id` | `guid` | Sí | Identificador de la categoría de servicios. |
| `charge_item_id` | `guid` | Sí | Identificador del rubro. |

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
2. Se verifica que el rol sea Administrator (`ERP:INVALID_ACCESS`).
3. Se verifica que el rubro exista (`ERP:CHARGE_ITEM_NOT_FOUND`).
4. Se verifica que el rubro no tenga tarifas asociadas (`ERP:CHARGE_ITEM_HAS_RATES`).
5. Se realiza soft-delete del rubro.

---

## Respuestas

### ✅ 204 No Content

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "No se puede eliminar un rubro con tarifas asociadas.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items/{charge_item_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 404 Not Found

```json
{
  "typeError": "NotFoundError",
  "title": "Not Found",
  "status": 404,
  "detail": "El rubro no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items/{charge_item_id}",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items/{charge_item_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 204 | Rubro eliminado exitosamente. |
| 400 | Rol no permitido (`ERP:INVALID_ACCESS`) o tiene tarifas asociadas (`ERP:CHARGE_ITEM_HAS_RATES`). |
| 404 | Rubro no encontrado (`ERP:CHARGE_ITEM_NOT_FOUND`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.