---
id: "001-orders-dispatch"
status: approved
owner: "Estefany"
updated: "2026-12-20"
---

# Feature 001: Gestión de Pedidos y Asignación de Rutas

## 1. Contexto y Objetivo de Negocio

- **Problema que resuelve:** Los operadores logísticos necesitan registrar pedidos y asignarlos a repartidores, mientras que los repartidores necesitan ver sus entregas asignadas y reportar su avance.
- **Valor para el usuario:** Centraliza el control de entregas entre el panel web administrativo y la aplicación móvil del conductor.
- **Dentro del alcance:** crear pedidos, listarlos con filtros, asignar o reasignar conductor, avanzar el estado de entrega, listar conductores activos.
- **Fuera del alcance:** login y registro de usuarios (ver 9.1), pagos, seguimiento en tiempo real, notificaciones, paginación de listados, alta, edición y activación/desactivación de conductores (los conductores de desarrollo y pruebas se cargan con un seeder explícito que solo corre en el entorno Development).

## 2. Actores y Permisos

| Rol | Puede hacer | No puede hacer |
|---|---|---|
| `Operator` | Crear pedidos, listar todos los pedidos, asignar/reasignar conductor, listar conductores activos | Avanzar el estado de entrega |
| `Driver` | Listar **sus** pedidos, avanzar el estado de **sus** pedidos | Crear pedidos, asignar, ver pedidos de otros conductores |

- **Autenticación:** JWT Bearer. Claims usados: `role` (`Operator` | `Driver`) y, para conductores, `driverId` (GUID del conductor).
- **Autorización por recurso:** un `Driver` solo ve y modifica pedidos cuyo `driverId` sea el de su token. Ante un pedido ajeno en `PATCH`, la respuesta es `404` (como si no existiera). Ante un `driverId` ajeno en el filtro del listado, `403`.

## 3. Modelo de Datos

| Entidad | Campo | Tipo | Reglas |
|---|---|---|---|
| Driver | `id` | GUID | Generado por el backend |
| Driver | `fullName` | texto | Obligatorio, 1–120 caracteres |
| Driver | `isActive` | booleano | Un conductor inactivo no puede recibir pedidos |
| Order | `id` | GUID | Generado por el backend |
| Order | `customerName` | texto | Obligatorio, 1–120 caracteres |
| Order | `deliveryAddress` | texto | Obligatorio, 1–250 caracteres |
| Order | `totalAmount` | decimal | Mayor que 0, máximo 2 decimales, hasta 9 999 999.99. Moneda implícita: PEN |
| Order | `status` | enum | `Pending`, `Assigned`, `InTransit`, `Delivered` |
| Order | `driverId` | GUID, nulo | Nulo mientras el pedido está `Pending` |
| Order | `createdAt` | fecha UTC | Asignada por el backend al crear |

**Transiciones permitidas:** `Pending → Assigned → InTransit → Delivered`. Además, `Assigned → Assigned` (reasignación a otro conductor, ver 9.2).

## 4. Reglas de Negocio (RN)

| ID | Regla estricta | Si se incumple |
|---|---|---|
| RN-01 | Todo pedido se crea con estado `Pending` y `driverId` nulo | — |
| RN-02 | Solo se asigna un pedido `Pending` o `Assigned` a un conductor existente y activo. No se puede asignar ni reasignar un pedido `InTransit` o `Delivered`. Se evalúa en este orden: pedido existe, conductor existe, estado del pedido, conductor activo. Asignar un pedido al conductor que ya lo tiene es válido (resultado idempotente) | Pedido inexistente: 404 `order.not_found`. Conductor inexistente: 404 `driver.not_found`. Conductor inactivo: 409 `driver.inactive`. Pedido `InTransit`/`Delivered`: 409 `order.assign_not_allowed` |
| RN-03 | El conductor avanza el estado solo en este orden estricto: `Assigned → InTransit → Delivered`. Cualquier otro salto (incluido repetir el estado actual) se rechaza | Salto inválido: 409 `order.invalid_transition`. Estado desconocido: 400 con `errors` |
| RN-04 | Ni Angular ni Flutter validan transiciones de negocio; el backend es la fuente de verdad y responde `ProblemDetails` | — |
| RN-05 | Dos modificaciones simultáneas del mismo pedido no se pisan: la que llega tarde se rechaza | 409 `order.concurrency_conflict` |
| RN-06 | Los datos del request se validan (longitudes, `totalAmount > 0`, GUID válidos) | 400 `validation.failed` con `errors` por campo |
| RN-07 | Un `Driver` solo opera sobre pedidos asignados a él (ver sección 2). Un token con rol `Driver` cuyo claim `driverId` falte o no sea un GUID válido se rechaza: nunca equivale a "sin filtro" | `PATCH` ajeno: 404 `order.not_found`. Filtro ajeno: 403 `auth.forbidden`. `driverId` ausente o inválido en el token: 403 `auth.forbidden` |

