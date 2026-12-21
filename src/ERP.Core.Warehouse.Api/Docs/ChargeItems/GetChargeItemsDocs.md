# Rubros (Charge Items)

## Listar Rubros

Endpoint para listar los rubros de una categoría de servicios, de forma paginada.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items` |
| **Descripción** | Devuelve el listado paginado de rubros de una categoría de servicios. Requiere autenticación con token. |
| **Tags** | `Rubros` |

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

## Query Params

| Parámetro | Tipo | Requerido | Default | Descripción |
|-----------|------|-----------|---------|-------------|
| `page_number` | `int` | No | `1` | Número de página. Debe ser mayor a 0. |
| `page_size` | `int` | No | `10` | Tamaño de página. Debe ser mayor a 0 y no superar 100. |
| `is_active` | `bool` | No | — | Filtra por estado activo (recibido pero no aplicado en handler). |
| `search` | `string` | No | — | Búsqueda por nombre o código. |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica que la categoría de servicios exista (`ERP:SERVICES_CATEGORY_NOT_FOUND`).
3. Se consulta el listado paginado de rubros de la categoría.
4. Se devuelve un `PagedResponse<ChargeItemDto>`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "data": [
    {
      "charge_item_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "services_category_code": "CAT-001",
      "services_category_name": "Servicios de Almacén",
      "charge_item_code": "RUB-001",
      "charge_item_name": "Manejo de carga",
      "description": "Rubro de manejo de carga"
    }
  ],
  "page_number": 1,
  "page_size": 10,
  "total": 1
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "La categoría de servicio no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Listado obtenido exitosamente. |
| 400 | Parámetros inválidos o categoría no encontrada (`ERP:SERVICES_CATEGORY_NOT_FOUND`). |
| 404 | Categoría de servicios no encontrada. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.