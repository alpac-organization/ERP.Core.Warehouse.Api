# Categorías de Servicios

## Listar Categorías de Servicios

Endpoint para listar las categorías de servicios de una compañía y módulo.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/services-categories` |
| **Descripción** | Devuelve el listado de categorías de servicios. Requiere autenticación con token. |
| **Tags** | `Categorías de servicios` |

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

| Parámetro | Tipo | Requerido | Descripción |
|-----------|------|-----------|-------------|
| `service_type` | `ServicesType` | No | Filtra por tipo de servicio. Valores: `Warehouse=1`, `Agency=2`. |
| `search` | `string` | No | Búsqueda por nombre o código. |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se consulta el listado de categorías de servicios activas.
3. Si se envía `service_type`, se filtra por ese tipo.
4. Si se envía `search`, se filtra por nombre o código (contains).

---

## Respuestas

### ✅ 200 OK

```json
[
  {
    "services_category_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "service_type": "Warehouse",
    "code": "CAT-001",
    "name": "Servicios de Almacén",
    "description": "Categoría de servicios de almacén"
  }
]
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "Error de validación.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Listado obtenido exitosamente. |
| 400 | Parámetros inválidos o error de validación de acceso. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `ServicesType` | `Warehouse=1`, `Agency=2` |