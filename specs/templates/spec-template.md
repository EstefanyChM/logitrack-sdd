---
id: "NNN-nombre-feature"
status: draft            # draft | approved | implemented
owner: "[quién aprueba]"
updated: "AAAA-MM-DD"
---

# Feature NNN: [NOMBRE DE LA FEATURE]

> Un spec describe **qué** y **por qué**, no **cómo**. Cada regla y cada error deben poder convertirse en una prueba automática.
> No pasa a `approved` mientras la sección 9 tenga preguntas sin resolver.

## 1. Contexto y Objetivo de Negocio

- **Problema que resuelve:** [qué necesidad cubre]
- **Valor para el usuario:** [beneficio directo]
- **Dentro del alcance:** [lista]
- **Fuera del alcance:** [lista; p. ej. login, pagos, notificaciones]

## 2. Actores y Permisos

| Actor / Rol | Puede hacer | No puede hacer |
|---|---|---|
| [Rol 1] | [acciones] | [restricciones] |
| [Rol 2] | [acciones] | [restricciones] |

- **Autenticación:** [cómo se identifica; claims del token usados (p. ej. `role`, `driverId`)]
- **Autorización por recurso:** [qué recursos son propios de cada rol y qué se responde ante un recurso ajeno]

## 3. Modelo de Datos

| Entidad | Campo | Tipo | Reglas |
|---|---|---|---|
| [Entidad] | `id` | GUID | Generado por el backend |
| [Entidad] | [campo] | [tipo] | [obligatorio, longitud, rango] |

- **Estados y transiciones permitidas:** [diagrama o lista]

## 4. Reglas de Negocio (RN)

Cada regla incluye su resultado de error, para que sea testeable.

| ID | Regla estricta | Si se incumple |
|---|---|---|
| RN-01 | [regla 1] | [HTTP + `code`] |
| RN-02 | [regla 2] | [HTTP + `code`] |

## 5. Contratos de API (Backend .NET 10)

Convenciones: `/api/v1`, JSON `camelCase`, IDs GUID, fechas ISO 8601 UTC, enums como string, errores `ProblemDetails` (RFC 9457) con `code` y, en validaciones, `errors`.

**Paginación de listados:** [sí (parámetros y respuesta) / no (motivo)]. **Orden por defecto:** [campo y dirección].

### 5.x `[GET / POST / PUT / PATCH / DELETE] /api/v1/[recurso]`

- **Autorización:** [rol/policy requerida]
- **Request DTO:**

```json
{ "campo": "valor" }
```

- **Validaciones del request:** [campo → regla → 400]
- **Response Success ([200 / 201 / 204]):**

```json
{ "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6", "campo": "valor" }
```

- **Errores:**

| Condición | HTTP | `code` |
|---|---|---|
| [condición] | [400/403/404/409] | [`recurso.motivo`] |

## 6. Requerimientos de Interfaz (UI)

- **Frontend Web (Angular):** [pantallas, componentes Smart/Dumb, formularios, estados de la vista: carga / vacío / error]
- **Mobile (Flutter):** [pantallas, providers de Riverpod, acciones del usuario, estados de la vista]
- **Mensajes al usuario:** [se muestran los `detail`/`title` de `ProblemDetails`; no se reescriben reglas en el cliente]

## 7. Requerimientos No Funcionales

- **Concurrencia:** [qué pasa ante ediciones simultáneas; p. ej. 409 por concurrencia optimista]
- **Seguridad:** [datos sensibles, límites de intentos]
- **Rendimiento / Volumen esperado:** [si aplica]

## 8. Escenarios de Aceptación

```gherkin
Escenario: [nombre]
  Dado [contexto]
  Cuando [acción]
  Entonces [resultado y código HTTP]
```

## 9. Preguntas Abiertas

- [ ] [Pregunta o decisión pendiente, con la opción propuesta]

## 10. Criterios de Aceptación (Definición de Hecho)

- [ ] Migración explícita de EF Core revisada y aplicada en local.
- [ ] Entidades ricas con sus reglas probadas sin base de datos.
- [ ] Endpoints con `Result<T>`, `ProblemDetails` y autorización según la sección 2.
- [ ] Pruebas de integración de cada endpoint y de cada error de la sección 5.
- [ ] Angular: Standalone, servicio genérico, interceptors/guards funcionales; sin lógica de negocio.
- [ ] Flutter: Feature-First, `flutter_riverpod`; sin lógica de negocio.
- [ ] Trazabilidad: cada RN tiene al menos una prueba automática.