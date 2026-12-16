# Historia 006: Apilar desde la ficha, pilas y esquinas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: **Bloqueada**
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-006
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Bloqueada por
- [005](historia-005-editar-un-muro-desde-la-ficha.md) (la ficha del muro).
- Terraformación 034 (apilar), 035 (la pila bloquea) y 037 (esquinas entre encargos): sin hacer.

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 23 (apilar y esquinas); `mundo/terraformacion`, reglas 9b y 9c
**ADR**: ADR-0003, ADR-0010, ADR-0027 (aprobados)
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0010 2026-12-01; ADR-0027 2026-12-08
**Decisiones**: D82 a D84, D98, D106
**Ensamblados**: Presentation, Game · **APIs de Godot**: `Control`

## Criterios de aceptación
- [ ] CA-103: apilar madera sobre piedra es un encargo propio; un muro nuevo sobre sus celdas da `celda_con_muro` y el motivo remite a editar o apilar.
- [ ] CA-104: la ficha de una pila lista sus muros de abajo arriba; lo cargado se ve desactivado con `muro_con_carga` y «ampliar» no.
- [ ] CA-108: la ficha de una celda de esquina lista los dos muros.

## Archivos (orientativos)
- src/Presentation/Tools/WallSheetActions.cs
- src/Presentation/Tools/WallStackList.cs
- src/Game/Tools/WallSheet.cs
- data/locale/en/ y data/locale/es/

## Casos de prueba
CA-103, CA-104 y CA-108 de `pruebas.md`.

## Evidencias
Test xUnit de la lista y las acciones, y captura revisada por el usuario.

## Dependencias
- Depende de: lo de «Bloqueada por».

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
