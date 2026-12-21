# Agencias

## Registrar Agencia

Endpoint para registrar una nueva agencia en el catálogo global, validando acceso a la compañía y módulo.

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/agencies` |
| **Descripción** | Registra una nueva agencia en el catálogo global. Requiere autenticación con token. La compañía y el módulo se usan para validar el acceso. |
| **Tags** | `Agencias` |

---

## Parámetros de Ruta (Path Params)

| Parámetro | Tipo | Requerido | Descripción |
|:---------:|:----:|-----------|-------------|
| `company_id` | `guid` | Sí | Identificador único de la compañía. |
| `module_code` | `string` | Sí | Código del módulo dentro de la compañía. |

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
| `name` | `string` | Sí | Nombre de la agencia. Máximo 200 caracteres. |

```json
{
  "name": "Agencia Central"
}
```

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica que no exista otra agencia activa con el mismo nombre en el catálogo global (`ERP:AGENCY_DUPLICATED`).
3. Se registra la nueva agencia.
4. Se devuelve el `AgencyDto` creado.

---

## Respuestas

### ✅ 201 Created

```json
{
  "agency_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "name": "Agencia Central"
}
```

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "El nombre de la agencia es requerido.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/agencies",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/agencies",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 201 | Agencia registrada exitosamente. |
| 400 | Datos inválidos o agencia duplicada (`ERP:AGENCY_DUPLICATED`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

No aplica.