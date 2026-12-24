# Documentación de la API — ERP.Core.Warehouse.Api

Índice de toda la documentación de endpoints, organizada por módulo.

## Módulos documentados

### Agencias
- [Listar Agencias](Agencies/GetAgenciesDocs.md)
- [Registrar Agencia](Agencies/RegisterAgencyDocs.md)

### Asignaciones
- [Crear Asignación](Assignments/CreateAssignmentsDocs.md)
- [Listar Asignaciones](Assignments/GetAssignmentsDocs.md)
- [Detalle de Asignación](Assignments/GetAssignmentDetailsDocs.md)
- [Actualizar Asignación](Assignments/UpdateAssignmentsDocs.md)
- [Eliminar Asignación](Assignments/DeleteAssignmentsDocs.md)
- [Iniciar Tarea](Assignments/StartTaskDocs.md)
- [Finalizar Tarea](Assignments/FinishTaskDocs.md)
- [Enviar a Descarga](Assignments/SendToUnloadingDocs.md)
- [Asignar Colaboradores](Assignments/AssignCollaboratorsDocs.md)
- [Listar Colaboradores](Assignments/GetAssignmentCollaboratorsDocs.md)
- [Eliminar Colaborador](Assignments/DeleteAssignmentCollaboratorsDocs.md)
- [Asignar Mercancía a Ubicación Designada](Assignments/AssignMerchandiseDesignatedLocationDocs.md) *(nuevo)*
- [Actualizar Recursos de Asignación](Assignments/UpdateAssignmentResourcesDocs.md)
- [Detalle de Ubicación de Mercancía por Código](Assignments/GetMerchandiseLocationDetailsDocs.md) *(nuevo)*
- [Detalle de Posición](Assignments/PositionDetailDocs.md)

### Aduanas
- [Listar Aduanas](CustomBranches/GetCustomsBranchesDocs.md)

### Clientes
- [Listar Clientes](Customers/GetCustomersDocs.md)
- [Detalle de Cliente](Customers/GetCustomerDetailDocs.md)
- [Registrar Cliente](Customers/RegisterCustomerDocs.md)
- [Actualizar Cliente](Customers/PatchCustomerDocs.md)
- [Eliminar Cliente](Customers/DeleteCustomerDocs.md)

### Categorías de Servicios
- [Listar Categorías](ServicesCategories/GetServicesCategoriesDocs.md)
- [Registrar Categoría](ServicesCategories/RegisterServicesCategoryDocs.md)
- [Eliminar Categoría](ServicesCategories/DeleteServicesCategoryDocs.md)

### Equipos
- [Listar Equipos](Equipment/GetEquipmentsDocs.md)
- [Registrar Equipo](Equipment/RegisterEquipmentDocs.md)
- [Actualizar Equipo](Equipment/PatchEquipmentDocs.md)

### Básculas
- [Obtener Peso de Báscula](Scales/GetWeightFromScaleDocs.md)

### Rubros (Charge Items)
- [Listar Rubros](ChargeItems/GetChargeItemsDocs.md)
- [Registrar Rubro](ChargeItems/RegisterChargeItemDocs.md)
- [Eliminar Rubro](ChargeItems/DeleteChargeItemDocs.md)

### Tarifas (Rates)
- *(pendiente de documentar)*

### Maquinaria
- ⚠️ [Listar Maquinarias](Machinery/GetMachineriesDocs.md) — endpoint no expuesto como HTTP
- ⚠️ [Registrar Maquinaria](Machinery/RegisterMachineryDocs.md) — endpoint no expuesto como HTTP

### Mercaderías
- [Listar Mercaderías](Merchandises/GetMerchandisesDocs.md)
- [Registrar Mercadería](Merchandises/RegisterMerchandiseDocs.md)
- [Actualizar Mercadería](Merchandises/UpdateMerchandiseDocs.md)
- [Eliminar Mercadería](Merchandises/DeleteMerchandiseDocs.md)
- [Listar Presentaciones](Merchandises/GetMerchandisePresentationsDocs.md)
- [Registrar Presentaciones](Merchandises/RegisterMerchandisePresentationsDocs.md)
- [Actualizar Presentación](Merchandises/UpdateMerchandisePresentationDocs.md)
- [Eliminar Presentación](Merchandises/DeleteMerchandisePresentationDocs.md)

### Salidas de Inventario
- [Listar Salidas](InventoryOutputs/GetInventoryOutputsDocs.md)
- [Detalle de Salida](InventoryOutputs/GetInventoryOutputDetailDocs.md)
- [Iniciar Despacho](InventoryOutputs/StartInventoryOutputDocs.md)
- [Confirmar Despacho](InventoryOutputs/ConfirmInventoryOutputDocs.md)
- [Rechazar Despacho](InventoryOutputs/RejectInventoryOutputDocs.md)

