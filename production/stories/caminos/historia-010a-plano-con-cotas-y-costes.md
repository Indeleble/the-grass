# Historia 010a: El plano publica cotas y costes

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r135-caminos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: decisión D72; primera parte de la 010.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 3, 4, 6 y F5
**Pruebas**: CA-96 de `mundo/terraformacion/pruebas.md` (parte de cotas)
**Requisitos**: TR-cam-008, TR-trazado-010
**ADR**: ADR-0016 (aprobado), D7 y D8; ADR-0004 (aprobado)
**Resumen del ADR**: el evaluador es puro, solo recibe lectores y publica partes, motivos y costes que entran en la huella.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cantidades exactas; IDs en inglés.
- Prohibido: que el evaluador reciba un puerto de escritura.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] Costes del plano (pendientes desde la 009): el plano publica el trabajo de la superficie de cada tramo (`build_hours_per_m2` de su tipo) y el de su terraformación. Sin pasarelas, la madera es cero. — `Costs_SurfaceWork_…`, `Costs_AddTheWorkOfTheSegmentsOfTheEarthworks`
- [x] CA-96 (terraformación): la plataforma de una unión en ladera de 10° es horizontal de lado y baja 10° en el sentido de la ladera. (Aquí, las cotas que publica el plano; la completa 010b.) — `Platform_OnATenDegreeSlope_…`
- [x] El plano da, por tramo, la cota de cada celda de su franja y las plataformas de sus uniones, con la misma forma que pide el puerto de terraformación (`TargetCell`, `JunctionPlatform`). — `Strip_…`, `Platform_OfFixedGradesOnly_…`, `Earthworks_AreAskedForTheShapeThePlanPublishes`

## Notas de implementación
- La interfaz de lectura de movimientos de tierra (evaluar un encargo sin crearlo, con la firma de `IRoadWorkOrders.Evaluate`) se declara en `IWorldReaders.cs`; los tests usan un doble. La implementa terraformación en la 010b (una línea en `RoadWorkOrders.cs`), para no chocar con terraformación 014c.
- El trabajo de terraformación es la suma de `Work` de los `Segments` de la evaluación.
- `[PREGUNTA: aplicada la recomendada]` El trabajo se publica con un solo ID de coste, `road_work`, en milisegundos.
- Las plantas no se cuentan aún: no hay lector de plantas (llegan en la 010c, con doble).
- Las tasas llegan a `RoadPlanRules` como argumentos ya convertidos; quién las lee de `data/` es el montaje.
- Son 6 archivos de `src/`, sin margen: un séptimo obliga a parar y consultar.

## Fuera de alcance
- `roads.build`, red como lector y encargos (010b). Plantas (010c). Pasarelas (010d). Muros automáticos.

## Archivos
- src/Simulation/Roads/RoadPlan.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlanJunctions.cs (hoy calcula las plataformas y no las publica)
- src/Simulation/Roads/TerrainFollowingProfile.cs
- src/Simulation/Roads/RoadPlanSurface.cs (nuevo)
- src/Simulation/Preview/IWorldReaders.cs
- tests/Simulation.Tests/Roads/RoadPlanSurfaceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Roads.RoadPlanSurfaceTests"` → 10 fallan, 1 pasa.
- `System.NotImplementedException ... RoadPlanEvaluator.SurfacesOf` (franja y plataformas).
- `Assert.Equal() Failure: Expected [road_work, 144000000] Actual []` (costes).
- Pasa sin implementación solo `Costs_OfASectionThatIsNotBuildable_AreNone`: es la guarda de lo que no debe cobrarse.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow"` → 7511 (Simulation) y 1303 (Presentation) pasan, 0 fallan; `Roads` no tiene lentas y `data/` no cambia. Build sin warnings; `dotnet format --verify-no-changes` OK. Sin soak (cierre sin soak). Los dobles de `IWorldReaders` de `Roads` (`RoadTestWorld`, `…Junctions`, `…Topology`) ganan `Earthworks`.

**Decisiones propias** (`[PREGUNTA: aplicada la recomendada]`):
- Las cotas salen por `RoadPlanEvaluator.SurfacesOf`; los costes, por `Evaluate`.
- Un tramo no construible o reutilizado no tiene coste.
- El área de la superficie es largo construido × ancho.
- La terraformación de un camino sin confirmar se consulta con el último `RoadGroupId` admitido.
- `IWorldReaders.Earthworks` tiene una implementación por defecto que lanza, para no tocar los dobles de otros módulos.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los seis de `src/`
1. Las celdas de un nodo cuentan en la terraformación de todos sus tramos, y el área de los cruces, dos veces en la superficie (F5, regla 6). — Consecuencia: el plano enseña más trabajo del que costará en uniones. — Propuesta: deuda (disparador: 010b, cuando existan los encargos; necesita el área de la unión, fuera de esta historia).
2. La franja no lleva la rampa `junction_ramp_m` entre la plataforma y el perfil (ADR-0016 D4). — Consecuencia: en terreno curvo puede quedar un escalón al borde de la plataforma. — Propuesta: deuda (disparador: 010b, antes de crear encargos).
3. `IWorldReaders.Earthworks` no es obligatorio. — Consecuencia: unos lectores que lo olviden fallan al ejecutar, no al compilar. — Propuesta: deuda (disparador: 010b, al escribir `WorldCapture` o los lectores del estado).
4. Si terraformación rechaza un tramo, el plano no lo dice: solo pierde el coste de sus movimientos. — Consecuencia: se vería construible algo que el encargo rechaza. — Propuesta: deuda (disparador: 010b).
5. `CheckPlatform` pasaba de 30 líneas y además publicaba. — Propuesta: arreglado en 43ed9bac (`LayPlatform` y `Publish`).

## Dependencias
- Depende de: production/stories/caminos/historia-005-evaluador-uniones-y-limites.md a historia-009-trabajo-madera-y-plantas.md; production/stories/terraformacion/historia-014a-1-puerto-lector-y-grupo-del-camino.md y historia-014a-2-plataforma-de-la-union.md (todas implementadas)
- Desbloquea: production/stories/caminos/historia-010b-confirmar-el-plano.md
- En paralelo con: production/stories/terraformacion/historia-014c-cancelar-y-leer-el-encargo-de-un-camino.md (sin archivos comunes)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
