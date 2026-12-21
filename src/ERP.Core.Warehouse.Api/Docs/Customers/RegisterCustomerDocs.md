# Clientes (Customers)

## Registrar Cliente

Endpoint para registrar un nuevo cliente.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/customers` |
| **Descripción** | Registra un nuevo cliente. Requiere autenticación con token. |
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
| `Content-Type` | `application/json` | Sí |

---

## Request Body

| Campo | Tipo | Requerido | Descripción |
|-------|------|-----------|-------------|
| `legal_name` | `string` | Sí | Nombre legal del cliente. |
| `trade_name` | `string` | No | Nombre comercial. |
| `identification_number` | `string` | No | Número de identificación. |
| `address` | `string` | No | Dirección. |
| `customer_type` | `CustomerType` | Sí | Tipo de cliente. |
| `identification_type` | `IdentificationType` | No | Tipo de identificación. |
| `tax_regime` | `TaxRegimeType` | No | Régimen fiscal (debe corresponder al tipo). |
| `agency_id` | `guid` | No | Agencia asociada. |
| `credit_days` | `int` | No | Días de crédito. |
| `grace_days` | `int` | No | Días de gracia. |
| `contacts` | `array` | No | Contactos del cliente. |
| `cost_center_ids` | `array[guid]` | No | Centros de costo. |
| `attachments` | `array` | No | Adjuntos. |

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica que el número de identificación no esté duplicado (`ERP:CUSTOMER_DUPLICATED`).
3. Se valida agencia, régimen fiscal y centros de costo.
4. Se suben adjuntos (si aplica).
5. Se genera código único y se registra el cliente.
6. Se devuelve `CustomerIdResult`.

---

## Respuestas

### ✅ 201 Created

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
| 201 | Cliente registrado exitosamente. |
| 400 | Datos inválidos, duplicado (`ERP:CUSTOMER_DUPLICATED`), agencia/costos inválidos. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `CustomerType` | `Natural=1`, `Juridical=2` |
| `IdentificationType` | `Cedula=1`, `Pasaporte=2`, `CedulaResidencia=3`, `Ruc=4` |
| `TaxRegimeType` | `GeneralJuridical=1`, `GeneralNatural=2`, `SimplifiedQuotaFixedNatural=3` |
