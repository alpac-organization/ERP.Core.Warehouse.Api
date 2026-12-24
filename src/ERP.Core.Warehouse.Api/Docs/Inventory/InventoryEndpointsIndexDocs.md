# Índice Consolidado de Inventario (`ERP.Core.Warehouse.Api`)

Documentación unificada de todos los endpoints activos del módulo de Inventario (45 endpoints).

> **Prefijo base:** `/api/v1/companies/{company_id}/modules/{module_code}`  
> **Headers requeridos:** `Authorization: Bearer {token}`, `X-Api-Key: {api_key}`

---

## 1. Control de Stock (`InventoryStocksController`)
Ver detalle: [Existencias de Inventario](../InventoryStocks/InventoryStocksDocs.md)

| Método | Ruta | Descripción |
|:------:|------|-------------|
| `GET` | `/inventory-stock` | Lista existencias paginadas (`product_stock`) por sucursal, centro de costo y estado. |
| `PATCH` | `/inventory-stock/{inventory_stock_id}` | Actualiza stock mínimo, máximo y estado activo. |

---

## 2. Entradas de Inventario (`InventoryEntriesController`)
Ver detalle: [Listar](../InventoryEntries/GetInventoryEntriesDocs.md) · [Detalle](../InventoryEntries/GetInventoryEntryDetailDocs.md) · [Registrar](../InventoryEntries/RegisterInventoryEntryDocs.md) · [Anular](../InventoryEntries/AnnulInventoryEntryDocs.md)

| Método | Ruta | Descripción |
|:------:|------|-------------|
| `GET` | `/inventory-entries` | Lista entradas de inventario (compras y devoluciones). |
| `GET` | `/inventory-entries/{inventory_entry_id}/details` | Detalle completo de la entrada, ítems, evidencias y trazabilidad. |
| `POST` | `/inventory-entries/{inventory_entry_id}/register` | Confirma recepción física, actualiza `product_stock` y genera asiento en `kardex`. |
| `POST` | `/inventory-entries/{inventory_entry_id}/annul` | Anula entrada pendiente sin afectar stock ni Kardex. |

---

## 3. Solicitudes Unificadas de Salida — Insumos y Combustible (`InventoryOutputRequestsController`)
Ver detalle: [Solicitudes Unificadas de Salida](../InventoryOutputRequests/InventoryOutputRequestsDocs.md)

| Método | Ruta | Descripción |
|:------:|------|-------------|
| `GET` | `/inventory/output-requests` | Lista solicitudes unificadas filtrables por `request_type` (`Supply` \| `Fuel`), estado, área y centro de costo. |
| `GET` | `/inventory/output-requests/{request_id}/detail` | Detalle de la solicitud, ítems, equipo, km/horómetro y saldo retornable. |
| `POST` | `/inventory/output-requests` | Registra solicitud de insumos o combustible (valida equipo, km/horómetro y capacidad máxima de tanque). |
| `POST` | `/inventory/output-requests/{request_id}/approve` | Aprueba solicitud y genera salida pendiente en `inventory_outputs`. |
| `POST` | `/inventory/output-requests/{request_id}/decline` | Rechaza/anula solicitud sin generar salida ni movimiento en Kardex. |

---

## 4. Salidas / Despachos de Inventario (`InventoryOutputsController`)
Ver detalle: [Listar](../InventoryOutputs/GetInventoryOutputsDocs.md) · [Detalle](../InventoryOutputs/GetInventoryOutputDetailDocs.md) · [Iniciar](../InventoryOutputs/StartInventoryOutputDocs.md) · [Confirmar](../InventoryOutputs/ConfirmInventoryOutputDocs.md) · [Rechazar](../InventoryOutputs/RejectInventoryOutputDocs.md)

| Método | Ruta | Descripción |
|:------:|------|-------------|
| `GET` | `/inventory/inventory-outputs` | Lista despachos de inventario por estado y sucursal. |
| `GET` | `/inventory/inventory-outputs/{inventory_output_id}/detail` | Detalle del despacho, evidencias y devoluciones asociadas. |
| `POST` | `/inventory/inventory-outputs/{inventory_output_id}/start-dispatch` | Marca el despacho en progreso (`InProgress`). |
| `POST` | `/inventory/inventory-outputs/{inventory_output_id}/confirm-dispatch` | Confirma despacho, descuenta `product_stock` y registra `Exit` en `kardex`. |
| `POST` | `/inventory/inventory-outputs/{inventory_output_id}/reject-dispatch` | Rechaza el despacho en bodega sin afectar stock ni Kardex. |

---

## 5. Devoluciones de Inventario (`InventoryReturnsController`)
Ver detalle: [Devoluciones de Inventario](../InventoryReturns/InventoryReturnsDocs.md)

