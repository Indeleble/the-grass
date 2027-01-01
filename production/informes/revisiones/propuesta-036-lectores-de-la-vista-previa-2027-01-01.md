---
titulo: Propuesta de la historia 036 — dónde viven los lectores de la vista previa
sistema: arquitectura
estado: borrador
fecha: 2027-01-01
relacionados:
  - docs/40-decisiones/adr-0016-geometria-compartida.md
  - production/epics/calidad-de-codigo.md
  - production/stories/calidad-de-codigo/historia-036-disenar-los-lectores-de-la-vista-previa.md
---
# Propuesta 036: los lectores de la vista previa

**Resultado:** con este reparto y las historias 020 a 035 y 058 hechas, `Simulation` queda sin círculos. Cuesta 16 historias pequeñas (060 a 075), de 5 archivos o menos, sin cambio de comportamiento. Antes de empezar, el usuario aprueba la nota y responde a las dos preguntas del final; además hay que corregir la ficha 024.

## 1. Texto exacto de la nota al ADR-0016 (al final de «Notas posteriores»)
> - **2027-01-01 (admin, decisión del usuario: historia 036 de calidad de código; sin cambiar el texto anterior).** Precisa dónde vive cada pieza de **D7 y D8**, para que los sistemas y la vista previa no se usen en círculo. No cambia qué se evalúa ni con qué reglas.
>   - **`TheGrass.Simulation.Preview`** guarda solo lo común a todos los planos: `IPlanEvaluator`, `PlanEvaluation` (con sus partes, motivos y costes) y `PlanFingerprint`. No usa ningún sistema.
>   - **Cada dueño define en su carpeta el contrato de lo que lee su evaluador:** `IRoadPlanReaders` en `Roads` e `ITerraformingPlanReaders` en `World/Terraforming`, con las interfaces de lectura que necesitan. `IPlanEvaluator<TPlan>` pasa a `IPlanEvaluator<TPlan, in TReaders>`: un evaluador recibe solo el contrato de su dueño.
>   - **`TheGrass.Simulation.Preview.Captures`** (carpeta `Preview/Captures`) está por encima de los sistemas y reúne lo que los junta: `IWorldReaders`, que hereda los contratos de los dueños, `WorldCapture` y los lectores de la captura. Donde D8 dice que estos viven en `TheGrass.Simulation.Preview`, vale esto. Ningún sistema la usa; solo la raíz de composición (`Session`), `Content` y `Presentation`.
>   - **Acequias:** el plano, lo que la vista previa dice de él y las reglas que no leen la captura viven en `HydraulicWorks`. `DitchPlanEvaluator` y sus tres auxiliares leen la captura directamente y no por interfaces, como pide D8; mientras sea así, viven en `Preview/Captures`.
>   - Lo vigila `FolderCyclesTests`, sin excepciones para estas carpetas.

Al aplicarla, la principal pone al día `capas.md` (líneas 42, 60 y 97) y el manifiesto (sección «Geometría», línea 273).

## 2. Reparto: tipo → carpeta → usuarios (CA-H036-1)
Medido en `src/` el 2027-01-01. «Dentro» = solo lo usan otros archivos de `Preview/`.

| Tipo (archivo de hoy) | Destino | Usuarios fuera de `Preview/` |
|---|---|---|
| `PlanEvaluation`, `PlanPart`, `PlanPartClass`, `PlanReason`, `PlanCost` (`PlanEvaluation.cs`) | se queda | Roads 5, Terraforming 1, Presentation 13 |
| `PlanFingerprint` | se queda | Roads 4, Terraforming 4, Presentation 2 |
| `IPlanEvaluator` | se queda; cambia de firma | `RoadPlanEvaluator`, `TerraformingPlanEvaluator`, `PreviewQuery`, `RoadPlanController`, `DitchPreview` |
| `IRoadObstacleReader`, `DeckObstacle` (`IWorldReaders.cs`) | `Roads` | Roads 7, `FreeCells`, `SessionVegetation` (estos dos pasan a un contrato propio de `Vegetation`) |
| `IRoadWaterReader` (`IWorldReaders.cs`) | `Roads` | `FootbridgePlan` |
| `IRoadEarthworksReader` (`IWorldReaders.cs`) | `World/Terraforming` | `RoadWorkOrders`, `RoadStateReaders` |
| `ITerraformingReader` (`IWorldReaders.cs`) | `World/Terraforming` | dentro |
| `IWorldReaders` | `Preview/Captures` | Roads 3 y Terraforming 1 (dejan de usarlo), `SessionRoads`, Presentation 5 |
| `WorldCapture` | `Preview/Captures` | `SessionRoads`, `CaptureBuilder`, `DitchPreview`, `RoadPlanController`, `TerrainPlanController` |
| `CapturedObjects`; `CapturedChunk`, `ChunkGroundLayers`, `ChunkColumnLayers`; `CapturedCanal` (`WorldCapture.cs`) | `Preview/Captures` | `CaptureBuilder`; `RegionMirror`; dentro |
| `CaptureReaders` | `Preview/Captures` | `SessionRoads` |
| `CaptureRoadReader` | `Preview/Captures` | `DitchPreview`, `PlanGhost` |
| `CaptureTerrainReader` | `Preview/Captures` | `DitchPreview` |
| `CaptureEarthworksReader`, `CaptureStores`, `CaptureWorkOrderSites` | `Preview/Captures` | dentro |
| `DitchPlanEvaluator` | `Preview/Captures` | `BaseGameContent`, `DitchPlanController`, `DitchPreview` |
| `DitchDirection` (con `Run`); `DitchHoles`; `DitchJoint`, `DitchJoints`, `DitchCeiling` | `Preview/Captures` | dentro |
| `DitchTrace`, `DitchCutPoint`, `DitchBedLimit` (`DitchPlanEvaluator.cs`) | `HydraulicWorks` | Presentation 5; `DitchTraces`; dentro |
| `DitchPlan`, `DitchPlanPreview`, `DitchTracePreview` (`DitchPlanEvaluator.cs`) | `HydraulicWorks` | Presentation 4, 5 y 2 |
| `DitchMouths`, `DitchStretch`, `DitchPiece`, `DitchCut`; `DitchCutPath`, `DitchPlace`, `CellSide` | `HydraulicWorks` | dentro |

