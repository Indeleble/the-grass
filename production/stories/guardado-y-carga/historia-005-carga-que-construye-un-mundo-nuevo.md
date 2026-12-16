# Historia 005: La carga construye un mundo nuevo o no cambia nada

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r3-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), reglas 20 y 25
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-28 (estado: En pausa a 1x), CA-30 (sin tocar la partida en curso)
**Requisitos**: TR-guardado-002
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D13 (pasos 5 a 8), D14
**Resumen del ADR**: se importan las secciones en orden, se reconstruye lo derivado, se compara el hash y solo entonces se sustituye el mundo; nunca hay carga parcial.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la carga construye un mundo nuevo y solo sustituye si termina bien; comprueba el hash y entra En pausa a 1x.
- Prohibido: cargar a medias.
- Límite: —

## Criterios de aceptación
- [x] CA-GUA005-1: GIVEN secciones válidas WHEN se cargan THEN se importan en orden ordinal de `SystemId`, después corre `RebuildDerived` de todos, el hash es el guardado y el mundo nuevo está en pausa en el paso k. — `AtomicLoadTests.ValidSave_*`, `Systems_AreImportedInOrdinalOrderAndRebuiltAfterwards`
- [x] CA-GUA005-2: GIVEN una sección con validación fallida, una sección que falta o un hash distinto THEN `LoadResult` rechaza nombrando la sección y la partida en curso conserva su hash. — `SectionThatFailsValidation_*`, `MissingSection_*`, `OtherHashThanTheFooter_*`, `RejectedLoad_*`
- [x] CA-GUA005-3: GIVEN un ID ausente THEN el rechazo lleva la lista (historia 003) y nada cambia. — `MissingContentIds_AreRejectedWithTheirList`
- [x] CA-GUA005-4: ids de entidad no crecientes o ≥ `siguiente_id` se rechazan como corruptos. — `TableLoadTests` (escrito con entidades 009, que da `TableImport`)
- [x] Determinismo: cargar es exacto: mismo hash que al guardar. — `ValidSave_*`
- [x] Rendimiento: sin presupuesto aquí.

## Notas de implementación
- `RejectedLoad` y `LoadResult` como datos, no como excepciones que salen del coordinador.
- La velocidad 1x es del planificador (Presentación): aquí el resultado indica «En pausa».

## Fuera de alcance
- Leer archivo, mods y `data/`, regenerar el valle (pasos 1 a 4 de D13): historias 010, 014, 015 y la épica del terreno.

## Archivos
- src/Simulation/Saving/WorldLoader.cs (nuevo)
- src/Simulation/Saving/LoadResult.cs
- src/Simulation/Saving/SaveCoordinator.cs
- src/Simulation/Saving/StateSectionSet.cs
- tests/Simulation.Tests/Guardado/AtomicLoadTests.cs, SavedGame.cs, ContentSystems.cs, FakeWorld.cs, TableLoadTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (commit 1d208b9b): `dotnet test --filter AtomicLoadTests` — 11 de 11 con `System.NotImplementedException` en `WorldLoader.Load`.
**Verde final** (commit 3f89a8c3; batería completa al cerrar la sesión): build sin warnings, format sin cambios, 6198 + 697 tests en verde.
**Soak**: aplazado (sin línea base). SimCli `--seed 1 --days 2`: día 2, 24:00, total=dac4918ab4d554aa.

## Desviaciones y decisiones
- `WorldLoader.Load` recibe el `Stream`, una función que construye el mundo nuevo y un `ContentIdResolver` propio de esa carga. El resultado entrega el mundo; sustituir el actual es del anfitrión.
- `StateSectionSet.Restore` pide un contexto antes de cada llamada a un sistema, para saber cuál usa cada ID y cuál falla.
- «En pausa» es `LoadResult.EntersPaused`.
- `[PREGUNTA: aplicada la recomendada]` Si un sistema falla y además faltan IDs, el rechazo es «faltan IDs»: la lista puede quedar incompleta si el fallo corta la importación.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: WorldLoader, LoadResult, StateSectionSet
1. `GameStateMachine.RebuildDerived` publica antes de que el cargador compare el hash — Consecuencia: si el anfitrión da al mundo nuevo el mismo `GameStateChannel` que a la partida en curso, la vista recibe el estado de un guardado rechazado — Propuesta: deuda (disparador: primera historia que cargue una partida desde `Game`).

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-004-continuidad-en-memoria.md; épica entidades
- Desbloquea: historias 010 y 015

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
