# Agencias

## Listar Agencias

Endpoint para listar las agencias registradas en el catálogo global, de forma paginada. La compañía y el módulo se usan para validar el acceso del usuario.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/agencies` |
| **Descripción** | Devuelve el listado paginado de agencias del catálogo global. Requiere autenticación con token. La compañía y el módulo se usan para validar el acceso. |
| **Tags** | `Agencias` |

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
| `page_number` | `int` | No | `1` | Número de página. Debe ser mayor a 0. |
| `page_size` | `int` | No | `10` | Tamaño de página. Debe ser mayor a 0 y no superar 100. |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`): empresa, usuario, módulo y rol.
2. Se consulta el listado paginado de agencias activas del catálogo global (todas las no eliminadas), ordenadas por nombre.
3. Se devuelve un `PagedResponse<AgencyDto>`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "data": [
    {
      "agency_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "name": "Agencia Central"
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
  "detail": "El número de página debe ser mayor a 0.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/agencies",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/agencies",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Listado obtenido exitosamente. |
| 400 | Parámetros de paginación inválidos o error de validación de acceso. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.