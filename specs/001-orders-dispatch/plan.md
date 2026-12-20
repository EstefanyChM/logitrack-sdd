# Plan: Gestión de Pedidos y Asignación de Rutas

Status: approved

## 1. Alcance técnico

Implementar la feature descrita en `spec.md` sin login ni registro de usuarios.

En desarrollo, los tokens se obtienen con `dotnet user-jwts`. Se generan por nombre y claims `role` y, para conductores, `driverId`, contra el esquema/audiencia configurados por la API. Los secretos y claves no se versionan.

Angular recibe el token de desarrollo mediante `environment.development.ts` con `devToken: ''` versionado. El token real se colocará en un archivo local ignorado por Git y se leerá como override local de desarrollo; nunca se commitea un JWT. `AuthStore` usa el token solo en el entorno de desarrollo. Angular configura `fileReplacements` para reemplazar el environment de desarrollo por uno de producción con `devToken: ''`. El mecanismo de desarrollo debe quedar ausente del build de producción; se verifica mediante el build de producción.

Flutter recibe el token de desarrollo mediante `--dart-define=DEV_JWT=...` y lo entrega a `TokenStorage`; el binario productivo no incluye ni habilita esa ruta.

El control optimista usa `xmin` internamente en PostgreSQL/EF Core. No se agrega `xmin`, ETag ni `If-Match` a los contratos JSON o HTTP.

## 2. Backend .NET 10

### 2.1 Estructura exacta

```text
back/
├── LogiTrack.sln
├── src/
│   ├── LogiTrack.Common/      # Result, Result<T>, Error, ErrorType (sin dependencias)
│   ├── LogiTrack.Data/        # Entidades ricas, enums, DbContext, Configurations, Migrations, repositorios
│   ├── LogiTrack.Services/    # Casos de uso, DTOs request/response, interfaces de servicio
│   └── LogiTrack.Api/         # Controllers, middleware, Program.cs
└── tests/
    ├── LogiTrack.Data.Tests/      # Entidades: sin BD ni mocks
    ├── LogiTrack.Services.Tests/  # Servicios con repositorios simulados
    └── LogiTrack.Api.Tests/       # Integración con PostgreSQL real (Testcontainers)
```

Las referencias permitidas son `Api → Services → Data → Common`. `Api` referencia `Data` únicamente en `Program.cs` para `AddDataLayer(...)`.

Dentro de `Services`, los DTOs e interfaces se agrupan por feature bajo `Orders/`.
Los servicios y DTOs de conductores se agrupan bajo `Services/Drivers/`.

### 2.2 Persistencia y dominio

- `Driver` y `Order` serán entidades ricas con constructor privado sin parámetros, propiedades con `private set` y métodos de comportamiento.
- Las configuraciones EF Core usarán Fluent API e incluirán el `xmin` mapeado como row version sobre `uint`.
- `Order.CreatedAt` es `DateTimeOffset` con offset cero (UTC), columna `timestamptz`. La fábrica lo recibe como parámetro; el servicio le pasa la hora actual en UTC.
- El token de concurrencia es la propiedad `uint Version` de `Order` (`private set`), mapeada a `xmin` con `IsRowVersion()`. No se asigna desde el dominio ni se expone en DTOs ni contratos.
- `Order.DriverId` es `Guid?` con clave foránea opcional hacia `Driver` (`DeleteBehavior.Restrict`) y sin propiedades de navegación.
- `OrderStatus` se guarda como texto en la base de datos.
- Dentro de `Data`: entidades y enums en `Entities/`, `LogiTrackDbContext` en `Persistence/` y las configuraciones en `Persistence/Configurations/`.
- `LogiTrack.Data` agrega `InternalsVisibleTo("LogiTrack.Api.Tests")` para que el fixture de integración y la prueba de concurrencia puedan crear dos `DbContext` internos sobre Testcontainers. `LogiTrack.Api` expone `public partial class Program` para `WebApplicationFactory`.
- PostgreSQL se configura mediante variables de entorno o `user-secrets`.
- Las migraciones se generan explícitamente. En desarrollo se aplican manualmente con `dotnet ef database update --project src/LogiTrack.Data/LogiTrack.Data.csproj --startup-project src/LogiTrack.Api/LogiTrack.Api.csproj` contra PostgreSQL local antes de iniciar la API; nunca se aplican automáticamente al arrancar. En las pruebas `LogiTrack.Api.Tests`, Testcontainers crea una base PostgreSQL nueva y el fixture aplica explícitamente las migraciones en el contexto de pruebas antes de ejecutar los tests.
- Los conductores de desarrollo/pruebas se cargan mediante una clase independiente `DevelopmentDriverSeeder`, ejecutada únicamente en `Development` desde el arranque de la API después de verificar/aplicar manualmente las migraciones. El seeder es idempotente y usa estos GUID fijos documentados:
  - conductor activo: `fa85f645-7174-4562-b3fc-2c963f66afa6`;
  - conductor inactivo: `b22c6d89-4d17-48be-a438-5f3c6a1e07a1`.
  Los GUID fijos corresponden a los claims `driverId` usados por los JWT creados con `dotnet user-jwts`. No se usa migración de datos ni seeding automático en el `DbContext`.
