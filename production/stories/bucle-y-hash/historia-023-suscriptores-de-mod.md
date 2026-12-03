# Historia 023: Suscriptores de mod en la fase 4 por `ModApi`

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Bloqueada — ADR-0021 sin aprobar: `/architecture-decision aprobar ADR-0021`
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/bucle-y-hash-023-suscriptores-de-mod
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12 (fase 4)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15b, CA-23e
**Requisitos**: TR-tiempo-013, TR-mods-002
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (sin aprobar); ADR-0002 D4 (estado: aprobado)
**Resumen del ADR**: pendiente de ADR-0021 (superficie, estado del mod en el hash, límites).
**Versión del ADR**: ADR-0002 2026-12-01; ADR-0021 pendiente
**Ensamblado**: ModApi, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: orden por identificador de mod; solo leen y emiten.
- Prohibido: que un mod escriba estado.
- Límite: los de ADR-0021.

## Criterios de aceptación
*Provisionales; se fijan al aprobar ADR-0021.*
- [ ] CA-23e: dos mods reales de prueba suscritos corren por identificador y emiten comandos aplicados en k + 1.
- [ ] CA-B023-1: el estado de un mod entra en el hash.

## Notas de implementación
- La fase y su orden ya existen (historia 008).

## Fuera de alcance
- Carga de ensamblados.

## Archivos
- Se fijan al aprobar ADR-0021.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más /soak-test.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ADR-0021; production/stories/bucle-y-hash/historia-008-suscriptores-externos.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
