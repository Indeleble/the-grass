# Historia 015: Refresco limitado de lo mostrado (`refresco_panel_hz`)

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r3-vista
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md` (estado: aprobado), regla 18, F6 y Parámetros
**Pruebas**: criterios de ADR-0010 (validación 8)
**Requisitos**: TR-panel-005
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado), D6
**Resumen del ADR**: panel y lista salen de la misma publicación; el texto mostrado cambia como mucho a `refresco_panel_hz`, tomando el valor vigente al vencer el intervalo, sin encolar viejos.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Game (`TheGrass.Presentation`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tiempo (`IRealTimeSource`) inyectado; panel y lista de la misma publicación.
- Prohibido: valores de diseño en el código; `DateTime`/`Stopwatch`.
- Límite: `refresco_panel_hz` 2 (rango 1–4).

## Criterios de aceptación
- [x] CA-PUB015-1: GIVEN `refresco_panel_hz` = 2 y publicaciones a 50x con reloj inyectado WHEN pasan 10 s THEN el valor mostrado cambia como mucho 20 veces y es siempre el de la publicación vigente al vencer el intervalo. — `AtFiftySpeedTheShownValueChangesAtMostAtTheRefreshRate`, `TheNextRefreshWaitsTheWholeInterval`
- [x] CA-PUB015-2: GIVEN varios campos leídos en un refresco THEN todos tienen el mismo `Step`. — `EveryFieldOfARefreshComesFromTheSameStep`
- [x] CA-PUB015-3: GIVEN la partida en pausa THEN se mantiene la última publicación. — `InAPausedGameTheLastPublicationStays`
- [x] CA-PUB015-4: un valor de refresco fuera de 1–4 lanza `ArgumentOutOfRangeException`; el límite y el valor llegan como dato tipado (confirmado por el usuario, 2026-12-05: tipo de excepción; la validación de `data/` es del panel). — `ARateOutsideItsRangeIsRejected`, `ARangeThatMakesNoSenseIsRejected`
- [x] Determinismo: no toca la simulación. — solo `src/Presentation`
- [x] Rendimiento: sin asignaciones por fotograma. — `AFrameWithoutARefreshAllocatesNothing`

## Notas de implementación
- La publicación vigente se retiene: lo que dure más que su `Release` se copia.

## Fuera de alcance
- El panel y la lista (épica del panel). `capa_agua_refresco_hz` (épica del agua).

## Archivos
- src/Presentation/View/RefreshThrottle.cs
- src/Presentation/View/IRealTimeSource.cs
- tests/Presentation.Tests/View/RefreshThrottleTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/View/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RefreshThrottleTests"` → `Con error: 13, Superado: 0`: `System.NotImplementedException` en `RefreshThrottle` y, en los de rango, ninguna excepción.
**Verde final** (lo rellena /dev-story): mismo filtro, 13/13 (test `00e09255`, feat `c4337e51`). Batería completa: ver historia 012.

**Desviaciones y decisiones**:
- No se crea `View/IRealTimeSource.cs`: se reutiliza `Time/IRealTimeSource.cs`, ya integrado (indicado en el encargo de la sesión).
- El dato tipado es `RefreshSettings(Hz, MinHz, MaxHz)`; el intervalo se redondea hacia arriba.
- Antes del primer refresco, `Shown` vale `default`. En pausa vuelve a leer cada intervalo la misma publicación.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: RefreshThrottle, RefreshThrottleTests
1. Nada impide que el lector devuelva en `TShown` un objeto de la publicación, que no debe conservarse — Consecuencia: el panel leería un búfer reutilizado — Propuesta: deuda (disparador: historia del panel del colono).

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md; production/stories/publicacion-a-la-vista/historia-001-contrato-de-publicacion.md
- Desbloquea: panel y lista (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