- Los repositorios serán específicos: `IOrderRepository`, `IDriverRepository` e `IUnitOfWork` en `Data`.
- La cadena de conexión se lee de `ConnectionStrings:LogiTrack` (user-secrets o variable de entorno); `AddDataLayer(IServiceCollection, IConfiguration)` en `Data` registra el `DbContext` sin validar la cadena al arrancar.
- Operaciones de repositorio: `IOrderRepository` (`GetByIdAsync`, `AddAsync`, `ListAsync(status, driverId)` por `CreatedAt` descendente), `IDriverRepository` (`GetByIdAsync`, `ListAsync(isActive)`) e `IUnitOfWork` (`SaveChangesAsync`); todas asíncronas, devuelven entidades o `null`.

### 2.3 Servicios, API y seguridad

- Los servicios cargan entidades, invocan comportamiento, guardan una vez y mapean DTO manualmente.
- `ICurrentUser` vive en `Services`, con `role` y `driverId` opcional. Su implementación vive en `Api` y lee los claims del `ClaimsPrincipal`; los servicios la usan para RN-07 sin depender de ASP.NET.
- `Common` incluye `ValidationError` para representar errores por campo. `ToActionResult` agrega estos errores a la extensión `errors` de `ProblemDetails` cuando el `Result` contiene fallos de validación.
- Los DTOs realizan únicamente validación de forma (presentes, tipos, GUID y bindings). Las reglas de negocio de creación viven en `Order.Create(...)` y se prueban en `LogiTrack.Data.Tests` con `Result`/`Error`; las validaciones de entidad devuelven código único `validation.failed` y errores por campo.
- Los enums no aceptan enteros ni nombres desconocidos. `status` en el query string y `newStatus` en el cuerpo desconocidos o mal formados se rechazan con `400 validation.failed`; solo una combinación válida de estado enum y transición distinta genera `409 order.invalid_transition`.
- El `status` del query string llega a la API como texto y se valida en `Services` (`OrderStatusParser`): solo nombres definidos del enum; números, listas con coma y nombres desconocidos producen `ValidationError` (`400 validation.failed`). `Api` no referencia tipos de `Data` fuera de `Program.cs`.
- `newStatus` usa `JsonStringEnumConverter` con `allowIntegerValues: false`. El entero JSON `7` y el nombre desconocido `"foo"` son rechazados por el modelo antes de ejecutar servicios o reglas, con `400 validation.failed`.
- El cuerpo `newStatus` usa `JsonStringEnumConverter(allowIntegerValues: false)` envuelto en una guardia genérica (`LettersOnlyEnumJsonConverterFactory`, sin referenciar tipos de `Data`) que rechaza cualquier texto que no sean letras, incluidas las listas con coma.
- El servicio `OrderService.ChangeStatus` selecciona el método de `Order`: `newStatus=InTransit` llama a `StartDelivery`; `newStatus=Delivered` llama a `MarkAsDelivered`; `newStatus=Pending` o `Assigned` devuelve `409 order.invalid_transition`. No debe contener reglas propias de transición.
- `Order.AssignDriver(Driver)` vive en `Data` y valida tanto `IsActive` como el estado permitido (`Pending` o `Assigned`). Las pruebas cubren ambos rechazos y las asignaciones válidas en `LogiTrack.Data.Tests`; `OrderService.Assign` carga el pedido y conductor y traduce únicamente la ausencia del conductor a `404 driver.not_found`.
- `Result` y `Result<T>` vivirán en `Common`; los controladores usarán una extensión única `ToActionResult`.
- Los errores HTTP usarán `ProblemDetails` con `code` y `errors` para validaciones.
- JWT Bearer validará emisor, audiencia y expiración; los roles se configurarán con policies.
- `401` será `ProblemDetails` con código `auth.unauthorized`; `403` será `ProblemDetails` con código `auth.forbidden`. No serán respuestas vacías o HTML.
- Se verifica que un token creado por `dotnet user-jwts` con claim `--role Operator` o `--role Driver` autorice la policy correspondiente.
- CORS se configurará por lista de orígenes permitidos desde configuración; no se usará `AllowAnyOrigin`. Los orígenes se aplican solo a los clientes conocidos.
- Un recurso ajeno de `Driver` responderá `404`; un `driverId` ajeno en filtros responderá `403`.
- El error inesperado quedará bajo el middleware global sin exponer detalles internos.
- Logging: `ILogger` con el formato JSON de consola integrado, sin paquetes adicionales. El control es que el código no registre headers, cuerpos, claims ni valores sensibles.
- `Order.Create` acumula todos los errores de campo en un único `ValidationError`, con claves en camelCase (`customerName`, `deliveryAddress`, `totalAmount`) y mensajes en español. "Obligatorio" significa no nulo y no solo espacios; los textos se guardan recortados. `createdAt` se normaliza a UTC.
- El listado de pedidos decide primero la identidad (`Operator` sin restricción; `Driver` siempre limitado a su `driverId`; `driverId` ausente o inválido en el token, rol desconocido o filtro ajeno dan `403`) y después valida `status`.

