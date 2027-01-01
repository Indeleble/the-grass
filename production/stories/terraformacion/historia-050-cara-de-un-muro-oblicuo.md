# Historia 050: La cara de un muro oblicuo, en el pedido y en el plano

> **Épica**: terraformacion · **Estado**: Hecha (2026-12-26) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Rama**: `sesion/r806-terraformacion-050`
> **Origen**: TD-482 (`production/informes/deuda-tecnica.md`), tanda A1 de `triaje-deuda-y-errores-2026-12-24.md`
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), reglas 9 y 9a, F5 · **ADR**: ADR-0016 (aprobado)

## Decisión del usuario (2026-12-24)
Un muro trazado en oblicuo (la presa): **«Que siga la línea que se dibuja»**. La cara, el material y el trabajo corresponden a la línea, no a 8 direcciones.

## Problema
La cara de cada celda de muro sale de una de las 8 orientaciones (`Walls.cs`, `StepGeometry.LengthMm(facing)`): mide 2 m o 2,828 m, y en oblicuo no coincide con la línea.

## Diseño (técnico)
- `WallLine` gana `int? LengthMm`: el largo del tramo recto dibujado, en mm enteros (lo calcula quien crea el comando desde la línea; en la 088d, `FreeWallLines`).
- Con `n` celdas, el segmento `k` mide `⌊L·(k+1)/n⌋ − ⌊L·k/n⌋` mm: la suma es `L` exacta (mismo reparto que ADR-0020, D2, para las caras de acequia). El reparto cuenta las `n` celdas de la línea, lleven o no segmento (D101).
- Sin `LengthMm` (pedido sin línea dibujada) se mide como hoy, por orientación. Los dos lados que se miran para el desnivel y el apoyo siguen saliendo de la orientación: no cambian.
- `PlannedSection` gana el largo como propiedad `init`, sin cambiar su deconstrucción.
- El códec del comando sube de versión (7); las versiones anteriores se leen sin largo.

## Criterios de aceptación
Cifras de `data/`; los tests no las escriben.
- [x] CA-H050-1: un muro libre recto en oblicuo (30°), de altura constante y con segmento en todas sus celdas, con `LengthMm` = `L`: los largos de `PlannedSection` suman `L`, el trabajo de cada segmento es el de `FaceAreaCm2(su largo, su altura)` y la suma de las caras difiere de `L` × altura en menos de 1 cm² por segmento (truncado de `FaceAreaCm2`). Fallo inicial: la aserción del trabajo, que hoy sale de 2 m o 2,828 m por celda. El material se comprueba en la 050b (`CommittedEarth.WallNeeds`). — `Evaluate_AnObliqueWall_WorksTheFaceOfItsLine`, `Evaluate_AnObliqueWall_HasTheLengthAndTheFaceOfItsLine`, en las 16 direcciones cada 30° y 45°.
- [x] CA-H050-2: `L` que no divide exacto entre `n`: las longitudes difieren como mucho en 1 mm y suman `L`. Con coronación plana y una celda sin segmento, los demás miden lo mismo que si lo llevara: suman `L` menos el largo de esa celda. El producto `L·(k+1)` se calcula en 64 bits. — `Evaluate_ALengthThatDoesNotDivide_IsSharedOutToTheMillimetre` (hasta `int.MaxValue`), `Evaluate_ACellWithoutASection_KeepsItsShareOfTheLine`.
- [x] CA-H050-3: sin `LengthMm`, el plano es el de hoy (los tests existentes de muros no cambian). — `Evaluate_AWallWithoutALength_MeasuresByItsFacing` y `WallTests` sin tocar.
- [x] CA-H050-4: el comando ida y vuelta conserva `LengthMm`, también en un muro de un lote (`Batch`); un pedido de la versión 6 se lee sin él. `ConfirmWorkOrder.FaultOfWall` rechaza, con la forma del comando, `LengthMm` menor que el número de celdas (incluye ≤ 0). `Register_DeclaresTerraformingConfirm` pasa a fijar la versión 7; los tests de `WallTests` no cambian. — `Codec_WritesAndReadsBackTheLength_AlsoInABatch`, `Codec_ReadsVersionSixAsWallsWithoutALength`, `CheckShape_ALengthUnderAMillimetrePerCell_IsRejected`, `Register_DeclaresTerraformingConfirm`.

## Archivos
Producción: 5 (≤ 5): los 3 recontados contra `82291af3` (r776) y 2 de los arreglos de la previa (r807).
- `src/Simulation/World/Terraforming/Walls.cs` (`WallLine`, `PlannedSection`, cara de cada segmento)
- `src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs` (escritura y lectura del largo)
- `src/Simulation/World/Terraforming/ConfirmWorkOrder.cs` (ahí se declara `Version: 6` del comando, que pasa a 7; y `FaultOfWall` rechaza `LengthMm` menor que el número de celdas)
- `src/Simulation/World/Terraforming/WorkOrderValidation.cs` (la consulta comparte las comprobaciones de forma)
- `src/Simulation/Geometry/ChannelResolve.cs` (`ShareOfLength`, el reparto de un largo)

Tests: `WallLineLengthTests.cs` y `WorkOrderShapeTests.cs` (nuevos), `ConfirmWorkOrderTests.cs` (la versión 7) y `TerraformingPlanEvaluatorTests.cs` (el id `malformed_order`).

