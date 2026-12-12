# Historia 020: Volcado del valle a la rejilla del terreno

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r3-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 9 («entrega»)
**Pruebas**: criterios de validación de ADR-0008 y ADR-0009
**Requisitos**: TR-mapa-001, TR-mapa-007
**ADR**: ADR-0009 D11; ADR-0008 D2, D3, D10 (aprobados)
**Resumen del ADR**: la generación entrega alturas, base de la columna, referencia de F3 y afloramientos; la rejilla es su dueña a partir de ahí.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `TerrainGrid` es el único dueño.
- Prohibido: modificar la base de la columna tras generar.
- Límite: memoria densa ≤ 128 MB a 4 km.

## Criterios de aceptación
- [x] GIVEN un valle generado WHEN se crea la rejilla THEN alturas, columna y sustratos de cada celda coinciden con el mapa generado. (`Grid_HoldsTheHeightsAndColumns…`)
- [x] Los afloramientos entran como estratos iniciales de la pila, apoyados en su base. (`Outcrops_AreStrata…`)
- [x] Guardar y volver a cargar regenerando el valle da el mismo hash (si la rejilla 011 está hecha). (`SavedAndLoadedOverTheValleyMadeAgain_…`)

## Notas de implementación
- La referencia de F3 es la superficie inicial, salvo en afloramientos (la base de la roca).

## Fuera de alcance
- Vista del terreno.

## Archivos
- src/Simulation/MapGeneration/TerrainHandOff.cs
- tests/Simulation.Tests/MapGeneration/TerrainHandOffTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `TerrainHandOffTests` en Release 3 de 3 con error (`NotImplementedException` de `TerrainHandOff.Of`).
**Verde final** (lo rellena /dev-story): `TerrainHandOffTests` 3 de 3; `dotnet format --verify-no-changes` limpio. Soak aplazado.

## Decisiones propias
1. `TerrainHandOff.Of` da el `InitialTerrain`; la rejilla se construye con su constructor de siempre. `src/Simulation/World/` sin cambios.
2. La ocupación inicial va vacía: generación no cierra ninguna celda.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED · Archivos: TerrainHandOff

## Dependencias
- Depende de: production/stories/rejilla-del-terreno/historia-004-columna-de-estratos.md; historia 018
- Desbloquea: render del terreno

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-12 · **Criterios**: 3 de 3 · **Desviaciones**: sin soak (no hay línea base; decisión del usuario del 2026-12-04); el límite de memoria (≤ 128 MB a 4 km) queda por medir (TD-418) · **Evidencias**: `TerrainHandOffTests`; build y format limpios; tests sobre `6371e8c7`, 7632 de 7634 (1 omitido; el único fallo, el presupuesto de tiempo del azar, pasa solo)
**Revisión**: /revisar-codigo APPROVED · **Captura**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» · se quedan como `[PREGUNTA: aplicada la recomendada]`, 2026-12-12.
