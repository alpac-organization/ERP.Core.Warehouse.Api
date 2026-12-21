# Clientes (Customers)

## Actualizar Cliente (Patch)

Endpoint para actualizar parcialmente un cliente.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `PATCH` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/customers/{customer_id}` |
| **Descripción** | Actualiza parcialmente un cliente. Requiere autenticación con token. Roles Administrator, Manager o Supervisor. |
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
| `Content-Type` | `application/json` | Sí |

---

## Request Body

Campos opcionales; solo se actualizan los enviados.

| Campo | Tipo | Requerido | Descripción |
|-------|------|-----------|-------------|
| `legal_name` | `string` | No | Nombre legal. |
| `trade_name` | `string` | No | Nombre comercial (null limpia). |
| `identification_number` | `string` | No | Número de identificación. |
| `customer_type` | `CustomerType` | No | Tipo de cliente. |
| `identification_type` | `IdentificationType` | No | Tipo de identificación. |
| `tax_regime` | `TaxRegimeType` | No | Régimen fiscal. |
| `clear_tax_regime` | `bool` | No | Limpia régimen fiscal. |
| `agency_id` | `guid` | No | Agencia asociada. |
| `clear_agency` | `bool` | No | Limpia agencia. |
| `credit_days` | `int` | No | Días de crédito. |
| `grace_days` | `int` | No | Días de gracia. |
| `address` | `string` | No | Dirección. |
| `contacts` | `array` | No | Reemplaza contactos. |
| `cost_center_ids` | `array[guid]` | No | Reemplaza centros de costo. |
| `new_attachments` | `array` | No | Nuevos adjuntos. |
| `attachment_ids_to_delete` | `array[guid]` | No | Adjuntos a eliminar. |

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica rol (Administrator, Manager o Supervisor) (`ERP:INVALID_ACCESS`).
3. Se busca el cliente (`ERP:CUSTOMER_NOT_FOUND`).
4. Se valida duplicado de identificación, agencia, régimen fiscal y centros de costo.
5. Se aplican cambios parciales y se gestionan adjuntos.
6. Se devuelve `CustomerIdResult`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "customer_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "El número de identificación ya está registrado.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/customers/{customer_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 401 Unauthorized

```json
{
  "typeError": "Unauthorized",
  "title": "Unauthorized",
  "status": 401,
  "detail": "No tienes acceso a realizar esta acción",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/customers/{customer_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 404 Not Found

```json
{
  "typeError": "NotFoundError",
  "title": "Not Found",
  "status": 404,
  "detail": "El cliente no existe, o no está activo.",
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
| 200 | Cliente actualizado exitosamente. |
| 400 | Datos inválidos o reglas de negocio (`ERP:CUSTOMER_DUPLICATED`, `ERP:AGENCY_NOT_FOUND`, `ERP:COST_CENTER_NOT_FOUND`, `ERP:INVALID_TAX_REGIME`). |
| 401 | Rol no permitido (`ERP:INVALID_ACCESS`). |
| 404 | Cliente no encontrado (`ERP:CUSTOMER_NOT_FOUND`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `CustomerType` | `Natural=1`, `Juridical=2` |
| `IdentificationType` | `Cedula=1`, `Pasaporte=2`, `CedulaResidencia=3`, `Ruc=4` |
| `TaxRegimeType` | `GeneralJuridical=1`, `GeneralNatural=2`, `SimplifiedQuotaFixedNatural=3` |