### Ajustes de Inventario
- [Crear Solicitud de Ajuste](InventoryAdjustments/CreateAdjustmentRequestDocs.md)
- [Listar Solicitudes de Ajuste](InventoryAdjustments/GetAdjustmentRequestsDocs.md)
- [Detalle de Solicitud de Ajuste](InventoryAdjustments/GetAdjustmentRequestDetailsDocs.md)
- [Revisar Solicitud de Ajuste](InventoryAdjustments/ReviewAdjustmentRequestDocs.md)

### Entradas de Inventario
- [Listar Entradas](InventoryEntries/GetInventoryEntriesDocs.md)
- [Detalle de Entrada](InventoryEntries/GetInventoryEntryDetailDocs.md)
- [Registrar Entrada](InventoryEntries/RegisterInventoryEntryDocs.md)
- [Anular Entrada](InventoryEntries/AnnulInventoryEntryDocs.md)

### Solicitudes Unificadas de Salida (Insumos y Combustible)
- [Solicitudes Unificadas de Salida](InventoryOutputRequests/InventoryOutputRequestsDocs.md) *(unificado — reemplaza SupplyRequests, FuelRequests y ReviewSupplyRequests)*

### Solicitudes Operativas de Inventario *(legacy)*
- [Listar Solicitudes](SupplyRequests/GetSupplyRequestsDocs.md)
- [Detalle de Solicitud](SupplyRequests/GetSupplyRequestDetailDocs.md)
- [Registrar Solicitud](SupplyRequests/RegisterSupplyRequestDocs.md)
- [Registrar Solicitud Manual](SupplyRequests/RegisterSupplyRequestManualDocs.md)

### Revisión de Solicitudes *(legacy)*
- [Aprobar Solicitud](ReviewSupplyRequests/ApproveSupplyRequestDocs.md)
- [Rechazar Solicitud](ReviewSupplyRequests/DeclineSupplyRequestDocs.md)

### Combustible *(legacy)*
- [Listar Solicitudes de Combustible](FuelRequests/GetFuelRequestsDocs.md)
- [Detalle de Solicitud de Combustible](FuelRequests/GetFuelRequestDetailDocs.md)
- [Registrar Solicitud de Combustible](FuelRequests/RegisterFuelRequestDocs.md)

### Recepción de Entrada
- [Crear Recepción](RecepcionEntrance/CreateReceptionEntranceDocs.md)
- [Listar Recepciones](RecepcionEntrance/GetReceptionEntrancesDocs.md)
- [Detalle de Recepción](RecepcionEntrance/GetReceptionEntranceDetailsDocs.md)
- [Actualizar Recepción](RecepcionEntrance/UpdateReceptionEntranceDocs.md)
- [Eliminar Recepción](RecepcionEntrance/DeleteReceptionEntranceDocs.md)
- [Registrar Salida](RecepcionEntrance/RegisterReceptionExitDocs.md)

### Almacenes (Warehouses)
- [Listar Almacenes](Warehouses/GetWarehousesDocs.md)
- [Detalle de Almacén](Warehouses/GetWarehouseByIdDocs.md)
- [Capacidades de Almacén](Warehouses/GetWarehouseCapacitiesDocs.md)
- [Registrar Almacén](Warehouses/RegisterWarehouseDocs.md)
- [Actualizar Almacén](Warehouses/UpdateWarehouseDocs.md)

### Secciones
- [Listar Secciones](WarehouseSections/GetSectionsDocs.md)
- [Detalle de Sección](WarehouseSections/GetSectionDetailsDocs.md)
- [Registrar Sección](WarehouseSections/RegisterSectionDocs.md)
- [Actualizar Sección](WarehouseSections/UpdateSectionDocs.md)
- [Actualizar Layout](WarehouseSections/UpdateSectionLayoutDocs.md)
- [Eliminar Sección](WarehouseSections/DeleteSectionDocs.md)
- [Registrar Coordenadas](WarehouseSections/RegisterCoordinatesDocs.md)

### Tramos (Lots)
- [Listar Tramos por Sección](WarehouseLots/GetLotsBySectionDocs.md)
- [Layout de Tramos](WarehouseLots/GetLotLayoutDocs.md) *(pendiente)*
- [Registrar Tramos](WarehouseLots/RegisterLotsDocs.md)
- [Capacidades de Tramo](WarehouseLots/GetLotCapacitiesDocs.md)
- [Actualizar Tramo](WarehouseLots/UpdateLotDocs.md)
- [Eliminar Tramo](WarehouseLots/DeleteLotDocs.md)
- [Coordenadas de Tramo](WarehouseLots/GetLotCoordinatesDocs.md)
- [Registrar Coordenadas de Tramo](WarehouseLots/CreateLotCoordinatesDocs.md)
- [Actualizar Coordenadas de Tramo](WarehouseLots/PatchLotCoordinatesDocs.md)

