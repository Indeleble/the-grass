# Historia 001: El encargo de excavar guarda la forma dibujada

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: `sesion/r1093-forma-excavada` · **Última actualización**: 2026-12-28
> **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017, ADR-0010, ADR-0012 (aprobados; notas del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 1. Precedente: la línea del muro (terraformación 050c).

## Criterios de aceptación
- [x] La orden de confirmar un encargo de excavar puede llevar su forma: eje (línea y arcos), ancho y cota del fondo, en enteros de milímetro. Test antes. (`ExcavationShapeTests.Codec_*`, `CheckShape_*`)
- [x] El encargo la guarda; guardar, cargar y repetir la partida la conservan y dan el mismo hash. (`Confirm_TheOrderKeepsItsShapes_*`, `Saving_*`)
- [x] Sube la versión de la orden y de la sección; una orden o un encargo sin forma siguen valiendo. (`Register_DeclaresTheVersionWithShapes`, `Codec_ReadsVersionEight*`, `Saving_ASectionOfVersionThree_*`)
  - Alcance real: el lector de la sección admite la versión 3 y la orden de la versión 8 se lee sin forma, pero la carga real rechaza cualquier sección con otra versión (`StateSectionSet`, `FormatVersionCheck`): **las partidas guardadas antes de esta rama no se cargan**. Pasa con cada subida de versión y ADR-0012 lo permite.
- [x] La simulación excava las mismas casillas que hoy. (`Confirm_WithAShape_DigsTheCellsItWouldDigWithoutOne`)

## Archivos (6)
`ConfirmWorkOrder.cs`, `ConfirmWorkOrderCodec.cs`, `ConfirmWorkOrderHandler.cs`, `WorkOrders.cs`, `WorkOrders.Saving.cs`, `WorkOrderBatch.cs` (cada encargo de un lote lleva también sus formas)

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ExcavationShapeTests|FullyQualifiedName~Register_DeclaresTerraformingConfirm"`, con firmas vacías):
- `Register_DeclaresTheVersionWithShapes`: `Assert.Equal() Failure · Expected: 9 · Actual: 8`.
- `CheckShape_AShapeNeedsTwoPointsAWidthAndAPiecePerSegment(points: 1…)`: `Expected: False · Actual: True`.
- `Saving_AShapeThatNoCommandCanSend_IsRejected`: `Assert.Throws() Failure: No exception was thrown`.
- `Confirm_…`, `Saving_…`: `System.NotImplementedException` en `WorkOrders.ShapesOf`.

**Verde final** (2026-12-28, con la 002): `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3543 de 3543 y Simulation 11268 con 1 omitida. Lentas en Release de `World`, `Session`, `SimCli` y publicación: 71 de 71. SimCli con río, semilla 1: día 1 12:00 `b51f042d117a7f13` y 24:00 `6afe0a3b8f8d1725`, sin cambio. Las dos huellas fijadas de la sección (`WorkOrdersSavingTests`, `WorkOrdersStableHashTests`) cambian a propósito.

**Verde final tras los arreglos de la revisión** (2026-12-28): rápidas de la solución, Presentation 3543 de 3543 y Simulation 11281 con 1 omitida; lentas en Release de `World` y publicación, 5 de 5; SimCli con río, semilla 1: día 1 12:00 `b51f042d117a7f13` y 24:00 `6afe0a3b8f8d1725`, sin cambio.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada, unidades de `Elevation` (0,1 mm)]` La cota del fondo va en la unidad entera del terreno, no en mm: la vista la compara exactamente con la de la casilla.
- `[PREGUNTA: aplicada la recomendada, puntos y un `Primitive` por tramo]` Eje como en los caminos (vacío = todo líneas). La herramienta de hoy solo traza líneas.
- Forma no válida (menos de 2 puntos, ancho no positivo, piezas que no casan): la orden se rechaza con `malformed_order` y la carga también.
- `ExcavationShape` va en `ConfirmWorkOrder.cs`, sin archivo nuevo.
- Un arco de la forma no puede tener una flecha mayor que media cuerda (`ArcSampling.FitsItsChord`); vale para la orden y para la carga.

## Revisión de código
Autorrevisión de la sesión (2026-12-28), sin hallazgos propios abiertos: sin Godot, sin reloj ni azar, sin números de diseño; la forma no interviene en la validación ni en los tramos. Falta la revisión independiente (toca `src/Simulation`), que reparte la principal.

Revisión independiente (`previa-r1093-forma-excavada.md`): m1 (arco imposible) arreglado, `CheckShape_AnArcOfAShapeFitsItsChord`; m4 (partidas anteriores y glosario) documentado.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas (los defectos saldran al jugar); decisiones menores sin recopilar
