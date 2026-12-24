# Movimientos de Kardex (`KardexMovement`)

Libro mayor contable inmutable de entradas, salidas, devoluciones y ajustes de inventario.

---

## 1. Listar Movimientos de Kardex

### Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/kardex-movement` |
| **Descripción** | Lista paginada de movimientos de Kardex con filtros por producto, tipo de movimiento, tipo de referencia y fechas. |
| **Tags** | `Inventario - Kardex` |

### Parámetros de Consulta (Query Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `product_id` | `guid` | No | Filtra por producto específico. |
| `movement_type` | `KardexMovementType` | No | `Buys`, `Exit`, `Returns`, `InitialKardex`, `AdjustmentEntry`, `AdjustmentExit`. |
| `reference_type` | `ReferenceType` | No | `None`, `FT`, `BL`, `RQ`, `AJ`. |
| `start_date` / `end_date` | `date` | No | Rango de fechas de transacción. |
| `page_number` / `page_size` | `int` | No | Paginación. |

---

## 2. Detalle de Movimiento de Kardex

### Información General

| Campo | Valor |
|-------|-------|
| **Método** | `GET` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/kardex-movement/{kardex_id}/details` |
| **Descripción** | Devuelve el detalle contable completo del asiento (unidades, saldo resultante, costo unitario, costo promedio y documento origen exclusivo). |

### Regla de Exclusividad de Origen

Cada asiento de `kardex` tiene a lo sumo un origen poblado (`ck_kardex_single_source`):
- `inventory_entry_id` → Compras (`Buys`) o Devoluciones (`Returns`).
- `inventory_output_id` → Salidas (`Exit`).
- `inventory_adjustment_request_id` → Ajustes (`AdjustmentEntry` / `AdjustmentExit`).
