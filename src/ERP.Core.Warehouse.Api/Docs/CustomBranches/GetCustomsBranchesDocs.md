# Aduanas (Customs Branches)

## Listar Aduanas

Endpoint para listar las aduanas/sucursales aduaneras de una compañía y módulo, de forma paginada.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/customs-branches` |
| **Descripción** | Devuelve el listado paginado de aduanas. Requiere autenticación con token. |
| **Tags** | `Aduanas` |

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
| `page_size` | `int` | No | `10` | Tamaño de página. |
| `page_number` | `int` | No | `1` | Número de página. |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se consulta el listado paginado de aduanas activas, ordenadas por fecha de creación descendente.
3. Se devuelve un `PagedResponse<CustomsBranchDto>`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "data": [
    {
      "custom_branch_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "code": "ADU-001",
      "customs_branch_name": "Aduana Central"
    }
  ],
  "page_number": 1,
  "page_size": 10,
  "total": 1
}
```

### ❌ 500 Internal Server Error

```json
{
  "typeError": "Server_Error",
  "title": "Internal Server Error",
  "status": 500,
  "detail": "Ocurrió un error inesperado.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/customs-branches",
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