# Auditoría de calidad: código de `src/` y `tools/*.cs` (2027-01-01)

Sesión `r1307-auditoria-codigo`, solo lectura, sobre `7d17a9a70`. No se ha compilado ni se han pasado tests. Umbrales: los de `.claude/rules/codigo.md` (método ~30 líneas, clase ~300, complejidad 10, 4 parámetros). Gravedad: **medio** = encarece o arriesga los cambios próximos; **menor** = limpieza. No hay hallazgos serios.

**Cómo se ha medido.** Un analizador de texto propio (temporal, fuera del repo) quita comentarios y cadenas y empareja llaves. Las cifras son aproximadas: pueden variar unas pocas unidades frente a Roslyn. Las copias son cuerpos de método idénticos salvo espacios y visibilidad.

## 1. Conclusión
El código está cuidado en lo pequeño: funciones cortas, cero `TODO`, cero `#region`, silencios de analizador justificados. Los problemas están en lo grande, que nada vigila: el límite de clase, el de método y el de parámetros no los comprueba ninguna herramienta. Los tres focos son:
1. **Las tres herramientas de trazado (caminos, terreno, acequias) se han hecho copiando la anterior.** Es lo más caro: la siguiente herramienta sería la cuarta copia.
2. **Raíces de montaje que crecen con cada historia** (`ValleyView.Start`, 136 líneas).
3. **Archivos con varias clases grandes** (40 archivos), que esconden el tamaño real.

## 2. Nota por principio
| Principio | Nota | Por qué |
|---|---|---|
| Funciones pequeñas | En parte | Mediana 8 líneas, p99 34; 166 de 8.312 (2 %) pasan de 30, 6 pasan de 50 |
| Una responsabilidad por clase (S) | En parte | 49 de 1.902 tipos pasan de 300 líneas, 18 de 400 (sumando `partial`) |
| Abierto a extensión (O) | No, en herramientas | Una herramienta nueva obliga a tocar varios `switch` y a copiar cuatro clases (H1, H2) |
| Sustitución (L) | Cumple en la muestra | Nada en contra; `CpuWaterSolver` y `GpuWaterSolver` documentan sus diferencias |
| Interfaces pequeñas (I) | Cumple, con 2 excepciones | 159 interfaces; solo 7 pasan de 8 miembros (H8) |
| Depender de abstracciones (D) | En parte | La simulación usa puertos; la presentación depende de controladores concretos (H1) |
| Sin duplicación | En parte | Copia literal baja (39 grupos, 99 copias); copia estructural alta en herramientas |
| Nombres | En parte | Buenos en general; algunos ya no dicen lo que hacen (H7) |
| Comentarios (el porqué) | Cumple en la muestra | 12 % de líneas; casi todos explican el porqué. Muchos citan historias, que envejecen |
| Sin números de diseño | Cumple en la muestra | Lo suelto son conversiones, matemáticas, códigos y los bancos de prueba (H9) |
| Herramientas que lo hacen cumplir | En parte | Solo complejidad y reglas CA; ver §4 |

## 3. Cifras
| Módulo | Archivos | Líneas | Métodos | > 30 líneas | > 4 parámetros |
|---|---|---|---|---|---|
| Simulation | 670 | 79.682 | 4.988 | 91 | 82 |
| Presentation | 209 | 27.472 | 1.713 | 25 | 41 |
| Content | 97 | 11.209 | 718 | 25 | 6 |
| Game | 79 | 11.031 | 649 | 21 | 16 |
| WaterGpu | 14 | 2.730 | 189 | 3 | 5 |
| ModApi | 13 | 786 | 31 | 0 | 0 |
| tools/SimCli | 3 | 402 | 24 | 1 | 0 |
| **Total** | 1.085 | ~133.300 | 8.312 | **166** | **150** |

