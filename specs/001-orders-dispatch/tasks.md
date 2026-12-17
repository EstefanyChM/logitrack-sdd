# Tasks: Gestión de Pedidos y Asignación de Rutas

Status: approved

## Convenciones

- Las tareas se ejecutan en el orden indicado.
- `[DB]` modifica persistencia PostgreSQL/EF Core.
- `[BACK]` modifica el backend .NET 10.
- `[FRONT]` modifica Angular 22.3.x.
- `[MOBILE]` modifica Flutter 3.50.x.
- Una regla de negocio aparece seguida inmediatamente de su prueba correspondiente.

## Fase 0: Proyectos y referencias

- [x] [BACK] Crear `back/LogiTrack.sln`.
- [x] [BACK] Crear `LogiTrack.Common` sin dependencias.
- [x] [BACK] Crear `LogiTrack.Data` y agregar referencia a `LogiTrack.Common`.
- [x] [BACK] Crear `LogiTrack.Services` y agregar referencias a `LogiTrack.Data` y `LogiTrack.Common`.
- [x] [BACK] Crear `LogiTrack.Api` y agregar referencias a `LogiTrack.Services`, `LogiTrack.Data` y `LogiTrack.Common`. La referencia a `Data` es solo para `AddDataLayer(...)` en `Program.cs` (constitución §2.1); los controladores no usan tipos de `Data`.
- [x] [BACK] Crear `LogiTrack.Data.Tests` y agregar referencia a `LogiTrack.Data`.
- [x] [BACK] Crear `LogiTrack.Services.Tests` y agregar referencias a `LogiTrack.Services`, `LogiTrack.Common` y `LogiTrack.Data`.
- [x] [BACK] Crear `LogiTrack.Api.Tests` y agregar referencias a `LogiTrack.Api` y `LogiTrack.Data`.
- [x] [BACK] Configurar logging estructurado sin tokens, contraseñas ni datos personales.
- [x] [BACK] Crear prueba inmediata de que los logs estructurados no contienen tokens ni credenciales.
- [x] [BACK] Agregar `ICurrentUser` en `LogiTrack.Services` con `role` y `driverId` opcional.
- [x] [BACK] Implementar `ICurrentUser` en `LogiTrack.Api` leyendo los claims del `ClaimsPrincipal`.
- [x] [BACK] Crear pruebas inmediatas de `ICurrentUser` para `Operator`, `Driver` y claims faltantes.
- [x] [BACK] Crear prueba de arquitectura a nivel de tipos para `Api → Services → Data → Common`.
- [x] [BACK] Crear prueba de arquitectura que rechace referencias de controladores a tipos de `LogiTrack.Data`.
- [x] [BACK] Crear prueba de arquitectura que rechace entidades de `LogiTrack.Data` en API públicas de `LogiTrack.Services`.

## Fase 1: Persistencia base

