# Categorías de Servicios

## Eliminar Categoría de Servicios

Endpoint para eliminar (soft-delete) una categoría de servicios.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `DELETE` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}` |
| **Descripción** | Elimina (soft-delete) una categoría de servicios. Requiere autenticación con token. Solo rol Administrator. |
| **Tags** | `Categorías de servicios` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `services_category_id` | `guid` | Sí | Identificador de la categoría de servicios. |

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
3. Se verifica que la categoría exista (`ERP:SERVICES_CATEGORY_NOT_FOUND`).
4. Se verifica que no tenga rubros (charge items) asociados (`ERP:SERVICES_CATEGORY_HAS_CHARGE_ITEMS`).
5. Se realiza soft-delete de la categoría.

---

## Respuestas

### ✅ 204 No Content

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "No se puede eliminar una categoría con rubros asociados.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 404 Not Found

```json
{
  "typeError": "NotFoundError",
  "title": "Not Found",
  "status": 404,
  "detail": "La categoría de servicio no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 204 | Categoría eliminada exitosamente. |
| 400 | Rol no permitido (`ERP:INVALID_ACCESS`) o tiene rubros asociados (`ERP:SERVICES_CATEGORY_HAS_CHARGE_ITEMS`). |
| 404 | Categoría no encontrada (`ERP:SERVICES_CATEGORY_NOT_FOUND`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.