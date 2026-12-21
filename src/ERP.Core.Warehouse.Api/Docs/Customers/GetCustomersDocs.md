# Clientes (Customers)

## Listar Clientes

Endpoint para listar los clientes de una compañía y módulo, de forma paginada.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/customers` |
| **Descripción** | Devuelve el listado paginado de clientes activos de la compañía. Requiere autenticación con token. |
| **Tags** | `Clientes` |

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
| `legal_name` | `string` | No | — | Filtra por nombre legal (contiene). |
| `identification_number` | `string` | No | — | Filtra por número de identificación (contiene). |
| `customer_type` | `string` | No | — | Filtra por tipo de cliente (`Natural`, `Juridical`). |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se consulta el listado paginado de clientes activos de la compañía (`IsActive = true`, `DeletedAt = null`), filtrando opcionalmente por nombre legal, número de identificación y tipo de cliente.
3. Se devuelve un `PagedResponse<CustomerDto>`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "data": [
    {
      "customer_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "legal_name": "Cliente Ejemplo S.A.",
      "trade_name": "Cliente Ejemplo",
      "customer_code": "CLI-001"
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
  "detail": "Parámetros de paginación inválidos.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/customers",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/customers",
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
| `CustomerType` | `Natural=1`, `Juridical=2` |
