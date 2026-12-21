# Equipos (Equipment)

## Listar Equipos

Endpoint para listar los equipos de una compañía y módulo, de forma paginada.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/equipment` |
| **Descripción** | Devuelve el listado paginado de equipos. Requiere autenticación con token. |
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

---

## Query Params

| Parámetro | Tipo | Requerido | Default | Descripción |
|-----------|------|-----------|---------|-------------|
| `type` | `EquipmentType` | No | — | Filtra por tipo de equipo. |
| `branch_id` | `guid` | No | — | Filtra por sucursal. |
| `is_active` | `bool` | No | `true` | Filtra por estado activo. |
| `page_number` | `int` | No | `1` | Número de página. Debe ser mayor a 0. |
| `page_size` | `int` | No | `10` | Tamaño de página. Debe ser mayor a 0. |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Si no es Administrator, se filtra por la sucursal del perfil del usuario.
3. Si es Administrator, puede filtrar por `branch_id`.
4. Se consulta el listado paginado de equipos activos.
5. Se devuelve un `PagedResponse<EquipmentDto>`.

---

## Respuestas

### ✅ 200 OK

```json
{
  "data": [
    {
      "equipment_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "equipment_brand": "Toyota",
      "equipment_model": "8FG25",
      "equipment_code": "EQ-001",
      "status": "Available",
      "type": "Forklift",
      "equipment_color": "Amarillo",
      "is_active": true,
      "gasoline": false,
      "diesel": true,
      "electric": false,
      "lpg": false,
      "branch_code": "SUC-001",
      "updated_by_user_name": "Admin",
      "updated_at": "2026-01-01T00:00:00Z"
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
  "detail": "Error de validación.",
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
| 200 | Listado obtenido exitosamente. |
| 400 | Parámetros inválidos o error de validación de acceso. |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `EquipmentType` | `Forklift=1`, `WheelLoader=2`, `Truck=3`, `Pickup=4`, `Conveyor=5`, `BrushCutter=6`, `Generator=7`, `PressureWasher=8`, `Blower=9`, `WaterPump=10` |
| `EquipmentStatus` | `Available=1`, `InUse=2`, `InMaintenance=3`, `OutOfService=4` |