# Historia 013: Mover `Ratio` a `ModApi`

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/numeros-exactos-013-mover-ratio-a-modapi
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09
**Requisitos**: TR-determinismo-004
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D1; ADR-0004 (estado: aprobado)
**Resumen del ADR**: los tipos numéricos exactos viven en `TheGrass.ModApi`, espacio de nombres `TheGrass.ModApi.Numerics`; `Simulation` los usa desde ahí y hay una sola implementación.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0004 2026-11-30
**Ensamblado**: ModApi (y Simulation, que pierde el tipo)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ModApi` solo la BCL; mismas prohibiciones numéricas que `Simulation`.
- Prohibido: duplicar el tipo en `Simulation`; referenciar `Simulation` o Godot desde `ModApi`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-N013-1: GIVEN la solución después del cambio THEN `Ratio` existe solo en `TheGrass.ModApi.Numerics`, en `src/ModApi/Numerics/`, y no queda ningún tipo `Ratio` en `Simulation`.
- [ ] CA-N013-2 (sin cambio de comportamiento): los tests de la historia 001 pasan sin cambiar ningún caso ni valor esperado; solo cambia el `using`.
- [ ] CA-N013-3: `ModApi` compila sin referencias a otros ensamblados del juego y el test de arquitectura sigue en verde.
- [ ] Rendimiento: sin impacto esperado — mismo tipo en otro ensamblado.

## Notas de implementación
- Commit propio de refactor (`CLAUDE.md`), sin ningún otro cambio. La clase y sus miembros quedan igual.
- Al ser un refactor no hay test nuevo en rojo: la evidencia es la suite en verde antes y después.
- Los tests se quedan en `tests/Simulation.Tests/Numerics/` (ADR-0021 «Migración»).
- `default(Ratio)` es de la historia 012, que va después.

## Fuera de alcance
- Cualquier cambio de la API de `Ratio`. La lista dorada de la superficie (historia 011).

## Archivos
- src/Simulation/Numerics/Ratio.cs (se borra)
- src/ModApi/Numerics/Ratio.cs (el mismo contenido, namespace nuevo)
- tests/Simulation.Tests/Numerics/RatioTests.cs (`using`)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica (refactor) · **Exigido**: tests de la historia 001 en verde antes y después del movimiento.
**Fallo inicial**: no aplica (refactor sin cambio de comportamiento).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md (implementada en `sesion/dev-numeros-001`, pendiente de /story-done e integración)
- Condición previa: permiso del usuario para la carpeta nueva `src/ModApi/Numerics/`. `/dev-story` lo pide antes de escribir.
- Va antes que: production/stories/numeros-exactos/historia-012-ratio-default-cero.md
- Desbloquea: historias 012, 002 y 007 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
