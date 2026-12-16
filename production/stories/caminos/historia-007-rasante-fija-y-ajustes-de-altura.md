# Historia 007: Alzado «rasante fija» y ajustes de altura

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r114-caminos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 1 (prioridad de alturas), 4, F2 y F3
**Pruebas**: `pruebas.md` (en borrador), CA-03, CA-04, CA-14, CA-15, CA-16, CA-16b, CA-17
**Requisitos**: TR-cam-008
**ADR**: ADR-0016 (aprobado); ADR-0004 (aprobado)
**Resumen del ADR**: números exactos; un solo redondeo (`GeoRound`).
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: redondeo único.
- Prohibido: cambiar tramos ya construidos al ajustar.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] CA-14 y CA-15: rampa uniforme, también en curva (4 m en 50 m = 4,57°).
- [x] CA-16 y CA-17: ajuste al límite (7,03 m con 8°); manda min(tipo, jugador).
- [x] CA-03, CA-04 y CA-16b: la altura de una unión manda y, si excede, no es construible.
- [x] El plano muestra la altura original y la ajustada.

## Notas de implementación
- Los muros automáticos (CA-49b) necesitan terraformación: quedan fuera y se anotan.

## Fuera de alcance
- Cortes, rellenos y taludes (terraformación).

## Comprobado contra main (2026-12-13, 708d7144)
- Dependencias hechas: caminos 004 y 006. Los nodos sobre un tramo que sigue el terreno toman `RoadPlanElevation.HeightOf` (pendiente de la 006).
- `RoadPlanSection` gana `ProfileMode` y `SlopeLimitPpm` (el límite del jugador, también para «seguir el terreno», regla 3).
- CA-14, segunda parte (un encargo de terraformación por tramo): es de obras, fuera de esta historia.

## Archivos
6 sin tests (el máximo):
- src/Simulation/Roads/FixedGradeProfile.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/TerrainFollowingProfile.cs
- src/Simulation/Roads/RoadPlan.cs
- src/Simulation/Roads/RoadPlanReasons.cs
- src/Simulation/Roads/RoadPlanJunctions.cs
- tests: Roads/FixedGradeProfileTests.cs, Roads/RoadTestWorld.cs, Roads/TerrainFollowingProfileTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (2026-12-13): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Roads"` → 20 fallan (los de `FixedGradeProfileTests`: `NotImplementedException`, motivo `adjusted_height` ausente o alzado tratado como «seguir el terreno»), 154 pasan.
**Verde final** (2026-12-13): `dotnet test TheGrass.sln --filter "Category!=Slow"` → 1259 + 7258 en verde; build sin avisos y `dotnet format --verify-no-changes` limpio. No hay pruebas lentas en `Roads`. Sin soak (orden de la sesión).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS (hecha por la misma sesión)
1. Identificador nuevo `adjusted_height` (original y ajustada, en 0,1 mm) — Consecuencia: falta en el glosario — Propuesta: lo añade la principal.
2. [PREGUNTA: aplicada la recomendada] La plataforma de una unión solo se limita por `max_terrain_adjustment_m` si la alcanza algún camino que sigue el terreno — Consecuencia: entre rasantes fijas la diferencia queda para los cortes y rellenos.
3. [PREGUNTA: aplicada la recomendada] Un nodo compartido por dos tramos del plano toma la altura del primero dibujado; una altura escrita gana al terreno aunque sea de un tramo posterior.
4. El constructor de `PlanNodeHeights` tiene 5 parámetros — justificado: son las entradas puras de un cálculo interno.
5. Los muros automáticos (CA-49b) siguen fuera: necesitan terraformación.

## Dependencias
- Depende de: production/stories/caminos/historia-004-evaluador-nodos-cruces-y-solapes.md; historia-006-alzado-seguir-el-terreno.md
- Desbloquea: historias 010 y 017 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