- [x] [DB] Definir `Driver` como entidad rica con `id`, `fullName` y `isActive`.
- [x] [DB] Definir `Order` como entidad rica con los campos del modelo de datos.
- [x] [DB] Definir `OrderStatus` con `Pending`, `Assigned`, `InTransit` y `Delivered`.
- [x] [DB] Configurar GUID v7 mediante `Guid.CreateVersion7()` en las fábricas.
- [x] [DB] Configurar `xmin` como row version en una propiedad `uint` de `Order`.
- [x] [DB] Crear configuraciones Fluent API de `Order` y `Driver` sin atributos EF en las entidades.
- [x] [DB] Crear `LogiTrackDbContext` interno con conjuntos de `Orders` y `Drivers`.
- [x] [DB] Agregar `InternalsVisibleTo("LogiTrack.Api.Tests")` a `LogiTrack.Data` para el fixture de Testcontainers y la prueba con dos `DbContext`.
- [x] [BACK] Crear `public partial class Program` en `LogiTrack.Api` para que `WebApplicationFactory` pueda iniciar la aplicación.
- [x] [BACK] Configurar `WebApplicationFactory` con entorno `Testing`.
- [x] [DB] Configurar índices de filtrado en `Order.Status` y `Order.DriverId`.
- [x] [DB] Crear `IOrderRepository` e `IUnitOfWork` en `Data`.
- [x] [DB] Crear `IDriverRepository` en `Data` con operaciones por identificador y listado activo.
- [x] [DB] Configurar PostgreSQL con cadena obtenida de configuración o secretos.
- [x] [BACK] Configurar `LogiTrack.Api` para usar `LogiTrack.Data` mediante `AddDataLayer(...)` únicamente en `Program.cs`, después de crear el `DbContext`.
- [x] [DB] Crear la migración explícita inicial con tablas, restricciones e índices.
- [x] [DB] Crear la clase independiente `DevelopmentDriverSeeder` con GUID activo `fa85f645-7174-4562-b3fc-2c963f66afa6` y GUID inactivo `b22c6d89-4d17-48be-a438-5f3c6a1e07a1`, ambos documentados para claims de prueba.
- [x] [DB] Hacer `DevelopmentDriverSeeder` idempotente mediante búsqueda/upsert por GUID fijo, sin modificar datos fuera de su semilla.
- [x] [DB] Definir la aplicación de migraciones: `dotnet ef database update --project src/LogiTrack.Data/LogiTrack.Data.csproj --startup-project src/LogiTrack.Api/LogiTrack.Api.csproj` manual en Development y aplicación explícita de migraciones en el fixture PostgreSQL de `LogiTrack.Api.Tests`.
- [x] [BACK] Ejecutar `DevelopmentDriverSeeder` únicamente en `Development` desde el arranque de la API, sin migración de datos ni seeding en el `DbContext`.
- [x] [DB][BACK] Crear pruebas inmediatas con entorno `Testing` de que el seeder carga el conductor inactivo y no se ejecuta fuera de `Development`.

## Fase 2: Contratos comunes y RN-01/RN-06

- [x] [BACK] Crear `Result`, `Result<T>`, `Error` y `ErrorType` en `LogiTrack.Common`.
- [x] [BACK] Crear `ValidationError` en `LogiTrack.Common` con el diccionario campo-mensajes para validaciones.
- [x] [BACK] Crear en `LogiTrack.Api` la extensión única `ToActionResult` que traduce `Result`/`Error` a HTTP (Validation→400, NotFound→404, Conflict→409, Forbidden→403; éxito→200/201) con `ProblemDetails` y el campo `code`.
- [x] [BACK] Configurar `ToActionResult` para volcar `ValidationError` en la extensión `errors` de `ProblemDetails`.
- [x] [BACK] Crear pruebas de `ValidationError` y de `ToActionResult` que verifican el código y el diccionario `errors`.
- [x] [BACK] Implementar RN-01 en `Order.Create`: estado `Pending`, `driverId` nulo y `createdAt` UTC.
- [x] [BACK] Crear en `LogiTrack.Data.Tests` pruebas de RN-01: creación válida y normalización de `createdAt` a UTC.
- [x] [BACK] Implementar RN-06 en `Order.Create(...)`: nombre obligatorio, dirección obligatoria, monto positivo con máximo dos decimales y límite `9999999.99`.
- [x] [BACK] Crear en `LogiTrack.Data.Tests` pruebas de entidad para cada rechazo de RN-06.
- [x] [BACK] Crear DTOs bajo `Services/Orders/Dtos` e interfaces bajo `Services/Orders/Interfaces`.
- [x] [BACK] Configurar los DTOs para validar únicamente forma: bindings, presentes, tipos y GUID válidos.
- [x] [BACK] Unificar las respuestas de validación como `ProblemDetails` con código `validation.failed` y `errors` por campo.
- [x] [BACK] Crear pruebas inmediatas de validación de forma y del formato único `ProblemDetails`.
- [x] [BACK] Implementar `OrderService.Create` cargando el caso de creación, llamando a `Order.Create`, confirmando una vez y mapeando el DTO.
- [x] [BACK] Crear pruebas de `OrderService.Create` para carga/mapeo, resultado válido y una sola llamada a `SaveChangesAsync`.

## Fase 3: Asignación y RN-02