RN-05 usa el `xmin` de PostgreSQL como token interno de concurrencia optimista de EF Core. El contrato de la API no expone `xmin` ni utiliza ETag/`If-Match`; Angular y Flutter no reciben ni envían un token de versión. Ante dos modificaciones simultáneas, el `UnitOfWork` traduce `DbUpdateConcurrencyException` a `Error Conflict` y la API responde `409 order.concurrency_conflict`. ETag/`If-Match` queda fuera de esta feature.

## 5. Contratos de API (Backend .NET 10)

Convenciones: `/api/v1`, JSON `camelCase`, IDs GUID, fechas ISO 8601 UTC, enums como string, errores `ProblemDetails` (RFC 9457) con las extensiones `code` y, en validaciones, `errors`.

**Autenticación y autorización:** sin token válido → 401 `auth.unauthorized`; rol insuficiente o filtro ajeno → 403 `auth.forbidden`. Ambos como `ProblemDetails`.

**Paginación:** no (ver 9.4). **Orden por defecto del listado:** `createdAt` descendente.

### 5.1 Crear Pedido — `POST /api/v1/orders`

- **Autorización:** `Operator`
- **Request DTO:**

```json
{
  "customerName": "Juan Pérez",
  "deliveryAddress": "Av. Larco 123, Miraflores",
  "totalAmount": 150.50
}
```

- **Response Success (201 Created, con header `Location`):**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "customerName": "Juan Pérez",
  "deliveryAddress": "Av. Larco 123, Miraflores",
  "totalAmount": 150.50,
  "status": "Pending",
  "driverId": null,
  "createdAt": "2026-11-28T18:00:00Z"
}
```

- **Errores:** `400 validation.failed` (RN-06).

### 5.2 Listar Pedidos — `GET /api/v1/orders?status={opcional}&driverId={opcional}`

- **Autorización:** `Operator` (cualquier filtro) o `Driver` (solo sus pedidos; si no envía `driverId`, el backend usa el de su token).
- **Response Success (200 OK):**

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "customerName": "Juan Pérez",
    "deliveryAddress": "Av. Larco 123, Miraflores",
    "totalAmount": 150.50,
    "status": "Assigned",
    "driverId": "fa85f645-7174-4562-b3fc-2c963f66afa6",
    "createdAt": "2026-11-28T18:00:00Z"
  }
]
```

- **Errores:** `400 validation.failed` (`status` desconocido o `driverId` no GUID), `403 auth.forbidden` (RN-07).

### 5.3 Asignar Conductor — `PUT /api/v1/orders/{id}/assign`

- **Autorización:** `Operator`
- **Request DTO:**

```json
{ "driverId": "fa85f645-7174-4562-b3fc-2c963f66afa6" }
```

- **Response Success (200 OK):** el pedido actualizado con `status: "Assigned"` y el `driverId` asignado (mismo formato que 5.1).
- **Errores:**

| Condición | HTTP | `code` |
|---|---|---|
| Pedido no existe | 404 | `order.not_found` |
| Conductor no existe | 404 | `driver.not_found` |
| Conductor inactivo | 409 | `driver.inactive` |
| Pedido `InTransit` o `Delivered` | 409 | `order.assign_not_allowed` |
| Edición simultánea | 409 | `order.concurrency_conflict` |
| `driverId` mal formado | 400 | `validation.failed` |

### 5.4 Actualizar Estado de Entrega — `PATCH /api/v1/orders/{id}/status`

- **Autorización:** `Driver` (solo pedidos propios)
- **Request DTO:**

```json
{ "newStatus": "InTransit" }
```

- **Response Success (200 OK):** el pedido actualizado (mismo formato que 5.1).
- **Errores:**

| Condición | HTTP | `code` |
|---|---|---|
| Pedido no existe o no es del conductor | 404 | `order.not_found` |
| Salto de estado inválido | 409 | `order.invalid_transition` |
| Edición simultánea | 409 | `order.concurrency_conflict` |
| `newStatus` desconocido | 400 | `validation.failed` |

### 5.5 Listar Conductores — `GET /api/v1/drivers?active={opcional}`

- **Autorización:** `Operator`
- **Response Success (200 OK):**

```json
[
  { "id": "fa85f645-7174-4562-b3fc-2c963f66afa6", "fullName": "Carlos Quispe", "isActive": true }
]
```

## 6. Requerimientos de Interfaz (UI)

### 6.1 Frontend Web (Angular 22.3.x)

- `OrdersPage` (Smart Component) con tabla de pedidos y filtro por estado; estados de la vista: cargando, vacío, error.
- Formulario o modal para crear pedido (Dumb), validación de formato solo por UX; los errores de `ProblemDetails` se muestran bajo el formulario.
- Selector de conductor (Dumb) en cada fila `Pending`/`Assigned`, alimentado por `GET /api/v1/drivers?active=true`.
- Los mensajes de éxito/error los presenta `NotificationService`; el cliente no decide transiciones.