- Archivos: 95 pasan de 300 líneas, 34 de 400, 9 de 500. 490 tienen más de un tipo de primer nivel; 40, más de una clase de más de 50 líneas.
- Tipos mayores: `WorkOrders` 1.293 líneas en 7 `partial`; `RoadPlanChecks` 779 en 3; `RoadNetwork` 665 en 4; `CpuWaterSolver` 584; `CommandQueue` 569 en 2.
- Métodos con 7 parámetros: 6 (el máximo). Registros posicionales con más de 10 campos: 16 (máximo 28, `DrawingToolParameters`).
- Más modificados desde el 2026-12-01: `ValleyView.cs` (69 commits), `GameSession.cs` (47), `RoadPlanEvaluator.cs` (46).

## 4. Qué hace fallar el build
`global.json` fija el SDK 8.0.428. `Directory.Build.props` pone `TreatWarningsAsErrors`, `AnalysisMode=Recommended` y `EnforceCodeStyleInBuild`.

| Regla | ¿Falla el build? |
|---|---|
| Avisos del compilador y nulabilidad | Sí |
| Las 137 reglas CA de `Recommended` (CA1822, CA1852, CA1859, CA1861, CA1051…) | Sí |
| CA1502, complejidad > 10 (`.editorconfig:31`, `CodeMetricsConfig.txt`) | Sí. Por lo que se deduce, no cuenta las ramas de las expresiones `switch`: 7 métodos llegan a 11-14 contándolas y el build las admite |
| Estilo: llaves, `namespace` de archivo, `using` fuera, sin `this.` (`.editorconfig:20-27`) | **No** (ver abajo) |
| `using` sin uso (IDE0005) | No; solo lo mira `comprobar-antes-de-revisar.ps1` |
| Líneas por método, por clase o por archivo; número de parámetros | **No: no lo comprueba nada** |
| Acoplamiento (CA1506), mantenibilidad (CA1505), código duplicado | No: apagadas o inexistentes |
| Formato | No en el build. Solo el hook, al editar con Edit o Write, y sobre ese archivo |

Según la documentación de Microsoft ([reglas de estilo](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/language-rules)), la forma `opción = valor:warning` solo se respeta al compilar desde .NET 9; con el SDK 8 la ve el editor y no el build. No se ha comprobado compilando. Hoy no hay incumplimientos de llaves ni de `namespace`, y los 28 `this.` vistos son llamadas a métodos de extensión, que los necesitan.

Además, `CodeMetricsConfig.txt:1` dice que el umbral 10 no está confirmado, y `codigo.md` dice que el usuario lo confirmó el 2026-12-05.

## 5. Hallazgos

### H1 (medio) — Las herramientas de terreno y acequias son copias modificadas
- `DitchToolNode.cs` y `TerrainToolNode.cs`: 74 de las 123 líneas distintas de la primera están en la segunda. `_UnhandledInput` es idéntico (`:171` y `:176`), igual que `Shown` (`:254`/`:204`), `GroundUnder` (`:261`/`:299`) y, salvo comentarios, `DropStaleDiscard` (`:194`/`:132`).
- `DitchPlanController.cs` y `TerrainPlanController.cs`: 51 de 151. Repiten `Frame`, `Strokes`, `Ask`, `PublicationApplied` y los campos de región. `RoadPlanController.cs` repite parte (33 de 133 con terreno).
- `DitchConfirmation.cs` y `TerrainConfirmation.cs`: 39 de 96. Misma máquina de estados: pendiente, revalidar, comparar, enviar, devolver. Sus comentarios dicen «el mismo patrón que» (`DitchConfirmation.cs:15`, `TerrainConfirmation.cs:13`); `PlanConfirmation` es la tercera.
- La comprobación de si llegó la región está tres veces con dos algoritmos: `DitchPlanController.cs:205` (búsqueda binaria), `TerrainPlanController.cs:221` y `RoadPlanController.cs:195` (recorrido).

**Consecuencia:** un defecto de confirmación, de cola o de región hay que arreglarlo tres veces. **Arreglo:** sacar por composición, no por herencia: `PlanRegion` (declarar y comprobar llegada), `PlanQuery<TPlan>` (preguntar y caducar) y `ConfirmationFlow<TPlan>` con lo propio de cada herramienta como función; en Game, un `PlanToolInput` para el ratón, Enter y el puntero. Son 3-4 historias de 5 archivos o menos, antes de una cuarta herramienta.

