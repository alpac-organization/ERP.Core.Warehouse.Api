# Mercaderías (Merchandises)

## Actualizar Presentación

Endpoint para actualizar una presentación de mercadería.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `PATCH` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}/presentations/{merchandise_presentation_id}` |
| **Descripción** | Actualiza una presentación de mercadería. Requiere autenticación con token. |
| **Tags** | `Mercaderías` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `merchandise_id` | `guid` | Sí | Identificador de la mercadería. |
| `merchandise_presentation_id` | `guid` | Sí | Identificador de la presentación. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `Authorization` | `Bearer {token}` | Sí |
| `X-Api-Key` | `{api_key}` | Sí |
| `Content-Type` | `application/json` | Sí |

---

## Request Body

Ver `UpdateMerchandisePresentationCommand`.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se actualiza la presentación.
3. Se devuelve `MerchandisePresentationDto`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "merchandise_presentation_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "name": "Presentación Ejemplo"
}
```

### ❌ 404 Not Found

```json
{
  "typeError": "NotFoundError",
  "title": "Not Found",
  "status": 404,
  "detail": "La presentación no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}/presentations/{merchandise_presentation_id}",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}/presentations/{merchandise_presentation_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Presentación actualizada exitosamente. |
| 404 | Presentación no encontrada. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.
