# Básculas

## Obtener Peso de Báscula

Endpoint para obtener el peso actual de una báscula asociada a una compañía.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/scales` |
| **Descripción** | Obtiene el peso actual de la báscula. No requiere autenticación con token (sin `[HasToken]`). |
| **Tags** | `Bascula` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `X-Api-Key` | `{api_key}` | Sí |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se llama al servicio `IScaleServices.GetWeightFromTheScale()`.
2. Se devuelve el peso como `decimal`.

---

## Respuestas

### ✅ 200 OK

```json
125.50
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "Error de validación.",
  "instance": "/api/v1/companies/{company_id}/scales",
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
  "instance": "/api/v1/companies/{company_id}/scales",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Peso obtenido exitosamente. |
| 400 | Error de validación. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.

---

## Notas

- El controlador no tiene `[HasToken]`; no requiere token Bearer.
- La clase del controlador se llama `VacationsController` (nombre heredado), pero la ruta es `companies/{company_id}/scales`.
- No se valida `company_id` en el handler.