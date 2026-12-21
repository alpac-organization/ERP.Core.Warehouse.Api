# Devoluciones de Inventario (Inventory Returns)

Documentación consolidada de los endpoints de devoluciones de inventario.

## Endpoints

- `GET /api/v1/companies/{company_id}/modules/{module_code}/inventory/inventory-returns`
- `GET /api/v1/companies/{company_id}/modules/{module_code}/inventory/inventory-returns/{inventory_return_id}/detail`
- `POST /api/v1/companies/{company_id}/modules/{module_code}/inventory/inventory-returns`
- `POST /api/v1/companies/{company_id}/modules/{module_code}/inventory/inventory-returns/{inventory_return_id}/review`
- `POST /api/v1/companies/{company_id}/modules/{module_code}/inventory/inventory-returns/{inventory_return_id}/receive`
- `POST /api/v1/companies/{company_id}/modules/{module_code}/inventory/inventory-returns/{inventory_return_id}/resolve`

## Notas

- Todos los endpoints requieren autenticación con token (`Authorization: Bearer {token}`).
- La creación devuelve `201 Created` con `{ inventory_return_id }`.
- Las operaciones de revisión/recepción/resolución devuelven `204 No Content`.

## Códigos de Estado Comunes

| Código | Descripción |
|--------|-------------|
| 200 | Operación exitosa. |
| 201 | Devolución creada exitosamente. |
| 204 | Operación sin contenido. |
| 400 | Parámetros inválidos. |
| 404 | Devolución no encontrada. |
| 500 | Error interno del servidor. |
