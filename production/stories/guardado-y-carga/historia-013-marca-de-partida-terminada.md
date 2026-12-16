# Historia 013: Marca «Terminada» en la cabecera y carga de una partida terminada

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r3-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 22; `partida/inicio-y-fin` (aprobada), caso 12 y regla 13
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-24 (parte de formato); `partida/inicio-y-fin/pruebas.md`, CA-30
**Requisitos**: TR-guardado-005
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D3, D4
**Resumen del ADR**: la cabecera lleva el paso y la marca de partida Terminada para el menú; el estado y su resumen van en la sección de partida.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada sistema exporta solo lo suyo.
- Prohibido: cargar a medias.
- Límite: —

## Criterios de aceptación
- [x] CA-30 (inicio y fin): GIVEN una partida Terminada guardada WHEN se carga THEN entra En pausa y Terminada con su resumen. — `FinishedGame_LoadsPausedAndFinishedWithItsSummary`
- [x] CA-GUA013-1: la cabecera leída sola dice si la partida está Terminada. — `TheHeaderReadAlone_SaysWhetherTheGameIsFinished`
- [x] Determinismo: mismo hash tras cargar.
- [x] Rendimiento: sin impacto.

## Notas de implementación
- El estado y el resumen los exporta estado-de-la-partida (historia 006 de esa épica); aquí solo la marca y la carga desde archivo.

## Fuera de alcance
- Panel de final: Presentación.

## Archivos
- src/Simulation/Saving/SaveHeader.cs
- src/Simulation/Saving/SaveCoordinator.cs
- src/Simulation/Saving/StateSectionSet.cs
- tests/Simulation.Tests/Guardado/FinishedGameSaveTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (commit 04150177): 5 de 5 — `NotImplementedException` en `SaveHeader.StampedWith` y `Expected: True · Actual: False` en `StateSectionSet.Finished`.
**Verde final** (commit 28f80da1; batería completa al cerrar la sesión): 6198 + 697 tests en verde, build sin warnings, format sin cambios.
**Soak**: aplazado (sin línea base).

## Desviaciones y decisiones
- La marca se toma del estado en la misma frontera que las secciones (`StateSectionSet.Finished`); quien escriba el archivo completa su cabecera con `SaveHeader.StampedWith(estado)`, que pone paso y marca.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SaveHeader, SaveCoordinator, StateSectionSet
1. Nada obliga a pasar la cabecera por `StampedWith` — Consecuencia: un anfitrión que la olvide escribe una partida terminada como en curso y el menú la muestra mal — Propuesta: deuda (disparador: historia 015 o la primera que escriba un guardado a disco).

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-006-cabecera.md; production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md; production/stories/estado-de-la-partida/historia-006-guardado-del-estado-y-resumen.md
- Desbloquea: ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
