# Historia 014: Fertilidad y probabilidad de concepción

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/cadena-ciclo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), F5 y F6, casos 19 y 31
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-25, CA-29, CA-92, CA-50 (concepción)
**Requisitos**: TR-ciclo-001, TR-ciclo-002
**ADR**: ADR-0004 — Números exactos (estado: aprobado)
**Resumen del ADR**: factores como `Ratio`, probabilidades como `Chance` en enteros, tablas interpoladas sin deriva.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `p_concepcion` = min(1, tasa × fertilidad_mujer × fertilidad_hombre × `dias_naturales_del_dia` / 365,25), con la fertilidad de cada uno interpolada linealmente de su tabla y 0 fuera de rango.
- Prohibido: tablas o tasas en el código; una pareja que no sea de mujer y hombre.
- Límite: O(1) por pareja y día.

## Criterios de aceptación
- [ ] CA-25: GIVEN una pareja de una mujer de 25 años y un hombre con fertilidad 1 WHEN se calcula `p_concepcion` THEN vale 0,0075; con una mujer de 17,0 años, 0,00375; de 36 años, 0,00675; de 45 años o más y de 16 o menos, 0.
- [ ] CA-92: GIVEN un hombre cuya edad da fertilidad 0,5 en `male_fertility_by_age` THEN `p_concepcion` es la mitad que con fertilidad 1; con fertilidad 0 no hay concepción (y a los 65 y más, 0; a los 16 y 17, 0).
- [ ] CA-29 (parte de fórmula) y CA-50: GIVEN pareja de dos mujeres, de dos hombres, mujer de 45 años o hombre de 65 THEN `p_concepcion` vale 0; el primer día parcial de las 06:00 vale 0,005625.

## Notas de implementación
- La fertilidad de la mujer y del hombre se leen de sus tablas de `data/` (`female_fertility_by_age`, `male_fertility_by_age`); la edad, de la 006.
- Para `Ratio × Ratio × Ratio` usar el intermedio de 128 bits (ADR-0004).

## Fuera de alcance
- Historia 015: condiciones y sorteo. Historia 016: gestación.

## Archivos
- src/Simulation/Settlers/Lifecycle/ConceptionChance.cs
- src/Simulation/Settlers/Lifecycle/FertilityTable.cs
- tests/Simulation.Tests/Settlers/Lifecycle/ConceptionChanceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ConceptionChanceTests` — `Con error: 25, Superado: 0, Total: 25`. Todos por `System.NotImplementedException` en las firmas de `ConceptionChance` y `FertilityTable`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 003, 006, 008 (la interpolación de tablas se comparte)
- Desbloquea: 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
