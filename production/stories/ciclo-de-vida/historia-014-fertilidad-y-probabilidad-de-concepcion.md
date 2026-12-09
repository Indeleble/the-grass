# Historia 014: Fertilidad y probabilidad de concepción

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/cadena-ciclo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-09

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
- [x] CA-25: GIVEN una pareja de una mujer de 25 años y un hombre con fertilidad 1 WHEN se calcula `p_concepcion` THEN vale 0,0075; con una mujer de 17,0 años, 0,00375; de 36 años, 0,00675; de 45 años o más y de 16 o menos, 0.
- [x] CA-92: GIVEN un hombre cuya edad da fertilidad 0,5 en `male_fertility_by_age` THEN `p_concepcion` es la mitad que con fertilidad 1; con fertilidad 0 no hay concepción (y a los 65 y más, 0; a los 16, 0; a los 17, 0,5).
- [x] CA-29 (parte de fórmula) y CA-50: GIVEN pareja de dos mujeres, de dos hombres, mujer de 45 años o hombre de 65 THEN `p_concepcion` vale 0; el primer día parcial de las 06:00 vale 0,005625.

## Notas de implementación
- La fertilidad de la mujer y del hombre se leen de sus tablas de `data/` (`female_fertility_by_age`, `male_fertility_by_age`); la edad, de la 006.
- Para `Ratio × Ratio × Ratio` usar el intermedio de 128 bits (ADR-0004).

## Fuera de alcance
- Historia 015: condiciones y sorteo. Historia 016: gestación.

## Archivos
- src/Simulation/Settlers/Lifecycle/ConceptionChance.cs
- src/Simulation/Settlers/Lifecycle/FertilityTable.cs
- src/Simulation/Settlers/Lifecycle/DeathRisk.cs (refactor: `YearlyRate`)
- src/Simulation/Settlers/Lifecycle/PartnerFormation.cs (refactor: usa `YearlyRate`)
- tests/Simulation.Tests/Settlers/Lifecycle/ConceptionChanceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ConceptionChanceTests` — `Con error: 25, Superado: 0, Total: 25`. Todos por `System.NotImplementedException` en las firmas de `ConceptionChance` y `FertilityTable`.
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln` — Simulation 3900 pasan, Presentation 598, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK. Soak aplazado: no existe SimCli.

## Decisiones propias y desviaciones
- Fertilidad del hombre a los 17: decidido por el usuario el 2026-12-09, es 0,5 (F5 interpola entre 16 → 0 y 18 → 1). Se queda el código y la tabla de `data/`; el CA-92 de esta historia queda corregido y la especificación ya lo está en `main`.
- «Fuera del rango» de la tabla es antes del primer punto o después del último; en el propio punto vale su valor. Así una tabla de un mod que no acabe en 0 también da 0 fuera.
- `ConceptionChance.Daily` recibe las dos fichas en cualquier orden y solo mira sexo y edad. Pareja, vida y condiciones de la regla 15 son de la 015.
- `Chance` de ADR-0004: la probabilidad se devuelve como `Ratio`, como F3 y F4; la tirada en enteros la hace quien sortea.
- Refactor previo (commit aparte): el `min(1, tasa × días en años)` de F3, F4 y F5 está solo en `YearlyRate`, dentro de `DeathRisk.cs` (archivo reclamado de más en esta sesión).
- Esta historia no tira azar: no declara ningún propósito. `conception` lo declarará la 015 (TD-130).
- Dependencias 003, 006 y 008 hechas; versión del manifiesto puesta a 2026-12-08b. Sin `/story-readiness` previo.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `ConceptionChance.cs`, `FertilityTable.cs`, `DeathRisk.cs`, `PartnerFormation.cs`, `ConceptionChanceTests.cs`
Comprobaciones: build sin warnings, format y tests en verde · ADR-0004: COMPLIANT · arquitectura: CLEAN · TDD: OK · Godot: N/A. Revisada por la misma sesión que implementó (sin subagentes).
1. `YearlyRate` (la usan muerte, pareja y concepción) vive en `DeathRisk.cs` para no pedir más archivos — Consecuencia: quien la busque no la encuentra por el nombre del archivo — Propuesta: deuda, moverla a su archivo (disparador: la próxima historia que toque `DeathRisk.cs`).
2. La probabilidad es un `Ratio` exacto que multiplica dos fertilidades interpoladas: con edades de fundadores de muchos decimales (del orden de 6 o más) en los dos de la pareja, el resultado podría no caber en `long` — Consecuencia: excepción `checked` en el paso diario; con las edades en la rejilla del calendario o con pocos decimales no ocurre — Propuesta: deuda (disparador: la historia que sortee la edad de los fundadores).
3. CA-92 de la historia y la nota de calibración de la especificación dicen que el hombre de 17 años tiene fertilidad 0; F5 y la tabla dan 0,5 — Consecuencia: quien calibre la natalidad inicial parte de un dato falso — Resuelta el 2026-12-09: el usuario confirma F5; historia y especificación corregidas, no es deuda.
Autorrevisión de la misma sesión, sin contexto limpio (anotado al cerrar).

## Dependencias
- Depende de: 003, 006, 008 (la interpolación de tablas se comparte)
- Desbloquea: 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-09 · **Criterios**: 3 de 3 · **Desviaciones**: soak aplazado (no existe SimCli); implementada dentro de una cadena; revisión de la misma sesión, sin contexto limpio · **Evidencias**: tests `ConceptionChanceTests` (fallo inicial 25 de 25 por `NotImplementedException`; verde final en Evidencias; `dotnet test TheGrass.sln` del 2026-12-09: Simulation 4011 en verde)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (autorrevisión) · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- Fertilidad 0,5 en el hombre de 17 años (F5 interpola; `data/`) · se queda, decidido por el usuario el 2026-12-09
- «Fuera del rango» de la tabla es antes del primer punto o después del último; en el punto vale su valor (`FertilityTable.cs`) · se queda, 2026-12-09
- `ConceptionChance.Daily` acepta las dos fichas en cualquier orden y devuelve un `Ratio` (`ConceptionChance.cs`) · se queda, 2026-12-09
- `YearlyRate` vive en `DeathRisk.cs` (TD-267) · se queda, 2026-12-09