### 2.4 Pruebas backend

- `Data.Tests`: casos válidos y rechazos de cada comportamiento de entidad.
- `Services.Tests`: carga, comportamiento, una confirmación y mapeo con repositorios simulados.
- `Api.Tests`: PostgreSQL real mediante Testcontainers y JWT de prueba para los cinco endpoints; incluyen el orden `createdAt desc`, la propiedad optimista con dos `DbContext` simultáneos y 409 `order.concurrency_conflict`.
- Las pruebas integradas requieren Docker para Testcontainers. `WebApplicationFactory` se ejecuta con el entorno `Testing`; el seeder se considera inactivo fuera de `Development`.
- Las pruebas automáticas generan JWT con un helper de pruebas; `dotnet user-jwts` se reserva para la verificación manual de desarrollo en la fase final.
- Las pruebas de arquitectura verificarán a nivel de tipos las dependencias permitidas: ningún controlador referencia `LogiTrack.Data`, ninguna API pública de `LogiTrack.Services` expone entidades de `LogiTrack.Data`; además se verifica que `Api → Services → Data → Common`.
- El logging será estructurado y sin tokens, contraseñas ni datos personales.

## 3. Angular 22.3.x

### 3.1 Estructura exacta

```text
src/app/
├── core/                         # Singleton de la app
│   ├── auth/                     # AuthStore (signals), auth.guard.ts, role.guard.ts
│   ├── http/                     # auth.interceptor.ts, error.interceptor.ts, api-error.model.ts
│   ├── config/                   # api.config.ts (URL base desde environment, nunca hardcodeada)
│   └── notifications/            # NotificationService (única fuente de alertas UI)
├── shared/                       # Reutilizable y sin lógica de negocio
│   ├── data-access/              # base-crud.service.ts
│   ├── ui/                       # Componentes presentacionales genéricos, pipes, directivas
│   └── models/                   # ProblemDetails, tipos genéricos
└── features/<feature>/
    ├── pages/                    # Smart/Container (rutas)
    ├── components/               # Dumb/Presentational
    ├── data-access/              # <feature>.service.ts
    ├── models/                   # Tipos que reflejan el contrato JSON
    └── <feature>.routes.ts       # Rutas Standalone con carga diferida
```

La feature funcional será `features/orders/`.

- Standalone Components, `inject()`, signals y `OnPush`.
- Formularios reactivos tipados y sintaxis moderna `@if`/`@for`.
- `DriversService` se ubicará en `features/orders/data-access` y usará el contrato `GET /api/v1/drivers?active={opcional}`; los modelos `Driver` reflejarán el JSON.
- El selector alimentado por `DriversService` cargará conductores con `active=true`.
- Interceptors funcionales para autenticación y normalización de `ProblemDetails`.
- `NotificationService` será el único presentador de alertas.
- No habrá lógica de transición ni cálculo de permisos de negocio; solo se reflejarán estados recibidos.

## 4. Flutter 3.50.x

### 4.1 Estructura exacta

```text
lib/
├── core/
│   ├── config/        # app_config.dart (baseUrl vía --dart-define, nunca hardcodeada)
│   ├── network/       # dio_provider.dart
│   ├── interceptors/  # auth_interceptor.dart, error_interceptor.dart
│   ├── error/         # Failure, ApiFailure (mapea ProblemDetails)
│   ├── storage/       # token_storage.dart (flutter_secure_storage)
│   └── router/        # app_router.dart (go_router)
├── shared/            # widgets y tema reutilizables
└── features/<feature>/
    ├── data/          # datasources/, models/, repositories/ (impl)
    ├── domain/        # entities/, repositories/ (interfaces), usecases/
    └── presentation/  # pages/, widgets/, providers/
```

La feature funcional será `features/orders/`.

- `flutter_riverpod` será el único contenedor de estado e inyección.
- Un único `Dio` obtenido desde provider y autenticado mediante `flutter_secure_storage`.
- `Result<T>` sellado en la capa de dominio y mapeo `Model.toEntity()`.
- `AsyncNotifierProvider` para el listado de pedidos del conductor.
- Tras `409`, se recargará el listado para mostrar el estado real.
- No habrá validación ni duplicación de transiciones de negocio.

## 5. Estrategia de integración

Los proyectos cliente se generan después de disponer de los contratos backend. Angular consume `/api/v1/orders` y `/api/v1/drivers`; Flutter consume el listado de pedidos y el avance de estado usando el claim del token.

La implementación sigue la Fase 0–9 de `tasks.md`: proyectos/referencias, persistencia, reglas, servicios, HTTP/auth, Angular, Flutter y verificación final. Las migraciones se revisan antes de aplicación manual en desarrollo y se aplican explícitamente en el fixture PostgreSQL de pruebas.

Los cinco endpoints tienen pruebas de integración; las reglas de negocio tienen pruebas junto a su implementación. Las pruebas API cubren listado ordenado, concurrencia con dos `DbContext`, policy de roles y respuestas `ProblemDetails`.

## 6. Desviaciones

Ninguna.