- [x] [BACK] Implementar y probar conjuntamente `Order.AssignDriver(Driver)`: acepta `Pending`/`Assigned`, valida `Driver.IsActive`, rechaza estados no asignables y cubre estos casos en `LogiTrack.Data.Tests`.
- [x] [BACK] Implementar `IOrderRepository` sin tipos EF ni `IQueryable` fuera de `Data`.
- [x] [DB] Implementar `IDriverRepository` sin tipos EF ni `IQueryable` fuera de `Data`.
- [x] [DB] Implementar `IUnitOfWork` sobre `LogiTrackDbContext`, con una sola confirmación por caso de uso.
- [x] [DB] Registrar los repositorios y `IUnitOfWork` en `AddDataLayer(...)`.
- [x] [DB] Crear pruebas de integración de los repositorios con el fixture de PostgreSQL: agregar y obtener un pedido, listado con filtros ordenado por `createdAt` descendente, y listado de conductores completo y activo.
- [x] [BACK] Implementar `OrderService.Assign` cargando pedido y conductor, aplicando la regla y confirmando una vez.
- [x] [BACK] Implementar RN-02: rechazar pedido inexistente con `404 order.not_found`.
- [x] [BACK] Crear prueba inmediata de servicio para pedido inexistente.
- [x] [BACK] Implementar RN-02: rechazar conductor inexistente con `404 driver.not_found`.
- [x] [BACK] Crear prueba inmediata de servicio para conductor inexistente.
- [x] [BACK] Configurar el servicio para traducir únicamente la ausencia de conductor a `404`; la entidad devuelve `409` por conductor inactivo o estado no asignable.
- [x] [BACK] Crear pruebas de servicio de carga, asignación, mapeo y una sola llamada a `SaveChangesAsync`.
- [x] [BACK] Crear `IDriverService` y DTOs de conductor bajo `Services/Drivers/` e implementar `DriversService`.
- [x] [BACK] Crear pruebas inmediatas de `DriversService` para listado completo y listado activo.

## Fase 4: Transiciones y RN-03/RN-05

- [x] [BACK] Implementar en `Order.StartDelivery` la transición `Assigned → InTransit`.
- [x] [BACK] Crear pruebas válidas e inválidas de `StartDelivery`, incluida repetición de estado.
- [x] [BACK] Implementar en `Order.MarkAsDelivered` la transición `InTransit → Delivered`.
- [x] [BACK] Crear pruebas válidas e inválidas de `MarkAsDelivered`, incluidos saltos desde `Assigned`.
- [x] [BACK] Implementar RN-05 con row version `xmin` en `Order`.
- [x] [BACK] Traducir `DbUpdateConcurrencyException` a `409 order.concurrency_conflict` dentro de `IUnitOfWork`.
- [x] [BACK] Implementar `OrderService.ChangeStatus` cargando el pedido y el usuario actual, aplicando el método de estado correspondiente y confirmando una vez.
- [x] [BACK] Implementar `newStatus=InTransit` como llamada a `StartDelivery` y `newStatus=Delivered` como llamada a `MarkAsDelivered`.
- [x] [BACK] Implementar `newStatus=Pending` o `Assigned` como `409 order.invalid_transition`; no se llama a métodos de transición.
- [x] [BACK] Crear pruebas inmediatas del mapeo de `newStatus` para `InTransit`, `Delivered`, `Pending` y `Assigned`.
- [x] [BACK] Implementar RN-03: solo los saltos entre valores válidos de enum que incumplen la transición devuelven `409 order.invalid_transition`; estados desconocidos ya producen `400`.
- [x] [BACK] Crear pruebas inmediatas de cada salto inválido entre estados válidos; verificar por separado que estados desconocidos producen `400`.
- [x] [BACK] Crear pruebas de `OrderService.ChangeStatus` para transición válida, salto inválido, pedido ajeno y una sola confirmación.
- [x] [BACK] Validar `status` del query string como texto en `LogiTrack.Services` (`OrderStatusParser`) mediante `Enum.TryParse` y `Enum.IsDefined`, rechazando números y nombres desconocidos con un `ValidationError` que la API devuelve como `400 validation.failed`.
- [x] [BACK] Crear pruebas en `LogiTrack.Services.Tests` de `?status=7` y `?status=foo` (y los demás casos) que verifican el `ValidationError` de la clave `status`.
- [x] [BACK] Validar `newStatus` con `JsonStringEnumConverter(allowIntegerValues: false)` envuelto en una guardia (`LettersOnlyEnumJsonConverterFactory`) que rechaza enteros, nombres desconocidos y listas con coma con `400 validation.failed`.
- [x] [BACK] Crear pruebas del cuerpo `newStatus` con el entero JSON `7`, la cadena `"foo"` y listas con coma (`"Assigned,InTransit"`, `"Pending,Assigned"`) que verifican `400 validation.failed`.

