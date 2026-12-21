# Reportes de Inventario (Inventory Reports)

Documentación consolidada de los endpoints de reportes de inventario.

## Endpoints

- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/stock-daily`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/physical-count`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/inventory-period`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/inventory-movements`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/inventory-movements/pdf`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/inventory-turnover`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/inventory-turnover/pdf`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/outputs-line-equipment`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/outputs-detail-by-equipment`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/outputs-consolidated-by-equipment`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/kardex`
- `POST /api/v1/companies/{company_id}/modules/{module_code}/reports/physical-counts`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/physical-counts`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/physical-counts/{physical_count_id}/lines`
- `PATCH /api/v1/companies/{company_id}/modules/{module_code}/reports/physical-counts/{physical_count_id}/lines`
- `DELETE /api/v1/companies/{company_id}/modules/{module_code}/reports/physical-counts/{physical_count_id}`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/reports/physical-counts/{physical_count_id}/pdf`

## Notas

- Todos los endpoints requieren autenticación con token (`Authorization: Bearer {token}`).
- Los parámetros de consulta varían por endpoint; consultar el controlador `InventoryReportsController` para el detalle.
- Los reportes PDF devuelven `FileContentResult` con `Content-Type: application/pdf`.
- Los reportes de conteo físico permiten crear, listar, actualizar líneas y cancelar conteos.

## Códigos de Estado Comunes

| Código | Descripción |
|--------|-------------|
| 200 | Operación exitosa. |
| 400 | Parámetros inválidos. |
| 500 | Error interno del servidor. |
