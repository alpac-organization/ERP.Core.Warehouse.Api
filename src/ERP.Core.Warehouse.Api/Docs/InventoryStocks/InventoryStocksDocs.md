# Existencias de Inventario (Inventory Stocks) . 

Documentación consolidada de los endpoints de existencias de inventario.

## Endpoints

- `GET /api/v1/companies/{company_id}/modules/{module_code}/inventory-stock`
- `PATCH /api/v1/companies/{company_id}/modules/{module_code}/inventory-stock/{inventory_stock_id}`

## Notas

- Todos los endpoints requieren autenticación con token (`Authorization: Bearer {token}`).
- El listado soporta filtros por código/nombre de producto, categoría, tipo (combustible/material), sucursal y centro de costo.
- El PATCH permite actualizar parcialmente una existencia.

## Códigos de Estado Comunes

| Código | Descripción |
|--------|-------------|
| 200 | Operación exitosa. |
| 400 | Parámetros inválidos. |
| 404 | Existencia no encontrada. |
| 500 | Error interno del servidor. |