### H2 (medio) — Añadir una herramienta o subherramienta obliga a editar varios `switch`
`ToolSelector.cs` elige por `ToolKind` en `:99`, `:110` y `:228`, guarda un campo de opciones por herramienta (`:59-61`) y las restaura a mano (`:220-222`); el perfil de cada subherramienta está en `:240` y su texto en `ToolPanel.cs` (`SubToolNames`). `SubTool` o `ToolKind` aparecen en 27 archivos.
`ActivePanelSource.Of` (`ActivePanelSource.cs`) es un resto: sus dos usos pasan una fuente nula (`RoadToolSession.cs:93`, `TerrainToolNode.cs:122`) y no conoce las acequias, que escriben el panel por su cuenta (`DitchToolNode.cs:139`). Quién escribe depende del orden de los fotogramas.
**Consecuencia:** olvidar un sitio falla en ejecución, no al compilar. **Arreglo:** una tabla de descriptores (`ToolDescriptor`: opciones, plan, subherramientas, perfil y texto) y un único árbitro del panel.

### H3 (medio) — `ValleyView.Start` monta todo el valle en un método
`src/Game/Valley/ValleyView.cs:155-290`, 136 líneas: terreno, agua, caminos, muros, pasarelas, cámara, diálogo, sonda y escenarios. La clase tiene más de 20 campos, varios `Action?` que hacen de indicador (`_attachWater`, `_showFootbridges`), y 5 bloques `#if TOOLS`. Su comentario (`:17`) dice «No rules here», pero ya elige el modo de sombra (`:294`).
**Consecuencia:** es el archivo más tocado (69 commits) y el que más choques da entre sesiones en paralelo. **Arreglo:** seguir lo empezado con `ValleyTools`: `ValleyGround`, `ValleyStructures` (muros y pasarelas) y `ValleyWater`, cada uno con `Mount` y `Frame`; lo de `TOOLS`, a una clase propia.
`GameSession.cs:73` (constructor de 76 líneas) es el mismo caso, pero está ordenado en 10 pasos del ADR-0029 y delega: se acepta, con vigilancia.

### H4 (medio) — Archivos con varias clases grandes
- `Roads/RoadPlanJunctions.cs` (744 líneas, 9 tipos): `PlanJunctionSet` (402) hace de grafo, de buscador de vecinos y de cálculo de cortes de curva. En el mismo archivo `ExistingStop` está dos veces (`:468` y `:613`) y `NotBuildable` (`:726`) repite el público de `ClassedReason` (`RoadPlanEvaluator.cs:148`), que el propio archivo también usa.
- `Water/WaterProcesses.cs` (772 líneas, 7 tipos): `WaterRequests` (`:271`, 337 líneas) junta cola, reglas de fusión y formato de guardado (`WriteState` `:420`, `ReadState` `:480`).
- `Presentation/Tools/PlanPieceMesh.cs` (619 líneas, 12 tipos): datos, caché, constructor de malla y corte en triángulos. También declara `InternalsVisibleTo` del ensamblado (`:10`), donde nadie lo buscaría.
- `World/Terraforming/Walls.cs` (511 líneas, 9 tipos) y `Water/GpuChannelRecords.cs` (573, 7 tipos): mismo patrón por su lista de tipos; no leídos a fondo.

**Arreglo:** primero mover cada clase a su archivo (refactor sin riesgo); luego separar `WaterRequestsFormat` y los cortes de curva.

### H5 (medio) — `WorkOrders`: 1.293 líneas en 7 `partial`
Lleva estados, lotes, excavaciones publicadas, escalones abiertos, caminos, orden de servicio y guardado. Partir en `partial` reparte el texto, no la responsabilidad: todos comparten las columnas. **Consecuencia:** cada épica de obra toca esta clase (30 commits en el archivo principal). **Arreglo:** sacar lo que solo lee, `ServiceOrder` y las publicaciones de excavaciones y caminos, a clases que reciben un lector de filas.

