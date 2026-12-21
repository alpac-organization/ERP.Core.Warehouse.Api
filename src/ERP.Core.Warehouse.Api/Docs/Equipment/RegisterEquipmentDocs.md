# Equipos (Equipment)

## Registrar Equipo

Endpoint para registrar un nuevo equipo.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/equipment` |
| **Descripción** | Registra un nuevo equipo. Requiere autenticación con token. Solo rol Administrator. |
| **Tags** | *(sin tag en controller)* |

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
| `branch_id` | `guid` | Sí | Identificador de la sucursal. |
| `brand` | `string` | Sí | Marca del equipo. Máximo 100 caracteres. |
| `code` | `string` | Sí | Código del equipo. Máximo 50 caracteres. |
| `year` | `string` | Sí | Año del equipo (4 dígitos). |
| `model` | `string` | Sí | Modelo del equipo. Máximo 100 caracteres. |
| `serial_number` | `string` | Sí | Número de serie. Máximo 100 caracteres. |
| `color` | `string` | No | Color del equipo. Máximo 100 caracteres. |
| `type` | `EquipmentType` | Sí | Tipo de equipo. |
| `gasoline` | `bool` | Sí | Soporta gasolina. |
| `diesel` | `bool` | Sí | Soporta diésel. |
| `electric` | `bool` | Sí | Soporta eléctrico. |
| `lpg` | `bool` | Sí | Soporta GLP. |

```json
{
  "branch_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "brand": "Toyota",
  "code": "EQ-001",
  "year": "2024",
  "model": "8FG25",
  "serial_number": "SN-12345",
  "color": "Amarillo",
  "type": "Forklift",
  "gasoline": false,
  "diesel": true,
  "electric": false,
  "lpg": false
}
```

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica que el rol sea Administrator (`ERP:INVALID_ACCESS`).
3. Se verifica que la sucursal exista (`ERP:BRANCH_NOT_FOUND`).
4. Se verifica que la sucursal pertenezca a la compañía (`ERP:BRANCH_COMPANY_MISMATCH`).
5. Se verifica que no exista otro equipo con el mismo código (`ERP:EQUIPMENT_CODE_DUPLICATED`) o número de serie (`ERP:EQUIPMENT_SERIAL_DUPLICATED`).
6. Se registra el equipo con estado `Available`.
7. Se devuelve `CreatedResult` (201).

---

## Respuestas

### ✅ 201 Created

Sin cuerpo de respuesta.

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "El código del equipo ya existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/equipment",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/equipment",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 201 | Equipo registrado exitosamente. |
| 400 | Datos inválidos, rol no permitido (`ERP:INVALID_ACCESS`), sucursal no encontrada (`ERP:BRANCH_NOT_FOUND`), sucursal no pertenece a la compañía (`ERP:BRANCH_COMPANY_MISMATCH`), código duplicado (`ERP:EQUIPMENT_CODE_DUPLICATED`), número de serie duplicado (`ERP:EQUIPMENT_SERIAL_DUPLICATED`), o equipo duplicado (`ERP:EQUIPMENT_DUPLICATED`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `EquipmentType` | `Forklift=1`, `WheelLoader=2`, `Truck=3`, `Pickup=4`, `Conveyor=5`, `BrushCutter=6`, `Generator=7`, `PressureWasher=8`, `Blower=9`, `WaterPump=10` |