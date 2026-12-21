# Mercaderías (Merchandises)

## Listar Mercaderías

Endpoint para listar las mercaderías de una compañía y módulo.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/merchandises` |
| **Descripción** | Devuelve el listado de mercaderías. Requiere autenticación con token. |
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

---

## Query Params

| Parámetro | Tipo | Requerido | Default | Descripción |
|-----------|------|-----------|---------|-------------|
| `search` | `string` | No | — | Búsqueda por nombre o código. |
| `category` | `MerchandiseCategory` | No | — | Filtra por categoría de mercadería. |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se consulta el listado de mercaderías, filtrando opcionalmente por búsqueda y categoría.
3. Se devuelve una lista de `MerchandiseDto`.

---

## Respuestas

### ✅ 200 OK

```json
[
  {
    "merchandise_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "name": "Mercadería Ejemplo",
    "code": "MER-001"
  }
]
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "Error de validación de acceso.",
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
| 200 | Listado obtenido exitosamente. |
| 400 | Error de validación de acceso. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `MerchandiseCategory` | Ver definición en `ERP.Core.Database.Domain.Enums`. |
