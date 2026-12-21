# Constitución Técnica del Proyecto

> Documento normativo. **DEBE / NO DEBE** son obligatorios. **DEBERÍA** es la opción por defecto: toda desviación se justifica por escrito en el plan (sección "Desviaciones").
> Si algo no está cubierto o es ambiguo, quien implemente (persona o agente) **se detiene y pregunta**; no decide por su cuenta.

## 1. Principios Generales

- **Separación de responsabilidades:** ninguna capa salta a otra de forma indebida. Los controladores no conocen la base de datos; se comunican con servicios.
- **Contratos únicos (fuente de verdad):** la API REST es la única fuente de verdad de los flujos de negocio. Los clientes (Angular/Flutter) pueden validar formato (campo vacío, longitud) por UX, pero **no** reglas de negocio ni transiciones de estado; solo reflejan lo que responde el backend.
- **DRY con criterio:** se abstrae a partir de la tercera repetición. Las abstracciones genéricas son válidas para infraestructura repetitiva (cliente HTTP base, mapeos), **no** para lógica de negocio (en backend no hay repositorio genérico).
- **Sin secretos en el repositorio:** ni claves JWT, ni credenciales de terceros, ni cadenas de conexión. Se leen de variables de entorno o de un almacén de secretos (`user-secrets` en desarrollo). Si un secreto llegó al historial de git, se rota; borrarlo del código no basta.
- **Sin ruido en producción:** NO DEBE haber `Console.WriteLine`, `console.log` ni `print`. Se usa el logger de cada plataforma, estructurado y sin tokens, contraseñas ni datos personales.
- **Contratos de datos transversales:**
  - IDs: GUID (string en JSON).
  - Fechas: ISO 8601 en UTC.
  - JSON en `camelCase`; enums serializados como string.
  - Dinero: `decimal`, con la moneda definida en el spec.
- **Calidad mínima:** linters y analizadores sin advertencias, y pruebas automáticas sobre las reglas de negocio.

## 2. Backend (.NET 10 - LTS)

### 2.1 Arquitectura: N-Capas tradicional con entidades ricas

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

- **Dependencias permitidas:** `Api → Services → Data → Common`. `Api` referencia `Data` únicamente en `Program.cs` para llamar a `AddDataLayer(...)`.
- Los controladores NO DEBEN acceder al `DbContext` ni a repositorios.
- Dentro de `Services` los DTOs se agrupan por feature (`Orders/Dtos`, `Orders/Interfaces`, `Orders/OrderService.cs`).
- Se verifican estas reglas con **pruebas de arquitectura** (NetArchTest.Rules) en CI.

### 2.2 Entidades ricas

- Constructor privado sin parámetros para EF Core, `private set` en todas las propiedades y creación mediante un método de fábrica (`Order.Create(...)`).
- Todo cambio de estado ocurre mediante métodos de comportamiento (`AssignDriver`, `StartDelivery`, `MarkAsDelivered`) que validan las reglas y **devuelven `Result`**; no lanzan excepciones para control de flujo.
- Las reglas de negocio viven en la entidad. NO DEBEN estar en servicios ni en controladores.
- Sin atributos de EF Core en las entidades: la configuración es Fluent API en `Persistence/Configurations/` (`IEntityTypeConfiguration<T>`).
- Los IDs se generan en la entidad (`Guid.CreateVersion7()`).
- Las entidades **nunca salen de `Services`**: el mapeo a DTO es manual (sin AutoMapper para entidades ricas).

### 2.3 Servicios y repositorios

- El servicio solo orquesta: carga la entidad → llama a su método → confirma → mapea a DTO.
- Repositorios por agregado (`IOrderRepository`, `IDriverRepository`) con los métodos que el negocio necesita. NO hay `IGenericRepository`.
- Las interfaces de repositorio y `IUnitOfWork` viven en `Data` (la capa de la que dependen los servicios).
- El servicio confirma **una sola vez** por caso de uso (`IUnitOfWork.SaveChangesAsync`).
- `DbContext`, repositorios y configuraciones son `internal`. Ningún tipo de EF Core (`IQueryable`, `Include`, `DbContext`) sale de `Data`.
- Todo el acceso a datos es asíncrono con `CancellationToken`.