## 3. Comprobación del grafo (CA-H036-2)
- **Cómo:** un guion aparte, sin compilar, lee los 671 archivos de `src/Simulation`, asigna cada tipo a su carpeta (dos niveles, como `FolderGraph`) y busca los círculos con el mismo criterio. Trabaja por nombres, no con el compilador.
- **Contraste con hoy:** ve 127 de los 128 cruces de `folder-cycles-baseline.txt`; el que falta (`Publication → Resources`, un `new(...)` sin nombre) se añadió a mano. Los cruces de más, por nombres repetidos, se descartan porque el test real no los tiene. Todo cruce de la línea base se da por vivo salvo que un criterio de una historia lo quite.

| Caso | Círculos |
|---|---|
| Hoy | uno, de 22 carpetas |
| Solo 020 a 035 y 058 | uno: `HydraulicWorks`, `Preview`, `Roads`, `Water`, `World/Terraforming` |
| Solo 060 a 075 | uno, pero `Preview` ya no está en él |
| Todas | **ninguno**; `Preview` solo usa `Hashing`, y a `Preview/Captures` solo la usa `Session` |

- **Paso a paso:** calculado tras cada historia, de la 060 a la 075, ninguna añade un par de carpetas nuevo al círculo. En algunas sube la cifra de un par que ya existe, porque el archivo cambia de carpeta: se pasa su cuenta de una línea a otra, como permite el test.
- **Límite:** es un cálculo previo. Lo confirma `FolderCyclesTests` al cerrar cada historia.

## 4. Historias y fila P1 (CA-H036-4)
060 → 061 → 062 → 063 → 064 → 065 (contratos); 066 → 067 → 068 → 069 → 070 → 071 → 072 → 073 → 074 → 075 (carpetas). La 074 espera también a la 065. Archivos de producción: 3, 5, 4, 4, 4, 4, 5, 5, 3, 5, 3, 5, 3, 5, 5 y 5. En cadena, de tres en tres como mucho.
Última celda de la fila P1, para la principal: «060 a 075, bloqueadas hasta aplicar la nota al ADR-0016». La tabla de historias necesita además sus 16 filas.

## 5. Hallazgo: la 024 no se puede hacer como está escrita
`Geometry/ChannelResolve.cs` no es un tipo propio: es una parte de `GridResolve` (`partial`), y las partes de un tipo no pueden estar en dos `namespace`. Si solo cambia de carpeta, el test cuenta `GridResolve` en las dos y `Geometry → World/Terrain` sigue vivo. Hace falta una clase propia en `World/Terrain` (por ejemplo, `ChannelResolve`), lo que contradice CA-H024-2 y añade cinco usuarios: `PlanStroke`, `BuildDitchHandler`, `Ditches.Saving`, `DitchHoles` y `DitchMouths`. Recomendado: partir la 024 en dos. El «ninguno» de arriba supone esto resuelto.

## Preguntas abiertas
1. [PREGUNTA: aplicada la recomendada] La decisión del usuario no nombra las acequias, que son 6 de los 17 archivos de `Preview/`. ¿Plano y reglas a `HydraulicWorks`, y el evaluador a `Preview/Captures` (recomendada)? La alternativa, que el evaluador lea por interfaces y vaya entero a `HydraulicWorks`, cumple mejor D8, pero cambia código y no solo lo mueve.
2. [PREGUNTA: aplicada la recomendada] ¿Se acepta el segundo parámetro de `IPlanEvaluator`? Sin él, `Preview` tendría que seguir conociendo `IWorldReaders` y, con él, todos los sistemas.