## Fase 5: Recursos, autorización y RN-07

- [x] [BACK] Implementar el listado con filtro opcional por `status` y `driverId`, ordenado por `createdAt` descendente.
- [x] [BACK] Crear pruebas de listado sin paginación y con el orden requerido.
- [x] [BACK] Implementar `OrderService.List` aplicando filtros, usando `ICurrentUser` para `Driver` y delegando el filtrado al repositorio.
- [x] [BACK] Crear pruebas de `OrderService.List` para filtros, uso del claim de conductor y mapeo de resultados.
- [x] [BACK] Implementar RN-07: `Driver` usa el `driverId` del claim si no recibe filtro explícito.
- [x] [BACK] Implementar RN-07 mediante `ICurrentUser`; los servicios no deben leer directamente `ClaimsPrincipal` ni HTTP context.
- [x] [BACK] Crear prueba inmediata de servicio que verifica `ICurrentUser` con rol `Driver` y `driverId`.
- [x] [BACK] Crear prueba inmediata de que el listado de `Driver` solo contiene pedidos propios.
- [x] [BACK] Implementar RN-07: filtro `driverId` ajeno devuelve `403 auth.forbidden`.
- [x] [BACK] Crear prueba inmediata de filtro ajeno de `Driver`.
- [x] [BACK] Implementar RN-07: un token `Driver` sin `driverId` válido se rechaza con `403 auth.forbidden` y nunca equivale a "sin filtro".
- [x] [BACK] Crear prueba inmediata de que un token `Driver` sin `driverId` válido recibe `403 auth.forbidden` y ningún pedido.
- [x] [BACK] Implementar RN-07: `PATCH` sobre pedido ajeno devuelve `404 order.not_found`.

## Fase 6: API HTTP, errores y seguridad

- [x] [BACK] Definir `Testcontainers` como requisito con Docker disponible para ejecutar `LogiTrack.Api.Tests`.
- [x] [BACK] Crear en `LogiTrack.Api.Tests` una prueba con Testcontainers que verifica el orden `createdAt` descendente.
- [x] [BACK] Crear en `LogiTrack.Api.Tests` una prueba de concurrencia `xmin` con dos `DbContext` que modifica el mismo pedido y verifica `409 order.concurrency_conflict`.
- [x] [BACK] Configurar JWT Bearer y autorización por políticas sin secretos en el repositorio.
- [x] [BACK] Crear un helper de pruebas que genere tokens JWT automáticamente con claims `role` y `driverId`.
- [x] [BACK] Documentar `dotnet user-jwts` como verificación manual de desarrollo y dejarlo fuera de las pruebas automáticas.
- [x] [BACK] Crear prueba inmediata de que `403` devuelve `ProblemDetails` con código `auth.forbidden`.
- [x] [BACK] Crear prueba inmediata de que `401` devuelve `ProblemDetails` con código `auth.unauthorized`.
- [x] [BACK] Crear prueba con token del helper de pruebas con claim `role=Operator` de que autoriza la policy de `Operator`.
- [x] [BACK] Crear prueba con token del helper de pruebas con `role=Driver` y `driverId=<GUID fijo>` de que autoriza la policy de `Driver`.
- [x] [BACK] Implementar middleware global RFC 9457 sin exponer stack traces.
- [x] [BACK] Crear prueba HTTP inmediata del middleware ante una excepción inesperada.
- [x] [BACK] Configurar CORS mediante una lista de orígenes permitidos desde configuración y prohibir `AllowAnyOrigin`.
- [x] [BACK] Crear pruebas inmediatas de CORS para un origen permitido y otro rechazado.
- [x] [BACK] Crear `POST /api/v1/orders` con autorización `Operator` y respuesta `201` con `Location`.
- [x] [BACK] Crear prueba HTTP inmediata de creación válida con `Pending` y `driverId` nulo.
- [x] [BACK] Crear `GET /api/v1/orders` con filtros opcionales `status` y `driverId`.
- [x] [BACK] Crear pruebas HTTP inmediatas de filtros válidos, `400 validation.failed` y `403 auth.forbidden`.
- [x] [BACK] Crear `PUT /api/v1/orders/{id}/assign` con autorización `Operator`.
- [x] [BACK] Crear pruebas HTTP inmediatas de asignación y los errores de RN-02.
- [x] [BACK] Crear `PATCH /api/v1/orders/{id}/status` con autorización `Driver`.
- [x] [BACK] Crear pruebas HTTP inmediatas de avances válidos e inválidos.
- [x] [BACK] Crear prueba HTTP inmediata de `PATCH` sobre pedido ajeno (`404 order.not_found`).
- [x] [BACK] Crear `GET /api/v1/drivers?active={opcional}` con autorización `Operator`.
- [x] [BACK] Crear prueba HTTP inmediata del listado de conductores activos.
- [x] [BACK] Crear pruebas inmediatas del mapeo a `200`, `201`, `400`, `404` y `409`.
- [x] [BACK] Crear pruebas de integración de autenticación y autorización para los cinco endpoints.

