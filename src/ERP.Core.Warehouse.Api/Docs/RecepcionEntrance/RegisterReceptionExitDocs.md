# Recepción de Entrada (Control de Acceso)

## Registrar Salida de Recepción

Endpoint para registrar la salida de una recepción de entrada (vehículo y/o contenedor).

## Información General

| Campo | Valor |
|-------|-------|
| **Método** | `POST` |
| **Endpoint** | `/api/v1/companies/{company_id}/modules/{module_code}/reception-entrances/{reception_entrance_id}/exit` |
| **Descripción** | Registra la salida de una recepción. Requiere autenticación con token. Roles permitidos: Administrator, Supervisor, Manager, Operator. |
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
| `Content-Type` | `application/json` | Sí |

---

## Request Body

| Campo | Tipo | Requerido | Descripción |
|-------|------|-----------|-------------|
| `exit_target` | `string` | Condicional | Destino de salida: `Vehicle`, `Container` o `Both`. Obligatorio para Container/ReeferCargo; para Van/Vehicle se asume `Vehicle`. |
| `exit_at` | `datetime` | No | Fecha/hora de salida (hora local Nicaragua). Si no se envía, se usa la hora actual. |

```json
{
  "exit_target": "Vehicle",
  "exit_at": "2026-01-01T14:30:00"
}
```

---

## Flujo del Handler

1. Se valida el acceso del usuario (`ValidateAccessAsync`).
2. Se verifica que el rol sea Administrator, Supervisor, Manager u Operator (`ERP:INVALID_ACCESS`).
3. Se verifica que la recepción exista (`ERP:NOT_FOUND_RECEPTION`).
4. Se verifica que el transporte exista (`ERP:NOT_FOUND_TRANSPORT`).
5. Si el transporte es Container/ReeferCargo y no se envía `exit_target`, se lanza `ERP:EXIT_TARGET_REQUIRED`.
6. Si el transporte es Van/Vehicle y se envía un `exit_target` inválido, se lanza `ERP:INVALID_EXIT_TARGET`.
7. Se verifica que no se haya registrado salida previamente (`ERP:EXIT_ALREADY_REGISTERED`).
8. Se registra la salida (VehicleExit y/o ContainerExit según el target).
9. Se devuelve `OkResult` (200).

---

## Respuestas

### ✅ 200 OK

### ❌ 400 Bad Request

```json
{
  "typeError": "ValidationError",
  "title": "Bad Request",
  "status": 400,
  "detail": "La recepción no existe.",
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/reception-entrances/{reception_entrance_id}/exit",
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
  "instance": "/api/v1/companies/{company_id}/modules/{module_code}/reception-entrances/{reception_entrance_id}/exit",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

---

## Códigos de Estado

| Código | Descripción |
|--------|-------------|
| 200 | Salida registrada exitosamente. |
| 400 | Rol no permitido (`ERP:INVALID_ACCESS`), recepción no encontrada (`ERP:NOT_FOUND_RECEPTION`), transporte no encontrado (`ERP:NOT_FOUND_TRANSPORT`), target requerido (`ERP:EXIT_TARGET_REQUIRED`), target inválido (`ERP:INVALID_EXIT_TARGET`), o salida ya registrada (`ERP:EXIT_ALREADY_REGISTERED`). |
| 500 | Error interno del servidor. |

---

## Catálogos de Enums Utilizados

| Enum | Valores |
|------|---------|
| `TransportUnit` | `Container=1`, `Van=2`, `ReeferCargo=3`, `Vehicle=4` |