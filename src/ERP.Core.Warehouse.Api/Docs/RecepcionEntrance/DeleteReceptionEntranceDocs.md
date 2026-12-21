# Recepción de Entrada (Control de Acceso)

## Eliminar Recepción de Entrada

Endpoint para eliminar (soft-delete) una recepción de entrada.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `DELETE` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/reception-entrances/{reception_entrance_id}` |
| **Descripción** | Elimina (soft-delete) una recepción de entrada. Requiere autenticación con token. Roles permitidos: Administrator, Manager, Supervisor. |
| **Tags** | `Control de Acceso` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |
| `reception_entrance_id` | `guid` | Sí | Identificador de la recepción de entrada. |

---

## Headers

| Header | Valor | Requerido |
|--------|-------|-----------|
| `Authorization` | `Bearer {token}` | Sí |
| `X-Api-Key` | `{api_key}` | Sí |

---

## Request Body

No aplica.

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica que el rol sea Administrator, Manager o Supervisor (`ERP:INVALID_ACCESS`).
3. Se verifica que la recepción exista (`ERP:NOT_FOUND_RECEPTION`).
4. Se verifica que la recepción no haya avanzado en el flujo (salida registrada o OP avanzada) (`ERP:RECEPTION_DELETE_NOT_ALLOWED`).
5. Se realiza soft-delete de la recepción, transporte y OPs asociadas.

---

## Respuestas

### ✅ 200 OK

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "No se puede eliminar la recepción porque ya avanzó en el flujo.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/reception-entrances/{reception_entrance_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### ❌ 404 Not Found

```json
{
  "typeError": "NotFoundError",
  "title": "Not Found",
  "status": 404,
  "detail": "Recepción no encontrada.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/reception-entrances/{reception_entrance_id}",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/reception-entrances/{reception_entrance_id}",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Recepción eliminada exitosamente. |
| 400 | Rol no permitido (`ERP:INVALID_ACCESS`) o recepción avanzó en el flujo (`ERP:RECEPTION_DELETE_NOT_ALLOWED`). |
| 404 | Recepción no encontrada (`ERP:NOT_FOUND_RECEPTION`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.