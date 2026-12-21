# Mercaderías (Merchandises)

## Registrar Mercadería

Endpoint para registrar una nueva mercadería.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/merchandises` |
| **Descripción** | Registra una nueva mercadería. Requiere autenticación con token. |
| **Tags** | `Mercaderías` |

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
| `Content-Type` | `application/json` | Sí |

---

## Request Body

Ver `RegisterMerchandiseCommand` para los campos requeridos.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se registra la mercadería.
3. Se devuelve `MerchandiseIdResult` con código `201`.

---

## Respuestas

### ✅ 201 Created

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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/merchandises",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/merchandises",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 201 | Mercadería registrada exitosamente. |
| 400 | Datos inválidos. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.
