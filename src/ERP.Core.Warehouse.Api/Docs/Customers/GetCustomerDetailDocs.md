# Clientes (Customers)

## Detalle de Cliente

Endpoint para obtener el detalle de un cliente.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/customers/{customer_id}` |
| **Descripción** | Devuelve el detalle de un cliente activo. Requiere autenticación con token. |
| **Tags** | `Clientes` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `customer_id` | `guid` | Sí | Identificador del cliente. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `Authorization` | `Bearer {token}` | Sí |
| `X-Api-Key` | `{api_key}` | Sí |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se consulta el cliente por id (`DeletedAt = null`), incluyendo agencia, centros de costo y adjuntos.
3. Si no existe, se devuelve `404` (`ERP:CUSTOMER_NOT_FOUND`).
4. Se devuelve un `CustomerDetail`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "customer_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "legal_name": "Cliente Ejemplo S.A.",
  "trade_name": "Cliente Ejemplo"
}
```

### ❌ 404 Not Found

```json
{
  "typeError": "NotFoundError",
  "title": "Not Found",
  "status": 404,
  "detail": "El cliente no existe o no está activo.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/customers/{customer_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "Error de validación de acceso.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/customers/{customer_id}",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/customers/{customer_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Detalle obtenido exitosamente. |
| 400 | Error de validación de acceso. |
| 404 | Cliente no encontrado (`ERP:CUSTOMER_NOT_FOUND`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.
