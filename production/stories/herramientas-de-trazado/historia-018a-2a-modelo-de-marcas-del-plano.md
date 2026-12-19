# Historia 018a-2a: Modelo de marcas del plano (clase y texto de cada parte, sin Godot)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: la 018a-2 (r324) comprobó que `src/Game/Tools` no puede nombrar `Simulation.Geometry`, `.Preview` ni `.Roads` (`ArchitectureTests.Game_NamesNoWorkingStateOfTheSimulation`) y que la clave `"tools.reason." + code` rompe `NoLiteralsInCodeTests`. La solución es un modelo en `Presentation`.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 3 (validez a la vista, nunca solo por color) · **ADR**: ADR-0011, ADR-0017, ADR-0027 (aprobados)

## Contexto
`RoadToolNode` (Game) recibe hoy un `PreviewResult` y dibuja. Eso obliga a Game a nombrar tipos de simulación. El modelo se mueve a `src/Presentation/Tools`: recibe el `PreviewResult` y entrega, por parte del plano, una clase propia de presentación y las `TextKey` resueltas; Game solo dibuja ese modelo (018a-2).

## Criterios de aceptación
- [ ] CA-H018a2a-1: dado un `PreviewResult` con partes de varias clases (construible, con problema, con aviso), el modelo da por cada parte una clase de presentación propia (no el tipo de `Simulation.Preview`) y el tramo del trazo que cubre en un tipo de `Presentation` (sin `Mm2` en la superficie pública que usará Game).
- [ ] CA-H018a2a-2: cada código de motivo de `RoadPlanReasons` tiene una entrada en una tabla código→`TextKey` del propio modelo, escrita como literales completos (`tools.reason.<código>`), de modo que `NoLiteralsInCodeTests` los comprueba contra `data/locale/en`; un código desconocido da una clave de motivo genérica (que también existe en `en` y `es`), nunca una excepción.
- [ ] CA-H018a2a-3: sin resultado actual (`null`) el modelo es «calculando» (`tools.status.calculating`); con error de consulta es `tools.status.query_failed`.
- [ ] CA-H018a2a-4: el modelo no reserva memoria por fotograma al releerse con el mismo resultado (se compara por referencia o por versión).
- [ ] CA-H018a2a-5: `ArchitectureTests` y `NoLiteralsInCodeTests` en verde con el modelo; ninguna clase de `src/Game` nombra los espacios `Simulation.Geometry`, `.Preview`, `.Roads` tras adaptar la 018a-2.

## Archivos
Producción: 2, contados el 2026-12-19 contra `main`.
- src/Presentation/Tools/PlanMarkModel.cs (nuevo: modelo y tabla código→clave)
- src/Presentation/Tools/PlanMarkClass.cs (nuevo: clase de presentación de una parte)
- Tests (no cuentan): tests/Presentation.Tests/Tools/PlanMarkModelTests.cs

## Fuera de alcance
Dibujar (018a-2), la consulta real (018b-1), confirmar (018b-2).

## Evidencias
**Exigido**: test xUnit antes que la implementación y en verde (Lógica). Fallo inicial con aserción (firmas que compilan primero).

**Fallo inicial** (commit `test(herramientas-018a-2a)`): con el esqueleto (`Marks` vacío) `PlanMarkModelTests` falla: `Assert.NotSame() Failure: Values are the same instance` (`ANewResult_GivesANewList`), `Assert.Equal([Buildable, NotBuildable], ...)` y `Assert.Single(model.Marks)` por lista vacía, y `Marks[0]` fuera de rango en el resto.

**Verde final**: `PlanMarkModelTests` 25/25 en verde; batería rápida en verde (Presentation 1849, Simulation 8650); lentas de `Content` (381) y `Session` (30) en verde (clase y textos, tramo en metros, un caso por código de `RoadPlanReasons`, código desconocido, calculando, consulta fallida, versión ajena, misma lista sin cambios, trazo de un punto, parte sin respuesta). Con las claves `tools.reason.unknown` en `en` y `es`.

## Notas de implementación
- `PlanMarkModel(ToolPlan)` + `Show(PreviewResult?)` + `Marks`: una `PlanMark(Class, Texts: TextKey, Metres: Vector2)` por trazo con ≥ 2 puntos (el trazo en curso incluido). `Mm2` solo se usa dentro del modelo; la superficie pública no lo muestra.
- Se reconstruye solo si cambia `ToolPlan.Version` o el resultado; si no, devuelve la misma lista (sin reservas por fotograma).
- Código de motivo desconocido → `tools.reason.unknown` (clave nueva en `en` y `es`, antes no existía).

## Revisión de código
Revisión previa independiente (2026-12-19), hallazgos de esta historia, arreglados: (1) «consulta fallida» solo si el fallo es de la versión actual (test `AFailureForAnotherVersionOfThePlan_SaysCalculating_NotFailed`, fallo inicial `Expected tools.status.calculating / Actual tools.status.query_failed`, commit `bd2c7a37`); (6) `PlanMarkModel.MinPointsOfAPart` es la única definición del modelo y de las muestras, y dos tests lo cruzan con `RoadPlanAssembler`. Detalle en la ficha 018a-2.
Pasada propia tras el filtro (`comprobar-premisas`, batería rápida): sin hallazgos serios.
- Arquitectura: el modelo vive en `Presentation`, sin Godot; solo nombra tipos de Simulation para leer el resultado. OK.
- Datos/textos: todas las claves son literales completos de `new TextKey("...")`, comprobadas por `NoLiteralsInCodeTests`. OK.
- Determinismo y memoria: sin azar ni tiempo; reconstrucción solo ante cambio. OK.
- Menor: `PlanMarkModel` mantiene una copia de la tabla código→clave que hay que ampliar a mano con cada código nuevo de `RoadPlanReasons`; el test `EveryReasonCodeOfTheEvaluator_HasItsOwnKey` falla si se olvida.

## Dependencias
- Depende de: 018a-1 (hecha). Desbloquea: 018a-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A; lo visible es la 018a-2)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria-b.md (commit cc04f63f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-19: revision independiente previa APROBADA, bateria completa 2026-12-19-bateria-b PASS; sin captura ni medicion pendiente del usuario.