### 2.4 Patrón Result y errores

- `Result` y `Result<T>` viven en `Common`. Un error es un `Error(code, description, ErrorType)`.
- `ErrorType` y su HTTP equivalente son fijos:

| ErrorType | HTTP |
|---|---|
| Validation | 400 |
| NotFound | 404 |
| Conflict | 409 |
| Forbidden | 403 |

- No se lanzan excepciones para validar reglas ni controlar flujo. Las excepciones se reservan para fallos inesperados.
- `DbUpdateConcurrencyException` se traduce a `Error` de tipo `Conflict` dentro del `UnitOfWork`.

### 2.5 HTTP, middleware y respuestas

- Un **middleware global** captura errores inesperados y responde con `ProblemDetails` (RFC 9457) sin exponer stack traces ni detalles internos (500).
- Los controladores traducen `Result` a HTTP con un único método de extensión (`ToActionResult`), nunca con `if` repetidos.
- Toda respuesta de error usa `ProblemDetails` con estas extensiones: `code` (identificador estable en `snake_case`, p. ej. `order.invalid_transition`) y `errors` (diccionario campo → mensajes) para validaciones.
- Respuestas de éxito: `200`, `201` con `Location`, `204`, con el JSON definido en el spec.
- Versionado en la URL: `/api/v1/...`.
- CORS por lista de orígenes configurados; NO se usa `AllowAnyOrigin`.

### 2.6 Persistencia

- PostgreSQL con EF Core y migraciones explícitas, revisadas antes de aplicarse; nunca `Database.Migrate()` automático en producción.
- Todo agregado con riesgo de ediciones simultáneas lleva **token de concurrencia optimista**: columna `xmin` de PostgreSQL mapeada con `IsRowVersion()` sobre una propiedad `uint`.
- Fechas en `timestamptz` y UTC. Índices en columnas de filtrado frecuente.
- **Nombres en la base de datos:** tablas y columnas usan los nombres de las entidades en PascalCase (`Orders`, `Drivers`), tal como los genera EF Core. No se usan plugins de convenciones de nombres.
- Los datos semilla se definen en migraciones o en un seeder explícito, no en el `DbContext`.
- **Paquetes de persistencia:** `Npgsql.EntityFrameworkCore.PostgreSQL` y `Microsoft.Extensions.Hosting.Abstractions` (servicio de arranque del seeder) en `LogiTrack.Data`; `Microsoft.EntityFrameworkCore.Design` en `LogiTrack.Api` (proyecto de arranque para las migraciones); `dotnet-ef` como herramienta local versionada en `.config/dotnet-tools.json`. No se agregan otros paquetes de acceso a datos sin actualizar este documento.
- **Versión de PostgreSQL:** 18 (desarrollo local y pruebas de integración con Testcontainers, imagen `postgres:18`). Un cambio de versión mayor se decide actualizando este documento.

### 2.7 Autenticación, autorización y seguridad

- JWT Bearer con `AddAuthentication().AddJwtBearer()`. NO se implementa autenticación a mano con middleware o atributos propios.
- La clave de firma sale de configuración (mínimo 256 bits); se validan emisor, audiencia y expiración.
- Autorización por roles/policies con `[Authorize(Policy = "...")]`. La autorización por recurso (p. ej. un conductor solo ve y modifica **sus** pedidos) la aplica el backend con el `driverId` del token.
- Contraseñas con ASP.NET Identity (`PasswordHasher`) o PBKDF2/Argon2. Nunca SHA simple.
- Los precios, totales y cualquier monto se calculan en el servidor; el cliente nunca los dicta.
- Límite de intentos (rate limiting) en el login. Swagger solo en desarrollo, con esquema Bearer.
- Los tokens de terceros viajan en headers, nunca en la query string.

### 2.8 Pruebas backend