### H6 (menor) — Copias literales
- Máximo común divisor, cinco veces: `Ratio.cs:81`, `Lot.cs:280`, `RatioMath.cs:39`, `SettlerAge.cs:36`, `ExactWork.cs:33`. Además, `SettlerAge.Reduced` repite `RatioMath.Reduced`.
- Tangente en grados, cuatro: `MapGenerationRules.cs:211`, `Outcrops.cs:67`, `ValleyProfile.cs:172`, `WadiSection.cs:66` (esta ya es pública). El polinomio de suavizado, cinco: `GradientNoise.cs:107`, `NoiseMask.cs:77`, `ValleyAxis.cs:112`, `ValleyProfile.cs:133` y `:147`. Si una cambia, el mapa deja de ser coherente.
- Lectura de datos: `Real` en `RoadTypeBinding.cs:34`, `SpeciesBinding.cs:41` y `SubstrateBinding.cs:32`; `Factor` en dos de ellos.
- `ImportState` idéntico en `MudState.cs:88` y `WearLayer.cs:123`, con el mismo almacén de celdas ordenado.
- Comprobación de activación en `CpuWaterSolver.cs:414` y `GpuWaterSolver.cs:452`; `PositionOf` en `RoadPlanEvaluator.cs:427`, `RoadPlanJunctions.cs:280` y `RoadPlanTopology.cs:276`; acopio mojado en `SessionTerraformingPorts.cs:265` y `ClosingSurroundings.cs:28`; milímetros en 4 clases de `Presentation/Tools`.

**Arreglo:** `DetMath.Gcd`, `TanDegrees` y `SmootherStep` en un solo sitio, extensiones de `SourceEntry`, `GridShape`/parámetros para la activación. Los resultados deben ser bit a bit iguales: se comprueba con el hash.

### H7 (menor) — Nombres que ya no dicen lo que hacen
`RoadToolInput` es la entrada de las tres herramientas (`DitchToolNode.cs:108`, `TerrainToolNode.cs:75`). `PlanConfirmation` es solo de caminos, pero `StrokesSeen` la usan todos. `PlanEdge` nombra dos tipos distintos (`RoadPlanJunctions.cs:64`, `PlanPieceMesh.cs:18`). 34 archivos no contienen ningún tipo con su nombre (`EditRoadHandlers.cs`, `LifecycleParts.cs`…). **Arreglo:** `StrokeInput`, `RoadConfirmation`, `MeshEdge`.

### H8 (menor) — Interfaces
- `IStorageSites` (`StorageSites.cs:12`, 14 miembros) mezcla consulta, reserva, compromiso y alta; `EarthReservations` la recibe entera y solo usa tres: `Reserve`, `ReservableLotsOf` y `ReservableAt`. **Arreglo:** separar la consulta (`IStorageReader`) de la escritura.
- Hay puertos sin implementación en `src/`, usados por los tests: `IWearWater`, `IMudGround`, `IDayExcess`, `IRoadCover`, `IRouteDirtyCells`, `IDeckSurface`. Esperan sistemas futuros y no son un defecto, pero nadie lleva la lista. `IWorkEfficiencySource` (`WorkEfficiency.cs:8`) solo aparece en su declaración dentro de `src/`.

