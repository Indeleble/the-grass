# Revisión previa: r1395-calidad-024abc (calidad-de-codigo 024a, 024b y 024c, canales e índice a su carpeta)

> Revisión independiente de solo lectura, sesión `r1399-revision-024abc`, 2027-01-02. Diff `main...sesion/r1395-calidad-024abc` (7 commits).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: 1719646a6757ac26a466f4ec06f2ac6a7e65c28a

## Comprobaciones
- **Refactor puro**: comparados con `main`, los tres archivos movidos (`NetworkChunkIndex`, `ChannelChain`, `ChannelWalker`) solo cambian `namespace` y `using`. `StartCellOf` y `LeadingCell` conservan cuerpo y firma; `CellSizeMm` pasa a `GridResolve.CellSizeMm`, la misma constante. Ya no queda copia en `GridResolve`.
- **Hash**: SimCli Release, `--seed 1 --days 1`, con río: 12:00 `535b9d6f9013378b` y 24:00 `4196cf8193ad2ac0`, los de referencia.
- **Tests**, pasados por mí sobre un clon temporal: rápidas de `Architecture`, `Geometry`, `HydraulicWorks`, `Preview` y `Roads` en Debug, 4062 pasan y 1 omitida que ya lo estaba; lentas de `Geometry`, `HydraulicWorks`, `Preview` y `Roads` en Release, 311 pasan. La batería rápida entera no la he repetido: la ficha 024c la anota en verde.
- **Fuera de la solución**: `tests/WaterGpu.Harness` usa los tipos movidos y la batería no lo compila. Compilado aparte: sin errores ni avisos.
- **Filtro sin modelo** (`comprobar-antes-de-revisar.ps1`): ningún `using` sin uso en archivos de la rama; premisas, fichas, archivos y orden, manifiesto, recorridos y documentos sin avisos. El único aviso es la línea base, explicada abajo.

## Test de arquitectura `ConfirmsADitchPlan`
No afloja la guarda. Los cinco tipos añadidos (`ChannelChain`, `ResolvedFace`, `ChannelFault`, `FaceUse`, `IFaceReader`) ya los podía leer la vista por el permiso de todo `Geometry`. He leído los metadatos de `TheGrass.Presentation.dll`: usa los cinco, así que no sobra ninguno. Los usa `src/Presentation/Tools/PlanStroke.cs:175-186`, que la rama no toca. Son valores y un lector, sin estado de trabajo. Nombrarlos uno a uno es más estricto que el permiso anterior. La `[PREGUNTA: aplicada la recomendada]` de la 024b me parece bien resuelta.

## Línea base `folder-cycles-baseline.txt` (-6 +6), línea a línea
El test exige la cifra exacta y pasa. Cada cambio viene de un archivo movido:

| Cruce | Antes | Ahora | Motivo |
|---|---|---|---|
| `Geometry -> Indexing` | 1 | sale | `NetworkChunkIndex` ya no está en `Geometry` |
| `Roads -> Indexing` | no estaba | 1 | el mismo archivo, ahora en `Roads` |
| `Roads -> Geometry` | 56 | 57 | el mismo archivo |
| `Geometry -> World/Terrain` | 4 | 2 | salen `ChannelChain` y `ChannelWalker`; quedan `ChannelResolve` y `StrokeBand` |
| `HydraulicWorks -> Geometry` | 9 | 8 | `DitchFaceUse` deja de usarla |
| `HydraulicWorks -> World/Terrain` | 8 | 9 | `IDitchReader` usa un tipo movido |
| `World/Terrain -> Geometry` | 3 | 5 | `ChannelWalker` (024b) y `ChannelResolve` (024c) |

`Roads -> Indexing` es una línea nueva, prevista en la «Revisión de criterios» de la 024a: es el cruce de antes con otro origen. `Indexing -> Geometry` sigue por `NearestSearch.cs:2`, como acepta esa misma sección (hasta la 025).

## Diferencia con la ficha 024b
Es correcta. La ficha preveía cambiar `DitchBed.cs` y que `HydraulicWorks -> Geometry` bajara a 7. `DitchBed.cs:97` y `:141` usan `Exact`, de `Geometry`, así que su `using` hace falta y la cifra es 8. Quedan 4 archivos de producción, no 5. El CA-H024b-1 lo admite («las demás cifras […] como las dé el test»).

## Notas para la principal, sin acción en la rama
- **Ruta de TD-165 a TD-168**: el registro apunta a `src/Simulation/Geometry/NetworkChunkIndex.cs`, que ya no existe. `comprobar-deuda.ps1` las da ahora como CARPETA, no EXACTA. Al pasarlas a historia, poner `src/Simulation/Roads/NetworkChunkIndex.cs`.
- **Ruta de TD-418**: apunta a `Geometry/ChannelResolve.cs`, que se vacía con la 024d y la 024e. Conviene corregirla al integrar la 024e.
- `NetworkChunkIndexTests` sigue en `tests/Simulation.Tests/Geometry/`, porque la ficha limita el cambio de tests a los `using`. El filtro `~Roads` no lo incluye; la batería rápida, sí. Puede moverse con la historia de TD-165 a TD-168, que toca ese tipo.
- Hasta la 024e hay dos archivos `ChannelResolve.cs`: el de `Geometry` es parte de `GridResolve` y el de `World/Terrain` es la clase nueva. Está previsto en las fichas.
- Las cifras de `MaxTries` (`Preview/DitchMouths.cs:23-27`) salen de una medición temporal que no he repetido. Sí he comprobado en el código lo que el comentario dice que pasa al llegar al tope. El valor no cambia.
- La tabla de `production/epics/calidad-de-codigo.md:60-62` sigue en `Lista`: se actualiza al integrar.