- **Data.Tests:** reglas de las entidades (cada método de comportamiento: caso válido y cada rechazo), sin base de datos ni mocks.
- **Services.Tests:** orquestación con repositorios simulados (carga, confirma, mapea, traduce errores).
- **Api.Tests:** integración con PostgreSQL real en contenedor y autenticación de prueba; verifica códigos HTTP y formato `ProblemDetails`.
- La prueba de una regla se escribe junto a la regla, no al final de la feature.
- **Herramientas de prueba:** xUnit con los paquetes que trae la plantilla `dotnet new xunit` (`xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`), NSubstitute (dobles), aserciones nativas de xUnit, NetArchTest.Rules (arquitectura), Testcontainers.PostgreSql y Microsoft.AspNetCore.Mvc.Testing (integración). No se agregan otras librerías de prueba sin actualizar este documento.

### 2.9 Evolución prevista

Se prevé evolucionar a Clean Architecture por módulos (extraer `LogiTrack.Domain`, invertir `Data → Services`). Cada paso se documenta en su propio spec (`002-evolve-to-clean`). Para mantener barata esa migración: las entidades no usan tipos de EF, los DTOs no exponen entidades y ningún tipo de EF sale de `Data`.

## 3. Frontend Web (Angular 22.3.x)

### 3.1 Estructura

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
### 3.2 Componentes y estado

- **Standalone Components obligatorios**; prohibido `NgModule`.
- **Smart/Container** (`pages/`): inyectan servicios, orquestan carga, creación y eventos. **Dumb/Presentational** (`components/`): solo `input()`/`output()`, sin servicios ni reglas de negocio.
- `ChangeDetectionStrategy.OnPush` en todos los componentes.
- Estado de UI con **signals** (`signal`, `computed`); RxJS para flujos HTTP/eventos, convertido con `toSignal` cuando convenga. Sin NgRx salvo que un spec lo justifique.
- Inyección con `inject()` (no por constructor), sintaxis de control de flujo moderna (`@if`, `@for`) y formularios reactivos tipados.
- Rutas con carga diferida (`loadChildren` / `loadComponent`) y guards funcionales.
- TypeScript `strict`; NO DEBE haber `any` (se usa `unknown` y se estrecha). Los modelos usan `id: string` (GUID).
- Estilos con **Angular Material** y **Tailwind CSS**, aplicados solo en `shared/ui` y en los componentes de cada feature; no se agregan otras librerías de UI/CSS sin actualizar este documento. Los detalles visuales concretos (colores, espaciados, tipografía) se toman de la referencia de diseño/Figma de cada feature, no de este documento. Los textos de UI van centralizados (preparados para i18n).

### 3.3 Servicios genéricos

- `BaseCrudService<TResponse, TCreate, TUpdate>` abstracto en `shared/data-access`, con `HttpClient` por `inject()` y la URL base por constructor. Ofrece `getAll(params)`, `getById`, `create`, `update`, `delete` tipados y sin estado oculto (sin cachés implícitas).
- Los servicios de cada feature lo extienden solo para añadir operaciones propias (`assign`, `changeStatus`). NO contienen reglas de negocio.
- Los parámetros de query se construyen con `HttpParams` o un objeto, nunca por concatenación de strings.

### 3.4 Ciclo HTTP, seguridad y errores

- **Interceptors funcionales** (`HttpInterceptorFn`):
  - `auth.interceptor`: inyecta `Authorization: Bearer`.
  - `error.interceptor`: normaliza errores `ProblemDetails` a un `ApiError` tipado y maneja 401 (cerrar sesión y redirigir), 403 y 5xx.
- **Los interceptors NO muestran UI**: no abren alertas ni modales por éxito o error. Quien presenta mensajes es `NotificationService`, invocado por el Smart Component o por un `ErrorHandler` global.
- **Guards funcionales** (`CanActivateFn`) leen el estado de `AuthStore`. Son solo UX: el backend vuelve a validar siempre.
- El rol se obtiene de los claims del token por `AuthStore`. NO se guarda un indicador de rol propio en el almacenamiento del navegador.
- El token se gestiona dentro de `AuthStore`, que encapsula el almacenamiento (en memoria; `sessionStorage` solo si el plan lo justifica y documenta el riesgo de XSS). Ningún otro código lee o escribe el token.
- La URL del API viene de `environment`. NO se hardcodean URLs.

