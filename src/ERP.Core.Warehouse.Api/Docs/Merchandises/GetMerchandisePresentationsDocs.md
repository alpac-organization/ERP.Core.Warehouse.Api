# Mercaderías (Merchandises)

## Presentaciones de Mercadería

### Listar Presentaciones

Endpoint para listar las presentaciones de una mercadería.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}/presentations` |
| **Descripción** | Devuelve el listado de presentaciones de una mercadería. Requiere autenticación con token. |
| **Tags** | `Mercaderías` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `merchandise_id` | `guid` | Sí | Identificador de la mercadería. |

---

## Query Params

| Parámetro | Tipo | Requerido | Default | Descripción |
|-----------|------|-----------|---------|-------------|
| `search` | `string` | No | — | Búsqueda por nombre. |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se consulta el listado de presentaciones de la mercadería.
3. Se devuelve una lista de `MerchandisePresentationDto`.

---

## Respuestas

### ✅ 200 OK

```json
[
  {
    "merchandise_presentation_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "name": "Presentación Ejemplo"
  }
]
```

### ❌ 500 Internal Server Error

```json
{
  "typeError": "Server_Error",
  "title": "Internal Server Error",
  "status": 500,
  "detail": "Ocurrió un error inesperado.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/merchandises/{merchandise_id}/presentations",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Listado obtenido exitosamente. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.