## Fase 7: Angular Feature Orders

- [x] [FRONT] Crear el proyecto Angular 22.3.x con TypeScript strict y Standalone Components.
- [x] [FRONT] Configurar ESLint con `no-console`, `strict` y `noImplicitAny`.
- [x] [FRONT] Crear `environment.development.ts` versionado con `devToken: ''` y leerlo desde `AuthStore` solo en desarrollo.
- [x] [FRONT] Crear `environment.local.ts` ignorado por Git para el JWT real y combinarlo como override de desarrollo; nunca versionar el token.
- [x] [FRONT] Configurar `fileReplacements` de Angular para reemplazar el environment de desarrollo por uno de producción con `devToken` vacío.
- [x] [FRONT] Crear `AuthStore` con lectura de `devToken` solo en desarrollo y encapsulación del token.
- [x] [FRONT] Crear guards funcionales `auth.guard.ts` y `role.guard.ts`.
- [x] [FRONT] Crear interceptors funcionales `auth.interceptor.ts` y `error.interceptor.ts`.
- [x] [FRONT] Crear `api.config.ts`, `api-error.model.ts` y `NotificationService`.
- [x] [FRONT] Registrar `auth.interceptor` y `error.interceptor` funcionales en `app.config.ts` mediante `provideHttpClient(withInterceptors(...))`.
- [x] [FRONT] Aplicar `auth.guard` y `role.guard` funcionales a las rutas de `features/orders` y verificar el rol requerido.
- [x] [FRONT] Crear pruebas de guards que verifican redirección ante sesión ausente o rol insuficiente.
- [x] [FRONT] Crear `shared/data-access/base-crud.service.ts` tipado y sin cachés implícitas.
- [x] [FRONT] Crear `features/orders` con `pages`, `components`, `data-access`, `models` y rutas Standalone.
- [x] [FRONT] Crear los modelos TypeScript que reflejan los contratos JSON y usan `id: string`.
- [x] [FRONT] Implementar `OrdersService` con creación, listado, asignación y filtros.
- [x] [FRONT] Crear `DriversService` en `features/orders/data-access` para `GET /api/v1/drivers?active={opcional}`.
- [x] [FRONT] Crear prueba HTTP inmediata de `DriversService` con `HttpTestingController`.
- [x] [FRONT] Crear prueba HTTP inmediata del servicio con `HttpTestingController`.
- [x] [FRONT] Verificar en el build de producción Angular que la ruta o mecanismo de token de desarrollo no queda incluido.
- [x] [FRONT] Crear prueba inmediata del build de producción Angular sin superficie de desarrollo para tokens.
- [x] [FRONT] Crear pruebas inmediatas de interceptors y guards funcionales.
- [x] [FRONT] Crear `OrdersPage` como Smart Component con estados cargando, vacío y error.
- [x] [FRONT] Crear prueba Smart inmediata con servicios simulados.
- [x] [FRONT] Crear componentes Dumb de tabla, filtro, formulario y selector de conductor.
- [x] [FRONT] Crear pruebas Dumb inmediatas de entradas y salidas.
- [x] [FRONT] Mostrar el selector solo en filas `Pending`/`Assigned` sin calcular transiciones.
- [x] [FRONT] Crear prueba RN-04 inmediata de que Angular no decide transiciones.
- [x] [FRONT] Presentar errores bajo el formulario y usar `NotificationService` para mensajes.
- [x] [FRONT] Crear prueba inmediata de normalización y presentación de `ProblemDetails`.

