# Solicitudes Operativas de Inventario

## Registrar Solicitud de Inventario (Manual)

Endpoint para registrar una solicitud de insumos de forma manual (flujo temporal).

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/inventory/supply-requests/manual` |
| **Descripción** | Registra una solicitud de insumos de forma manual. Requiere autenticación con token. |
| **Tags** | `Solicitudes de Insumos (Manual - Temporal)` |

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
| `justification` | `string` | Sí | Justificación de la solicitud. |
| `items` | `array` | Sí | Lista de insumos. Al menos uno. |
| `items[].product_stock_id` | `guid` | Sí | Identificador del stock del producto. |
| `items[].amount` | `decimal` | Sí | Cantidad. Mayor a 0, máximo 3 decimales. |
| `reason_use` | `ReasonUse` | Sí | Motivo de uso. Valores: `Sale=1`, `Operation=2`. |
| `warehouse_id` | `guid` | Sí | Identificador del almacén. |
| `equipment_id` | `guid` | No | Identificador del equipo. |
| `customer_id` | `guid` | No | Identificador del cliente. |
| `duca_or_transport_order` | `string` | No | DUCA u orden de transporte. Máximo 100 caracteres. |

```json
{
  "justification": "Solicitud manual de insumos",
  "items": [
    {
      "product_stock_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "amount": 10.5
    }
  ],
  "reason_use": "Operation",
  "warehouse_id": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
  "equipment_id": "3fa85f64-5717-4562-b3fc-2c963f66afa8",
  "customer_id": "3fa85f64-5717-4562-b3fc-2c963f66afa9",
  "duca_or_transport_order": "DUCA-001"
}
```

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se valida el área de inventario.
3. Se valida el stock de cada item (existencia, sucursal, estado activo, disponibilidad).
4. Se valida el almacén (`ERP:WAREHOUSE_NOT_FOUND`).
5. Se reserva stock y se crea la solicitud.
6. Se devuelve el código generado (201).

---

## Respuestas

### ✅ 201 Created

```
"SUP-000001"
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "El almacén no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory/supply-requests/manual",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/inventory/supply-requests/manual",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 201 | Solicitud registrada exitosamente. Retorna el código generado. |
| 400 | Datos inválidos o errores de validación de stock/almacén. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `ReasonUse` | `Sale=1`, `Operation=2` |