# Almacenes - Coordenadas de Posiciones

## Registrar Coordenadas de Posiciones (Lotes y Racks)

Endpoint para registrar o actualizar las coordenadas 3D (X, Y, Z, Rotación Y) de posiciones de lotes y/o racks dentro de una sección de un almacén.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/warehouses/{warehouse_id}/sections/{section_id}/coordinates` |
| **Descripción** | Permite registrar coordenadas para posiciones de lotes (`LotsPositions`) y/o posiciones de racks (`RackPositions`) en una sección. `warehouse_id` y `section_id` se toman de la ruta. El `target_type` define qué tipo de posiciones se están enviando. `user_id`, `company_id`, `module_code` se toman del token y la ruta. |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `warehouse_id` | `guid` | Sí | Identificador único del almacén. |
| `section_id` | `guid` | Sí | Identificador único de la sección. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `Authorization` | `Bearer {token}` | Sí |
| `Content-Type` | `application/json` | Sí |

---

## Request Body

| Parámetro | Tipo | Requerido | Descripción |
|-----------|------|-----------|-------------|
| `lot_id` | `guid` | No | Identificador del lote (opcional, para contexto). |
| `rack_id` | `guid` | No | Identificador del rack (opcional, para contexto). |
| `target_type` | `enum (CoordinateTargetType)` | **Sí** | Tipo de posiciones a registrar: `LotsPositions` (1) o `RackPositions` (2). |
| `lots_positions_information` | `array[LotsPositionsInformation]` | Sí* | Lista de coordenadas para posiciones de lotes. Requerido si `target_type = 1`. |
| `lots_positions_information[].lot_position_id` | `guid` | Sí | Identificador de la posición del lote. |
| `lots_positions_information[].position_x` | `decimal` | Sí | Coordenada X (horizontal). Máximo 6 decimales. |
| `lots_positions_information[].position_y` | `decimal` | Sí | Coordenada Y (vertical/altura). Máximo 6 decimales. |
| `lots_positions_information[].position_z` | `decimal` | Sí | Coordenada Z (profundidad). Máximo 6 decimales. |
| `lots_positions_information[].rotation_y` | `decimal` | Sí | Rotación en eje Y (grados). Entre 0 y 360. Máximo 6 decimales. |
| `rack_positions_information` | `array[RackPositionsInformation]` | Sí* | Lista de coordenadas para posiciones de racks. Requerido si `target_type = 2`. |
| `rack_positions_information[].rack_position_id` | `guid` | Sí | Identificador de la posición del rack. |
| `rack_positions_information[].position_x` | `decimal` | Sí | Coordenada X (horizontal). Máximo 6 decimales. |
| `rack_positions_information[].position_y` | `decimal` | Sí | Coordenada Y (vertical/altura). Máximo 6 decimales. |
| `rack_positions_information[].position_z` | `decimal` | Sí | Coordenada Z (profundidad). Máximo 6 decimales. |
| `rack_positions_information[].rotation_y` | `decimal` | Sí | Rotación en eje Y (grados). Entre 0 y 360. Máximo 6 decimales. |

\* Al menos uno de los dos arrays debe tener datos según el `targetType` seleccionado.

### `CoordinateTargetType`

| Valor | Nombre | Descripción |
|-------|--------|-------------|
| `1` | `LotsPositions` | Coordenadas para posiciones de lotes. |
| `2` | `RackPositions` | Coordenadas para posiciones de racks. |

### Ejemplo de Request (Lotes - `targetType: 1`)

```json
{
  "lot_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "target_type": 1,
  "lots_positions_information": [
    {
      "lot_position_id": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
      "position_x": 10.50,
      "position_y": 0.00,
      "position_z": 5.25,
      "rotation_y": 0.00
    },
    {
      "lot_position_id": "3fa85f64-5717-4562-b3fc-2c963f66afa8",
      "position_x": 12.50,
      "position_y": 0.00,
      "position_z": 5.25,
      "rotation_y": 90.00
    }
  ],
  "rack_positions_information": []
}
```

### Ejemplo de Request (Racks - `targetType: 2`)

```json
{
  "rack_id": "3fa85f64-5717-4562-b3fc-2c963f66afa9",
  "target_type": 2,
  "lots_positions_information": [],
  "rack_positions_information": [
    {
      "rack_position_id": "3fa85f64-5717-4562-b3fc-2c963f66afb0",
      "position_x": 0.00,
      "position_y": 0.00,
      "position_z": 0.00,
      "rotation_y": 0.00
    },
    {
      "rack_position_id": "3fa85f64-5717-4562-b3fc-2c963f66afb1",
      "position_x": 3.00,
      "position_y": 0.00,
      "position_z": 0.00,
      "rotation_y": 0.00
    }
  ]
}
```

---

## Respuestas

### 200 OK

Coordenadas registradas/actualizadas correctamente. Retorna `OkResult` sin cuerpo (o `true` según implementación).

### 400 Bad Request

Validaciones de entrada: `targetType` inválido, arrays vacíos para el tipo seleccionado, posiciones no encontradas, sección no pertenece al almacén, sin permiso, etc. (`ErrorResponse`).

### 500 Internal Server Error

Error no controlado del servidor.