# Historia 013: Marca «Terminada» en la cabecera y carga de una partida terminada

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada — `[PREGUNTA]` de TR-guardado-006 (la cabecera)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/guardado-y-carga-013-marca-de-partida-terminada
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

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
- [ ] CA-30 (inicio y fin): GIVEN una partida Terminada guardada WHEN se carga THEN entra En pausa y Terminada con su resumen.
- [ ] CA-GUA013-1: la cabecera leída sola dice si la partida está Terminada.
- [ ] Determinismo: mismo hash tras cargar.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- El estado y el resumen los exporta estado-de-la-partida (historia 006 de esa épica); aquí solo la marca y la carga desde archivo.

## Fuera de alcance
- Panel de final: Presentación.

## Archivos
- src/Simulation/Saving/SaveHeader.cs
- src/Simulation/Saving/SaveCoordinator.cs
- tests/Simulation.Tests/Guardado/FinishedGameSaveTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-006-cabecera.md; production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md; production/stories/estado-de-la-partida/historia-006-guardado-del-estado-y-resumen.md
- Desbloquea: ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