### 6.2 Mobile (Flutter 3.50.x)

- `DriverOrdersPage` conectada a un `AsyncNotifierProvider` de Riverpod que lista únicamente los pedidos del conductor (`GET /api/v1/orders`, el backend filtra por token).
- Tarjeta de pedido con botón dinámico según el estado:
  - `Assigned` → **"Iniciar Entrega"** (`PATCH` con `InTransit`).
  - `InTransit` → **"Confirmar Entrega"** (`PATCH` con `Delivered`).
  - `Pending` / `Delivered` → sin acción.
- Estados de la vista: cargando, vacío, error; los errores se muestran desde `ProblemDetails`.
- Tras un `409`, se recarga la lista para mostrar el estado real.

## 7. Requerimientos No Funcionales

- **Concurrencia:** control optimista con `xmin`; el conflicto responde 409 (RN-05).
- **Seguridad:** autorización por rol y por recurso (sección 2); sin datos sensibles en logs.
- **Volumen esperado:** sin paginación (ver 9.4); se revisa cuando el listado supere unos cientos de pedidos.

## 8. Escenarios de Aceptación

```gherkin
Escenario: Crear pedido
  Dado un Operator autenticado
  Cuando envía POST /orders con datos válidos
  Entonces recibe 201, status "Pending" y driverId nulo

Escenario: Asignar a conductor activo
  Dado un pedido Pending y un conductor activo
  Cuando el Operator envía PUT /orders/{id}/assign
  Entonces recibe 200 con status "Assigned"

Escenario: Asignar a conductor inactivo
  Dado un pedido Pending y un conductor inactivo
  Cuando el Operator envía PUT /orders/{id}/assign
  Entonces recibe 409 con code "driver.inactive"

Escenario: Reasignar un pedido en tránsito
  Dado un pedido InTransit
  Cuando el Operator envía PUT /orders/{id}/assign
  Entonces recibe 409 con code "order.assign_not_allowed"

Escenario: Avanzar de estado en orden
  Dado un pedido Assigned del conductor autenticado
  Cuando envía PATCH /orders/{id}/status con "InTransit" y luego con "Delivered"
  Entonces ambas respuestas son 200

Escenario: Saltar un estado
  Dado un pedido Assigned
  Cuando el conductor envía PATCH con "Delivered"
  Entonces recibe 409 con code "order.invalid_transition"

Escenario: Pedido ajeno
  Dado un pedido asignado a otro conductor
  Cuando un conductor envía PATCH sobre ese pedido
  Entonces recibe 404 con code "order.not_found"

Escenario: Conductor con token sin identidad válida
  Dado un token con rol Driver sin claim driverId válido
  Cuando envía GET /orders
  Entonces recibe 403 con code "auth.forbidden" y ningún pedido
```

## 9. Preguntas Abiertas

Cada una trae una **propuesta por defecto**. Confirma o cambia y marca la casilla; el spec pasa a `approved` cuando todas estén resueltas.

- [x] **9.1 Autenticación.** El login queda fuera de esta feature (spec `000-auth` futuro). Para desarrollo, el backend acepta tokens JWT con la clave de configuración y las pruebas generan tokens de prueba con los claims `role` y `driverId`.
- [x] **9.2 Reasignación.** Se puede reasignar un pedido `Assigned` a otro conductor activo (RN-02).
- [x] **9.3 Conductor inactivo.** Existe pero no aplica: responde `409 driver.inactive`.
- [x] **9.4 Paginación.** Sin paginación en esta feature; los listados se revisan cuando superen unos cientos de pedidos.
- [x] **9.5 Identidad del conductor.** El `driverId` sale del claim del token; Flutter no lo envía como dato de negocio.

## 10. Criterios de Aceptación (Definición de Hecho)

- [x] Entidades `Order` y `Driver` creadas en PostgreSQL mediante migración explícita de EF Core, con token de concurrencia (`xmin`).
- [x] `Order` y `Driver` son entidades ricas; RN-01 a RN-03 tienen pruebas de dominio sin base de datos y RN-05 tiene pruebas de integración con PostgreSQL que verifican la concurrencia optimista mediante `xmin`.
- [x] Controlador, servicio de negocio y repositorio en .NET 10 con `Result<T>`, middleware de `ProblemDetails` y los `code` de la sección 5.
- [x] Autorización por rol y por recurso (sección 2) con pruebas de integración de los cinco endpoints.
- [x] Feature `orders` en Angular con Standalone Components, servicio genérico e interceptors/guards funcionales, sin lógica de transición.
- [x] Feature `orders` en Flutter con arquitectura Feature-First y `flutter_riverpod`, sin lógica de transición.
- [x] Cada RN tiene al menos una prueba automática (trazabilidad).


