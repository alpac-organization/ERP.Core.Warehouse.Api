# Equipos (Equipment)

## Actualizar Equipo

Endpoint para actualizar (patch) un equipo existente.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `PATCH` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/equipment/{equipment_id}` |
| **Descripción** | Actualiza un equipo existente. Requiere autenticación con token. Solo rol Administrator. |
| **Tags** | *(sin tag en controller)* |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `equipment_id` | `guid` | Sí | Identificador del equipo. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `Authorization` | `Bearer {token}` | Sí |
| `X-Api-Key` | `{api_key}` | Sí |
| `Content-Type` | `application/json` | Sí |

---

## Request Body

Todos los campos son opcionales. Solo se actualizan los campos enviados.

| Campo | Tipo | Requerido | Descripción |
|-------|------|-----------|-------------|
| `brand` | `string` | No | Marca del equipo. Máximo 100 caracteres. |
| `code` | `string` | No | Código del equipo. Máximo 50 caracteres. |
| `year` | `string` | No | Año del equipo (4 dígitos). |
| `model` | `string` | No | Modelo del equipo. Máximo 100 caracteres. |
| `serial_number` | `string` | No | Número de serie. Máximo 100 caracteres. |
| `branch_id` | `guid` | No | Identificador de la sucursal. |
| `color` | `string` | No | Color del equipo. Máximo 100 caracteres. |
| `status` | `EquipmentStatus` | No | Estado del equipo. |
| `type` | `EquipmentType` | No | Tipo de equipo. |
| `is_active` | `bool` | No | Estado activo. |
| `gasoline` | `bool` | No | Soporta gasolina. |
| `diesel` | `bool` | No | Soporta diésel. |
| `electric` | `bool` | No | Soporta eléctrico. |
| `lpg` | `bool` | No | Soporta GLP. |

```json
{
  "brand": "Toyota",
  "status": "InMaintenance",
  "is_active": true
}
```

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica que el rol sea Administrator (`ERP:INVALID_ACCESS`).
3. Se verifica que el equipo exista (`ERP:01`).
4. Si se envía `branch_id`, se verifica que la sucursal exista y pertenezca a la compañía.
5. Si se envía `code` o `serial_number`, se verifica que no estén duplicados.
6. Si se actualizan banderas de combustible, se verifica que al menos una quede activa (`ERP:EQUIPMENT_FUEL_FLAG_REQUIRED`).
7. Se actualiza el equipo.

---

## Respuestas

### ✅ 200 OK

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "El equipo no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/equipment/{equipment_id}",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/equipment/{equipment_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Equipo actualizado exitosamente. |
| 400 | Datos inválidos, rol no permitido (`ERP:INVALID_ACCESS`), equipo no encontrado (`ERP:01`), sucursal no encontrada (`ERP:BRANCH_NOT_FOUND`), sucursal no pertenece a la compañía (`ERP:BRANCH_COMPANY_MISMATCH`), código duplicado (`ERP:EQUIPMENT_CODE_DUPLICATED`), número de serie duplicado (`ERP:EQUIPMENT_SERIAL_DUPLICATED`), o sin bandera de combustible activa (`ERP:EQUIPMENT_FUEL_FLAG_REQUIRED`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `EquipmentType` | `Forklift=1`, `WheelLoader=2`, `Truck=3`, `Pickup=4`, `Conveyor=5`, `BrushCutter=6`, `Generator=7`, `PressureWasher=8`, `Blower=9`, `WaterPump=10` |
| `EquipmentStatus` | `Available=1`, `InUse=2`, `InMaintenance=3`, `OutOfService=4` |