### Racks
- [Listar Racks por Sección](WarehouseRacks/GetRacksBySectionDocs.md)
- [Detalle de Rack](WarehouseRacks/GetRackDetailsDocs.md)
- [Registrar Racks (Masivo)](WarehouseRacks/RegisterRacksDocs.md)
- [Actualizar Rack](WarehouseRacks/UpdateRackDocs.md)
- [Eliminar Rack](WarehouseRacks/DeleteRackDocs.md)

### Posiciones
- [Listar Posiciones](WarehousePositions/GetPositionsDocs.md)

### Órdenes Operativas
- [Listar Órdenes Operativas](OperationalOrders/GetOperationalOrdersDocs.md)
- [Detalle de Orden Operativa](OperationalOrders/GetOperationalOrderDetailsDocs.md)
- [Actualizar Información de Recepción](OperationalOrders/PatchOperationalOrderInformationDocs.md)

### Solicitudes de Compra
- [Registrar Solicitud](PurchaseRequests/RegisterPurchaseRequestDocs.md)
- [Listar Solicitudes](PurchaseRequests/GetPurchaseRequestsDocs.md)
- [Detalle de Solicitud](PurchaseRequests/GetPurchaseRequestDetailsDocs.md)
- [Productos de Solicitud](PurchaseRequests/GetPurchaseRequestProductsDocs.md)
- [Procesar Solicitud](PurchaseRequests/ProcessPurchaseRequestDocs.md)
- [Eliminar Solicitud](PurchaseRequests/DeletePurchaseRequestDocs.md)
- [Enviar a Revisión Contable](PurchaseRequests/SendPurchaseRequestToReviewDocs.md)
- [Actualizar Solicitud](PurchaseRequests/UpdatePurchaseRequestDocs.md)
- [Anular Solicitud](PurchaseRequests/AnnulPurchaseRequestDocs.md)
- [Reporte de Tiempos (PDF)](PurchaseRequests/GetPurchaseRequestTimingsReportPdfDocs.md)
- [Reporte Mensual](PurchaseRequests/GetMonthlyPurchaseReportDocs.md)

### Órdenes de Compra
- [Órdenes de Compra](PurchaseOrders/PurchaseOrdersDocs.md) *(consolidado)*

### Cotizaciones
- [Registrar Cotización](PurchaseRequests/RegisterQuotationDocs.md)
- [Actualizar Cotización](PurchaseRequests/UpdateQuotationDocs.md)
- [Aceptar Cotización para Compra](PurchaseRequests/AcceptQuotationForPurchaseDocs.md)

### Revisiones Contables
- [Listar Revisiones Contables](PurchaseRequests/GetRequisitionAccountingReviewsDocs.md)
- [Detalle de Revisión Contable](PurchaseRequests/GetRequisitionAccountingReviewDetailsDocs.md)
- [Enviar a Revisión de Gerencia](PurchaseRequests/SendPurchaseRequestToManagementReviewDocs.md)
- [Anular Revisión Contable](PurchaseRequests/AnnulAccountingReviewDocs.md)

### Revisiones de Gerencia
- [Listar Revisiones de Gerencia](PurchaseRequests/GetRequisitionManagementReviewsDocs.md)
- [Detalle de Revisión de Gerencia](PurchaseRequests/GetRequisitionManagementReviewsDetailsDocs.md)
- [Anular Revisión de Gerencia](PurchaseRequests/AnnulManagementReviewDocs.md)

### Órdenes de Servicio
- [Crear Orden de Servicio](ServiceOrders/CreateServiceOrderDocs.md) *(pendiente)*
- [Listar Órdenes de Servicio](ServiceOrders/GetServiceOrdersDocs.md) *(pendiente)*
- [Detalle de Orden de Servicio](ServiceOrders/GetServiceOrderDetailsDocs.md) *(pendiente)*

### Inventario
- [Índice Consolidado de Endpoints de Inventario (45 endpoints)](Inventory/InventoryEndpointsIndexDocs.md)
- [Movimientos de Kardex](KardexMovement/KardexMovementDocs.md)
- [Reportes de Inventario](InventoryReports/InventoryReportsDocs.md)
- [Devoluciones de Inventario](InventoryReturns/InventoryReturnsDocs.md)
- [Existencias de Inventario](InventoryStocks/InventoryStocksDocs.md)

---

## Notas

- Los archivos marcados como *(pendiente)* aún no han sido creados.
- Los archivos marcados con ⚠️ documentan funcionalidad que no está expuesta como endpoint HTTP.
- La documentación sigue el esquema: `# Módulo` → `## Endpoint` → tabla Información General → Path Params → Headers → Query Params → Request Body → Flujo del Handler → Respuestas → Códigos de Estado → Enums.