### H9 (menor) — Otros
- `EarthReservations.cs:180` `KeptCandidates`: 64 líneas con dos pasadas y dos mapas. `CandidateOf` (`:309`) crea un diccionario por lote y busca por los textos `"substrate"`, `"soil"` y `"with"`, que `simulation.md` pide resolver al cargar.
- `TerrainViewBinding.cs:158` `Migrations`: 57 líneas que crecen con cada versión y repiten el mismo bucle 6 veces. **Arreglo:** lista de `(versión, cambio)`.
- `TerrainView` (24 campos) y `DrawingToolParameters` (28) se construyen por posición (`TerrainViewBinding.cs:252`): permutar dos enteros compila. **Arreglo:** agrupar por tema, como ya hacen `DugView` y `GrassView`, o propiedades `required init`.
- Bancos de prueba en `src/` (`Game/Terrain/Trial/`, `DugTrialShapes.cs`: 1.205 líneas de C#). Reúnen buena parte de los números sueltos de Game y Presentation. `hallazgos-abiertos.md` K2 ya recoge que rompen el build en Release. **Arreglo:** proyecto propio fuera de `src/`.

## 6. Medidas automáticas
«Hoy» es la estimación con la medida de texto.

| Medida | Umbral | Hoy | Recomendación |
|---|---|---|---|
| **`tools/comprobar-tamanos.ps1`** con línea base: falla si aparece un exceso nuevo o crece uno anotado | método 40, clase 400 sumando `partial`, archivo 500, 6 parámetros | 22 métodos, 18 clases, 9 archivos, 6 firmas | **Sí, la primera.** Llamarlo desde `comprobar-antes-de-revisar.ps1` e `integrar.ps1`. Bajar luego a 30/300/4 (166, 49 y 150) |
| Copias: mismo script, cuerpos de método idénticos de más de 90 caracteres | 0 nuevos | 39 grupos | Sí, con línea base |
| `dotnet_diagnostic.IDE0011`, `IDE0161` e `IDE0065` `.severity = warning` en `.editorconfig` | — | 0 en IDE0011 e IDE0161; IDE0065 sin medir | Sí: deja de depender del editor |
| `dotnet format --verify-no-changes` al integrar, una vez | — | Sin medir | Sí: el hook no ve lo escrito por la shell |
| CA1506, acoplamiento | 50 tipos por clase | ~15 archivos (30: ~80) | Probar como aviso; excluir las raíces de montaje |
| CA1505, mantenibilidad | 20 | Sin medir | No: difícil de explicar y solapa con el tamaño |
| IDE0005 en el build | — | Ya lo mira un script | No: exige generar documentación |
| Analizador externo (Sonar: S107 parámetros, S138 líneas) | 6 y 40 | 6 y 22 | Solo si el script se queda corto; es dependencia nueva, la decide el usuario |
| Un tipo grande por archivo, mismo script | una clase de más de 50 líneas | 40 archivos | Aviso, sin bloquear |
| Criterio en `/create-stories`: «¿copia otra clase?» | — | — | Sí: H1 no lo detecta ninguna regla, porque las copias ya no son literales |

Corregir también el comentario de `CodeMetricsConfig.txt:1`.

## 7. Orden propuesto
1. Script de tamaños con línea base y severidades IDE (una historia, sin tocar `src/`).
2. Separar archivos de H4 (mecánico) y copias de H6.
3. H1 y H2, antes de otra herramienta de trazado.
4. H3 y H5, cuando no haya sesiones abiertas sobre esos archivos.

## 8. Muestra leída
- **Enteros o casi:** `ValleyView`, `DitchToolNode`, `TerrainToolNode`, `DitchPlanController`, `TerrainPlanController`, `DitchConfirmation`, `TerrainConfirmation`, `RoadPlanJunctions`, `BuildDitchHandler`, `ModRandom`, `SimCli/Program`.
- **En parte:** `WaterProcesses`, `EarthReservations`, `PlanPieceMesh`, `GameSession`, `ValleyTools`, `ToolSelector`, `ToolPanel`, `StepClock`, `FaceMoves`, `CpuWaterSolver`, `GpuWaterSolver`, `TerrainViewBinding`, `DrawingToolBinding`, `MudState`, `WearLayer`, `StorageSites`, `MapFinishing`. De `WorkOrders`, solo la lista de miembros.
- **Solo medidos:** el resto. En especial, sin leer: Geometry, casi todo Settlers, MapGeneration, Needs, Saving, Vegetation, Text y View; ModApi, solo `Ratio` en parte. En esos módulos «cumple» se apoya en las cifras, no en la lectura. Los sombreadores y los tests quedan fuera.
