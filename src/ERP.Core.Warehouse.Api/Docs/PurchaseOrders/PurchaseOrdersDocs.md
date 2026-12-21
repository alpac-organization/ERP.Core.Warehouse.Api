# Órdenes de Compra (Purchase Orders)

Documentación consolidada de los endpoints de órdenes de compra.

## Endpoints

- `GET /api/v1/companies/{company_id}/modules/{module_code}/purchase-orders`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/purchase-orders/{purchase_order_id}/details`
- `POST /api/v1/companies/{company_id}/modules/{module_code}/purchase-orders/{requisition_management_review_id}/process`
- `POST /api/v1/companies/{company_id}/modules/{module_code}/purchase-orders/{purchase_order_id}/process-order`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/purchase-orders/{purchase_order_id}/document-generator`

## Notas

- Todos los endpoints requieren autenticación con token (`Authorization: Bearer {token}`).
- El listado soporta filtros por área, sucursal, nivel de prioridad, estado y código de solicitud de compra.
- El procesamiento de orden devuelve `bool`; la confirmación devuelve `ConfirmPurchaseOrderResultDto`.
- El generador de documento devuelve un objeto con el documento generado.

## Códigos de Estado Comunes

| Código | Descripción |
|--------|-------------|
| 200 | Operación exitosa. |
| 400 | Parámetros inválidos. |
| 404 | Orden de compra no encontrada. |
| 500 | Error interno del servidor. |