## Fase 8: Flutter Feature Orders

- [x] [MOBILE] Crear el proyecto Flutter 3.50.x con Riverpod y estructura Feature-First.
- [x] [MOBILE] Configurar `flutter_lints` con `strict-casts`.
- [x] [MOBILE] Crear `AppConfig` y `dio_provider.dart` con la base URL mediante `--dart-define`.
- [x] [MOBILE] Crear `auth_interceptor.dart`, `error_interceptor.dart` y `ApiFailure`.
- [x] [MOBILE] Crear `TokenStorage` con `flutter_secure_storage`.
- [x] [MOBILE] Crear el tipo sellado `Result<T>` y `go_router` con redirect observado por Riverpod.
- [x] [MOBILE] Crear `features/orders/{data,domain,presentation}` según la estructura exacta.
- [x] [MOBILE] Crear entidades de dominio inmutables y repositorios abstractos.
- [x] [MOBILE] Crear casos de uso `GetDriverOrders` y `UpdateOrderStatus`.
- [x] [MOBILE] Crear prueba inmediata de mapeo `Model ↔ Entity`.
- [x] [MOBILE] Crear el datasource de pedidos usando el único `Dio` de core.
- [x] [MOBILE] Crear prueba inmediata del datasource y de errores `ProblemDetails`.
- [x] [MOBILE] Configurar `AppConfig` para recibir el token de desarrollo mediante `--dart-define=DEV_JWT=...` y entregarlo a `TokenStorage` solo en desarrollo.
- [x] [MOBILE] Crear prueba inmediata de que `DEV_JWT` no habilita autenticación en build productivo.
- [x] [MOBILE] Crear `OrdersRepositoryImpl` y providers de datasource, repositorio y casos de uso.
- [x] [MOBILE] Crear prueba inmediata de providers con `ProviderContainer` y overrides.
- [x] [MOBILE] Crear `AsyncNotifierProvider` para listar únicamente pedidos del conductor.
- [x] [MOBILE] Crear prueba inmediata de carga, vacío, éxito y error del provider.
- [x] [MOBILE] Crear `DriverOrdersPage` y `OrderCard` sin lógica de transición de negocio.
- [x] [MOBILE] Crear prueba RN-04 inmediata de que Flutter no calcula transiciones válidas.
- [x] [MOBILE] Mostrar acción según el estado recibido: `Assigned` inicia, `InTransit` confirma.
- [x] [MOBILE] Crear prueba inmediata de acciones visibles para `Assigned`, `InTransit`, `Pending` y `Delivered`.
- [x] [MOBILE] Implementar `PATCH` de estado y recarga tras `409`.
- [x] [MOBILE] Crear prueba inmediata de avance exitoso y recarga tras conflicto.

## Fase 9: Cierre y trazabilidad

- [x] [DB] Revisar la migración por una persona antes de aplicarla localmente.
- [x] [DB] Ejecutar la migración local y verificar tablas, restricciones e índices.
- [x] [BACK] Ejecutar pruebas de arquitectura, entidad, servicio e integración.
- [x] [FRONT] Ejecutar lint, build y pruebas de Angular.
- [x] [MOBILE] Ejecutar análisis, build y pruebas de Flutter.
- [x] [DB][BACK][FRONT][MOBILE] Verificar trazabilidad de RN-01 a RN-07 con al menos una prueba por regla.

Trazabilidad RN (pruebas automatizadas verificadas):

