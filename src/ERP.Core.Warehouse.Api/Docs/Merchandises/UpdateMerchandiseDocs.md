# Mercaderías (Merchandises)

## Actualizar Mercadería

Endpoint para actualizar una mercadería.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `PATCH` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}` |
| **Descripción** | Actualiza una mercadería. Requiere autenticación con token. |
| **Tags** | `Mercaderías` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `merchandise_id` | `guid` | Sí | Identificador de la mercadería. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `Authorization` | `Bearer {token}` | Sí |
| `X-Api-Key` | `{api_key}` | Sí |
| `Content-Type` | `application/json` | Sí |

---

## Request Body

Ver `UpdateMerchandiseCommand` para los campos opcionales.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se actualiza la mercadería.
3. Se devuelve `MerchandiseIdResult`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "merchandise_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "Error de validación.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Mercadería actualizada exitosamente. |
| 400 | Datos inválidos. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.
