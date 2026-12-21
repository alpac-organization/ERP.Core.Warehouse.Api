# Rubros (Charge Items)

## Registrar Rubro

Endpoint para registrar un nuevo rubro dentro de una categoría de servicios.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items` |
| **Descripción** | Registra un nuevo rubro. Requiere autenticación con token. Solo roles Administrator y Manager. |
| **Tags** | `Rubros` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `services_category_id` | `guid` | Sí | Identificador de la categoría de servicios. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `Authorization` | `Bearer {token}` | Sí |
| `X-Api-Key` | `{api_key}` | Sí |
| `Content-Type` | `application/json` | Sí |

---

## Request Body

| Campo | Tipo | Requerido | Descripción |
|-------|------|-----------|-------------|
| `code` | `string` | Sí | Código del rubro. Máximo 15 caracteres. |
| `name` | `string` | Sí | Nombre del rubro. Máximo 150 caracteres. |
| `description` | `string` | No | Descripción. Máximo 500 caracteres. |

```json
{
  "code": "RUB-001",
  "name": "Manejo de carga",
  "description": "Rubro de manejo de carga"
}
```

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica que el rol sea Administrator o Manager (`ERP:INVALID_ACCESS`).
3. Se verifica que la categoría de servicios exista (`ERP:SERVICES_CATEGORY_NOT_FOUND`).
4. Se verifica que no exista otro rubro con el mismo código en la categoría (`ERP:CHARGE_ITEM_DUPLICATED`).
5. Se registra el nuevo rubro.
6. Se devuelve el `ChargeItemIdResult`.

---

## Respuestas

### ✅ 201 Created

```json
{
  "charge_item_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "El código del rubro ya existe en esta categoría.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 404 Not Found

```json
{
  "typeError": "NotFoundError",
  "title": "Not Found",
  "status": 404,
  "detail": "La categoría de servicio no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/services-categories/{services_category_id}/charge-items",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 201 | Rubro registrado exitosamente. |
| 400 | Datos inválidos, rol no permitido (`ERP:INVALID_ACCESS`) o código duplicado (`ERP:CHARGE_ITEM_DUPLICATED`). |
| 404 | Categoría de servicios no encontrada (`ERP:SERVICES_CATEGORY_NOT_FOUND`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.