| Regla | Referencia |
|---|---|
| RN-01 | [OrderTests.cs](../../back/tests/LogiTrack.Data.Tests/Entities/OrderTests.cs): `CreateAcceptsMaximumValuesTrimsTextAndSetsInitialState`; [OrdersHttpTests.cs](../../back/tests/LogiTrack.Api.Tests/Http/OrdersHttpTests.cs): `OperatorCreatesOrderWithLocationAndPersistedPendingResponse`. |
| RN-02 | [OrderAssignDriverTests.cs](../../back/tests/LogiTrack.Data.Tests/Entities/OrderAssignDriverTests.cs): `AssignDriver_WhenAssignedToSameDriver_SucceedsWithoutChanges`, `AssignDriver_WhenDriverInactive_ReturnsInactiveConflictWithoutChanges`; [OrdersHttpTests.cs](../../back/tests/LogiTrack.Api.Tests/Http/OrdersHttpTests.cs): `AssigningMissingOrderReturnsNotFoundProblem`, `AssigningMissingDriverReturnsNotFoundProblem`, `AssigningInactiveDriverReturnsConflictProblem`, `AssigningOrderInNonAssignableStateReturnsConflictProblem`. |
| RN-03 | [OrderTransitionTests.cs](../../back/tests/LogiTrack.Data.Tests/Entities/OrderTransitionTests.cs): valid and invalid entity transitions; [OrderServiceChangeStatusTests.cs](../../back/tests/LogiTrack.Services.Tests/Orders/OrderServiceChangeStatusTests.cs): `ChangeStatusAsync_AppliesStatusTransitionMatrix`; [OrdersHttpTests.cs](../../back/tests/LogiTrack.Api.Tests/Http/OrdersHttpTests.cs): successful transitions and `order.invalid_transition` HTTP response. |
| RN-04 | [orders.page.spec.ts](../../front/src/app/features/orders/pages/orders.page.spec.ts): `renders the backend statuses unchanged in the Dumb table`, `keeps the original status until the assignment response is reflected by the API list`; [orders_usecases_test.dart](../../mobile/test/features/orders/domain/usecases/orders_usecases_test.dart): `UpdateOrderStatus delega el pedido y estado sin calcular transición`; [order_card_test.dart](../../mobile/test/features/orders/presentation/widgets/order_card_test.dart): `RN-04 nunca calcula ni valida transiciones`. |
| RN-05 | [OrderConcurrencyIntegrationTests.cs](../../back/tests/LogiTrack.Api.Tests/Persistence/OrderConcurrencyIntegrationTests.cs): `SaveChangesAsync_ReturnsConflictForStaleOrderAndPreservesFirstUpdate`; [OrderServiceAssignmentTests.cs](../../back/tests/LogiTrack.Services.Tests/Orders/OrderServiceAssignmentTests.cs): `AssignAsync_WhenSaveReturnsFailure_PropagatesConflict`; [ToActionResultTests.cs](../../back/tests/LogiTrack.Api.Tests/Http/ToActionResultTests.cs): `FailedResultMapsErrorToProblemDetails` (Conflict → HTTP 409). |
| RN-06 | [OrderTests.cs](../../back/tests/LogiTrack.Data.Tests/Entities/OrderTests.cs): field length, amount, and `validation.failed` assertions; [OrdersHttpTests.cs](../../back/tests/LogiTrack.Api.Tests/Http/OrdersHttpTests.cs): `InvalidOrderCreationReturnsValidationProblemWithFieldErrors`, `AssigningWithMalformedDriverIdReturnsValidationProblem`, `InvalidFiltersReturnValidationProblemWithFieldErrors`. |
| RN-07 | [OrderServiceListTests.cs](../../back/tests/LogiTrack.Services.Tests/Orders/OrderServiceListTests.cs): own-token filter and foreign-filter rejection; [OrdersHttpTests.cs](../../back/tests/LogiTrack.Api.Tests/Http/OrdersHttpTests.cs): `DriverWithoutFilterOnlySeesTheirOrders`, `DriverCannotChangeAnotherDriversOrderAndOrderRemainsUnchanged`, `DriverCannotFilterByAnotherDriversId`, `DriverWithoutDriverIdClaimCannotListOrders`; [CurrentUserTests.cs](../../back/tests/LogiTrack.Api.Tests/CurrentUserTests.cs): `MalformedDriverIdReturnsNull`. |

- [x] [DB][BACK][FRONT][MOBILE] Ejecutar verificación extremo a extremo: tokens de desarrollo, CORS, creación, listado, asignación activa/inactiva, avance válido, conflicto y pedido ajeno.
- [x] [BACK] Verificar manualmente en la Fase 9 que `dotnet user-jwts` con claim `role` autoriza las policies correspondientes.