No espera a nada. Va antes de la 050b y de la 088d.

## Fuera de alcance
El muro ya levantado (subida al estado, demolición y piedra comprometida): [050b](historia-050b-el-muro-levantado-conserva-su-largo.md), que va justo detrás y **antes de cerrar la 088d3**. Hasta la 050b, demoler o contar la piedra de un muro oblicuo sigue midiendo por orientación. El largo por tramo al ampliar torciendo (épica muros-editables).

## Deuda
TD-482: se paga entre esta y la 050b.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~WallLineLengthTests|FullyQualifiedName~Register_DeclaresTerraformingConfirm"`, con solo las firmas (`WallLine.LengthMm`, `PlannedSection.LengthMm`). Fallan por su aserción:
```
Evaluate_AnObliqueWall_WorksTheFaceOfItsLine(degrees: 30): Assert.Equal() Failure: Collections differ
  Expected: [33249600 ms, 33249600 ms, 33264000 ms, ...]   Actual: [28800000 ms, 28800000 ms, 28800000 ms, ...]
Evaluate_ALengthThatDoesNotDivide_IsSharedOutToTheMillimetre(20785): Expected: 20785   Actual: 0
Evaluate_ACellWithoutASection_KeepsItsShareOfTheLine(4): Expected: [2309, 2310, ...]   Actual: [0, 0, ...]
Register_DeclaresTerraformingConfirm: Expected: 7   Actual: 6
```
Pasan ya en rojo, como guardas de lo que no debe cambiar: la lectura de la versión 6 y los dos sentidos de una cara.

Arreglos de la previa (r807), `--filter "FullyQualifiedName~WorkOrderShapeTests"`, sin cambiar producción:
```
Evaluate_WhatTheShapeOfTheCommandRejects_IsNotBuildable("no length"): Expected: ReasonCode { Id = 11 }   Actual: ReasonCode { Id = 0 }
Evaluate_WhatTheShapeOfTheCommandRejects_IsNotBuildable("a cell in two walls"): Expected: ReasonCode { Id = 12 }   Actual: ReasonCode { Id = 0 }
EvaluateAll_APartTheShapeRejects_RejectsTheBatch("under a millimetre per cell"): Expected: ReasonCode { Id = 11 }   Actual: ReasonCode { Id = 0 }
```
Los demás casos fallaban igual o con excepción (celda repetida, sin orientación, celdas sin asignar, largo negativo).

**Verde final** (tras los arreglos de la previa): rápidas de la solución (`dotnet test TheGrass.sln --no-build -m:1 --filter "Category!=Slow"`), 12.035 pasan (2.451 de presentación y 9.584 de simulación), 0 fallan, 1 omitido. Lentas de `World.Terraforming`: 1 pasa. Build sin warnings, `dotnet format` (`whitespace` y `style`) limpio en lo tocado. SimCli `--seed 1`, día 1 12:00: `85950f9b58720786`, sin cambios.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (SimCli no confirma encargos: basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Decisiones propias
- El mensaje del rechazo de forma: «a wall is shorter than a millimetre per cell» (`ConfirmWorkOrder.cs`, `FaultOfWall`).
- El largo va en el códec tras la coronación plana y antes de las celdas, con su marca de presencia.
- [PREGUNTA: aplicada la recomendada] La altura 0 o menor y el largo de menos de 1 mm por celda dan `wall_too_low`. El resto de fallos de forma, que ninguna herramienta del juego produce, da un motivo nuevo, `malformed_order` (código 12), sin texto propio: la presentación muestra el general. Ningún motivo existente los describía.
- El pedido de un camino no exige nada trazado (puede no mover tierra); el resto de comprobaciones de forma sí se le aplican.
- El reparto sigue el orden de las celdas del pedido, como dice el diseño: la misma línea dibujada al revés tiene los mismos largos en orden inverso, con 1 mm de diferencia como mucho en una celda.

## Revisión de código
Autorrevisión de la sesión (2026-12-25); la independiente la reparte la principal antes de integrar.
- Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos; `comprobar-deuda.ps1`: EXACTA solo TD-482, que se paga entre esta y la 050b.
- Repasado: todos los octantes y sus bordes, los dos sentidos de la cara, reparto entero en 64 bits (determinista), largo por posición en la línea y no por segmento, lotes, lectura de las versiones 1 a 6. Dos ajustes en los tests: se añadieron los ángulos de borde y la tolerancia de la cara pasó a estricta.
- La huella del pedido no necesita el largo: va en el comando y ya cuenta en el trabajo.
- El estado guardado no cambia: `WallSection` lleva su largo en la 050b.
- Previa r807, corregida: `Evaluate` y los lotes comparten las comprobaciones de forma (`ConfirmWorkOrder.FaultOf`); el reparto del largo es `GridResolve.ShareOfLength`; el glosario dice la versión 7. Falta el repaso del revisor.
- Segunda pasada de la previa: los tres menores, en la [050d](historia-050d-codigos-de-rechazo-sin-choques.md) (códigos y textos, con sus evidencias) y en el nombre `FaultOfWall` de esta ficha y de la 050c. El **Verde final** de la rama es el de la 050d.
- Refactor: `WallPlan.Of` pasaba de 30 líneas; el plano de cada muro sale a `Plan`.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
