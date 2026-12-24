# Solicitudes Unificadas de Salida de Inventario (`InventoryOutputRequests`)

Controlador unificado que reemplaza los endpoints anteriores de `SupplyRequests`, `FuelRequests` y `ReviewSupplyRequests` sobre la tabla `inventory_outputs_request` + `inventory_outputs_request_items`.

---

## 1. Listar Solicitudes de Salida

### Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/inventory/output-requests` |
| **Descripción** | Lista paginada de solicitudes de insumos (`Supply`) y combustible (`Fuel`) con área, centro de costo y estado. |
| **Tags** | `Inventario - Solicitudes de Salida` |

### Parámetros de Consulta (Query Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `request_type` | `OutputRequestType` | No | `Supply` (1) o `Fuel` (2). Si se omite devuelve ambos tipos. |
| `status` | `OutflowStatus` | No | Filtro por estado de la solicitud. |
| `code` | `string` | No | Búsqueda por código (`RQ` / `BL`). |
| `page_number` | `int` | No | Página (por defecto `1`). |
| `page_size` | `int` | No | Tamaño de página (por defecto `10`). |

---

## 2. Detalle de Solicitud de Salida

### Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/inventory/output-requests/{request_id}/detail` |
| **Descripción** | Devuelve el detalle completo de la solicitud, ítems, equipo asignado, lecturas de km/horómetro, devuelto y saldo retornable. |

---

## 3. Registrar Solicitud de Salida (Insumos o Combustible)

### Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/inventory/output-requests` |
| **Descripción** | Crea una solicitud unificada (`Supply` o `Fuel`) y devuelve el código generado (`RQ` / `BL`). |

### Validaciones de Negocio

- **Repuestos con uso operativo (`ReasonUse.Operation`):** `equipment_id` es obligatorio.
- **Combustible (`OutputRequestType.Fuel` o ítems de categoría combustible):**
  - `equipment_id` obligatorio.
  - Valida capacidad máxima del tanque del equipo (`ERP:TANK_CAPACITY_EXCEEDED`).
  - Exige lectura única de kilometraje (`mileage_km`) u horómetro (`engine_hours`) según configuración del equipo.

---

## 4. Aprobar Solicitud de Salida

### Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/inventory/output-requests/{request_id}/approve` |
| **Respuesta** | `204 No Content` |
| **Descripción** | Aprueba la solicitud y crea el despacho pendiente en `inventory_outputs` (`UNIQUE inventory_output_request_id`). |

---

## 5. Rechazar / Anular Solicitud de Salida

### Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/inventory/output-requests/{request_id}/decline` |
| **Respuesta** | `204 No Content` |
| **Descripción** | Marca la solicitud como rechazada/anulada sin generar salida ni movimiento en `kardex`. |