| Método | Ruta | Descripción |
|:------:|------|-------------|
| `GET` | `/inventory/inventory-returns` | Lista devoluciones con filtros por estado, motivo y resolución. |
| `GET` | `/inventory/inventory-returns/{inventory_return_id}/detail` | Detalle de la devolución ligada a `inventory_output_request_id` y sus ítems. |
| `POST` | `/inventory/inventory-returns` | Crea devolución sobre una solicitud de salida aprobada (`returned <= dispatched`). |
| `POST` | `/inventory/inventory-returns/{inventory_return_id}/review` | Aprueba o rechaza la solicitud de devolución. |
| `POST` | `/inventory/inventory-returns/{inventory_return_id}/receive` | Registra recepción física en bodega (`InTransit`). |
| `POST` | `/inventory/inventory-returns/{inventory_return_id}/resolve` | Resuelve la devolución (reingreso a stock vía `inventory_entries` + `kardex` `Returns`, reemplazo o nota de crédito). |

---

## 6. Levantamiento Físico Dinámico (`InventoryReportsController`)
Ver detalle: [Reportes de Inventario](../InventoryReports/InventoryReportsDocs.md)

| Método | Ruta | Descripción |
|:------:|------|-------------|
| `POST` | `/reports/physical-counts` | Inicia levantamiento físico (`Routine` \| `Surprise`) creando 1 línea por `product_stock`. |
| `GET` | `/reports/physical-counts` | Lista historial permanente de levantamientos físicos. |
| `GET` | `/reports/physical-counts/{physical_count_id}/lines` | Lista paginada de líneas del levantamiento (`system_stock`, `physical_stock`, `difference`). |
| `PATCH` | `/reports/physical-counts/{physical_count_id}/lines` | Registra conteo físico en vivo refrescando `system_stock` al instante (cálculo por delta sin bloquear bodega). |
| `DELETE` | `/reports/physical-counts/{physical_count_id}` | Cancela un levantamiento abierto (`Status = Cancelled`, conservando el historial en BD). |
| `GET` | `/reports/physical-counts/{physical_count_id}/pdf` | Descarga acta PDF del levantamiento físico. |

---

## 7. Ajustes de Inventario (`InventoryAdjustmentsController`)
Ver detalle: [Crear](../InventoryAdjustments/CreateAdjustmentRequestDocs.md) · [Listar](../InventoryAdjustments/GetAdjustmentRequestsDocs.md) · [Detalle](../InventoryAdjustments/GetAdjustmentRequestDetailsDocs.md) · [Revisar](../InventoryAdjustments/ReviewAdjustmentRequestDocs.md)

| Método | Ruta | Descripción |
|:------:|------|-------------|
| `POST` | `/reports/physical-counts/{physical_count_id}/lines/{physical_count_line_id}/adjustment-request` | Crea solicitud de ajuste por diferencia en línea (enviada a Gerencia; deducible colaborador deshabilitado temporalmente). |
| `GET` | `/inventory-adjustments` | Lista historial de solicitudes de ajuste con filtros por estado, concepto y código. |
| `GET` | `/inventory-adjustments/{adjustment_request_id}` | Detalle completo de una solicitud de ajuste. |
| `POST` | `/inventory-adjustments/{adjustment_request_id}/review` | Evaluación de Gerencia: aplica el **delta** directo en `product_stock` y registra `AdjustmentEntry`/`AdjustmentExit` en `kardex`. |

---

## 8. Movimientos de Kardex (`KardexMovementController`)
Ver detalle: [Movimientos de Kardex](../KardexMovement/KardexMovementDocs.md)

| Método | Ruta | Descripción |
|:------:|------|-------------|
| `GET` | `/kardex-movement` | Consulta paginada del libro mayor de Kardex con filtros por producto, movimiento, referencia y fechas. |
| `GET` | `/kardex-movement/{kardex_id}/details` | Detalle contable y trazabilidad de origen del asiento. |

---

## 9. Reportes de Inventario (`InventoryReportsController`)
Ver detalle: [Reportes de Inventario](../InventoryReports/InventoryReportsDocs.md)

| Método | Ruta | Descripción |
|:------:|------|-------------|
| `GET` | `/reports/stock-daily` | Existencias diarias por sucursal, área y centro de costo. |
| `GET` | `/reports/physical-count` | Vista de reporte de levantamiento físico. |
| `GET` | `/reports/inventory-period` | Inventario valorizado por período. |
| `GET` | `/reports/inventory-movements` | Reporte JSON de movimientos (entradas y salidas). |
| `GET` | `/reports/inventory-movements/pdf` | Reporte PDF de movimientos. |
| `GET` | `/reports/inventory-turnover` | Rotación de inventario (JSON). |
| `GET` | `/reports/inventory-turnover/pdf` | Rotación de inventario (PDF). |
| `GET` | `/reports/outputs-line-equipment` | Salidas por línea y equipo. |
| `GET` | `/reports/outputs-detail-by-equipment` | Detalle de salidas por equipo. |
| `GET` | `/reports/outputs-consolidated-by-equipment` | Consolidado de salidas por equipo. |
| `GET` | `/reports/kardex` | Reporte contable oficial de Kardex (PDF / Excel). |