### 3.5 Pruebas y calidad

- Servicios con `HttpTestingController`; interceptors y guards con pruebas de su comportamiento; componentes Smart con servicios simulados; componentes Dumb por sus entradas y salidas.
- ESLint con regla `no-console`, `strict` y `noImplicitAny` activos.
- Las pruebas no dependen de sleeps ni de tiempo real.

## 4. Mobile (Flutter 3.50.x)

### 4.1 Estructura Feature-First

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

- Separación estricta `data/` · `domain/` · `presentation/` por feature. `domain` no importa Dio, Flutter ni modelos de transporte.
- Las dependencias van hacia adentro: `presentation → domain ← data`.

### 4.2 Estado e inyección de dependencias

- **`flutter_riverpod`** es el único contenedor de dependencias y de estado. NO se usan `provider`, singletons globales (`static final`) ni estado en variables globales.
- Estado asíncrono con `AsyncNotifier` / `AsyncNotifierProvider`; estado síncrono con `Notifier`. Sin `StateNotifier` ni `ChangeNotifier`.
- Los repositorios, datasources y casos de uso se suministran por providers y se sobrescriben (`overrides`) en pruebas.
- `setState` solo para estado efímero de UI de un único widget.
- Los widgets de presentación (`widgets/`) son sin estado de negocio; las páginas observan providers con `ref.watch`.

### 4.3 Networking y errores

- **Un único `Dio`**, creado en `core/network` y expuesto por provider, con `baseUrl` desde `AppConfig`. Los datasources NO crean instancias de Dio.
- Interceptors: `auth` (lee el token de `TokenStorage`, nunca de SharedPreferences) y `error` (convierte `DioException` y `ProblemDetails` en un `Failure` tipado antes de llegar a los providers).
- Resultados de dominio con un tipo sellado `Result<T>` (`Success`/`Failure`, Dart 3) o equivalente, espejo del `Result<T>` del backend. Las excepciones no cruzan la capa de dominio.
- Los repositorios traducen JSON/DTO ↔ entidad (`Model.toEntity()`); las entidades de dominio son inmutables.
- El token se guarda con `flutter_secure_storage`.
- Navegación con `go_router` con `redirect` según estado de sesión (observado vía Riverpod).

### 4.4 Pruebas y calidad

- Pruebas unitarias de mapeo `Model ↔ Entity`, casos de uso y datasources (Dio simulado con `mocktail`); pruebas de providers con `ProviderContainer` y `overrides`; pruebas de widgets para los estados de carga, éxito y error.
- `flutter_lints` con `strict-casts` activo. Sin `print`; en depuración se usa `debugPrint` o un logger.
- Datos de configuración (URLs, claves) por `--dart-define`, sin commitear `google-services.json` ni claves de servicios.

## 5. Contratos y seguridad entre capas

- Los DTOs/modelos de cada cliente reflejan el contrato JSON del spec; no existe un "tipo compartido" fuera del contrato.
- Cualquier operación sobre un recurso ajeno devuelve el error definido en el spec (por defecto 404 para no revelar su existencia).
- Los clientes tratan los códigos `code` de `ProblemDetails` como identificadores estables y muestran `detail`/`title` al usuario; no los interpretan como reglas.

## 6. Flujo SDD y Definición de Hecho global

1. Un spec en estado `approved` y sin **Preguntas abiertas** pendientes.
2. `plan.md` coherente con esta constitución (el árbol de §2.1 se copia tal cual; cualquier desviación va en "Desviaciones").
3. `tasks.md` con tareas atómicas, cada regla de negocio acompañada de su prueba.
4. Cada tarea cerrada deja **build, lint y pruebas de su capa en verde**.
5. Migraciones revisadas por una persona antes de aplicarse.
6. Ninguna regla de negocio duplicada en Angular o Flutter.