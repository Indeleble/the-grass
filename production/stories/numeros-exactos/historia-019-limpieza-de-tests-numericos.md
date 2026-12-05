# Historia 019: Limpieza de los tests numéricos

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-019
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), determinismo
**Pruebas**: vectores dorados de ADR-0004
**Requisitos**: TR-determinismo-003
**ADR**: ADR-0004 — Cantidades y reales (estado: aprobado)
**Resumen del ADR**: reales en `double` con `DetMath` propio y vectores dorados.
**Versión del ADR**: 2026-11-30
**Ensamblado**: tests
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: los vectores dorados no cambian de valor.
- Prohibido: perder casos al mover tests.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] TD-008: vectores dorados y ayudantes en un solo sitio, sin repetirse entre los tres archivos de `DetMath` (refactor).
- [ ] TD-009: los tests que comprueban dos cosas quedan separados.
- [ ] TD-034: `ExpMin`/`LogMin` del primer dominio tienen un nombre que lo dice.
- [ ] TD-033: la exponencial de referencia en `decimal` vive en `DecimalReference` (refactor).
- [ ] TD-032: `RingPoint` tiene una comprobación que no repite la fórmula de la implementación.
- [ ] Los valores dorados son los mismos y no se pierde ningún caso.

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04.
- Son 7 archivos: antes de `/dev-story` hace falta el permiso del usuario; sin él, TD-033 sale de la historia.
- **Permiso dado (2026-12-05):** el usuario permite los 7 archivos, con TD-033 incluida.

## Fuera de alcance
- Cambios en `DetMath` o en las distribuciones.

## Archivos
- tests/Simulation.Tests/Numerics/DetMathExpLogTests.cs
- tests/Simulation.Tests/Numerics/DetMathTrigTests.cs
- tests/Simulation.Tests/Numerics/DetMathPowAndConversionTests.cs
- tests/Simulation.Tests/Numerics/DetMathGoldenVectors.cs (nuevo)
- tests/Simulation.Tests/Numerics/DistributionsTests.cs
- tests/Simulation.Tests/Numerics/NormalReference.cs
- tests/Simulation.Tests/Numerics/DecimalReference.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: toda la batería en verde antes y después.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-009-distribuciones.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
