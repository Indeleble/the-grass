# Historia 059: La triangulación del plano no produce tirones en trazos largos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r478-caminos-059
> **Capa**: Presentación
> **Tipo**: Lógica (medida con test) + UI
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: hallazgo m5 de la previa de la 040 (`production/informes/revisiones/previa-r464-caminos-040.md`) y medida de la sesión r464: en un plano de 600 m (1858 vértices) el corte de las piezas tarda 2,5 ms por clic, pero la triangulación tarda **160 ms y se hace dos veces por clic**, unos 320 ms de tirón. La causa es que `EarCutting.ShortestEar` recorre todo el contorno de la pieza por cada triángulo que saca (coste cuadrático en los vértices de la pieza).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), requisitos de rendimiento del plano; ADR-0016 (aprobado) D6 (presupuesto por clic) y ADR-0017 D9.
**Ensamblado**: Presentation (y Game para el uso).

## Criterios de aceptación
- [x] CA-H059-1: buscar la «oreja» más corta no recorre todo el contorno por cada triángulo (por ejemplo, con una lista de candidatas que se actualiza solo en los vecinos del triángulo cortado). Test de equivalencia: sobre los trazos del test de propiedad de la 040 (semilla fija), la malla resultante cubre la misma área, sin solapes, con los mismos triángulos (o el mismo conjunto, si el desempate lo exige explícito y determinista). — `GridStrokes_AreCutIntoTheSameEars_AsStory040` (mismos triángulos y en el mismo orden que una copia del corte de la 040, sobre el anillo de cada pieza, sin filtro, sin partir y partido a 1 m), `RingsWithAPointTwice_AreCutIntoTheSameEars_AsStory040` (anillos con un punto repetido: pieza pellizcada, muesca y un espolón de ida y vuelta en cada pieza de los trazos de la 040) y `CuttingTheWholePlan_CostsTheSamePerVertex_WhenThePlanIsTwiceAsLong` (`Slow`). La cobertura exacta y sin solapes la siguen comprobando los tests de la 040.
- [x] CA-H059-2: la malla de una pieza se guarda mientras su geometría no cambie: un clic que cambia una pieza no vuelve a triangular las demás, y el plano no se triangula dos veces por clic. Test: contador de triangulaciones por pieza en un trazo de varias piezas. — `PlanMeshCacheTests` (3 tests).
- [ ] CA-H059-3 (**PARCIAL**, lo decide el usuario: dentro con la máquina libre y fuera con carga; ver Verde final): medida (en `Slow` si pasa de 10 s): el mismo plano de 600 m (1858 vértices) tarda por clic menos del presupuesto de ADR-0016 D6 (2 ms). Decisión de la principal (2026-12-20, recomendada por la previa de la 059): mientras `data/` no tenga presupuesto del plano, ese valor vive como constante del test citando ADR-0016 D6; pasarlo a `data/` es una tarea posterior. Mide el peor clic (un tramo recto nuevo de 600 m), no solo el favorable. La medida inicial de 160 ms por triangulación queda en la ficha como línea base. — `AClickOnThePlanOf600M_IsTriangulatedWithinTheBudget` (clic favorable) y `AClickThatDrawsAStraightStrokeOf600M_IsTriangulatedWithinTheBudget` (peor clic), los dos `Slow` (ver Desviaciones).
- [x] CA-H059-4: sin reservar memoria por fotograma al dibujar; la reconstrucción solo ocurre al cambiar la versión del plano (se conserva CA-H040-4). — Razonado, sin test (Game): `RoadToolNode._Process` sigue sin llamar a `Redraw` mientras el modelo da la misma lista; `PlanDrawing.Redraw` ya no vuelve a dibujar las piezas ni a muestrear el relieve si el modelo da el mismo `PlanPieceSet` (cambio de idioma); la caché solo reserva al reconstruir.

## Archivos
Producción: 2 de 5 (recontados contra `main`). `PlanMarkModel.cs` no ha hecho falta: la caché va por la geometría de cada anillo, así que la segunda reconstrucción del clic (al llegar el resultado, que solo cambia las clases) ya no corta ninguna oreja.
- src/Presentation/Tools/PlanPieceMesh.cs (`EarCutter` y `PlanPointGrid`: búsqueda de orejas; `PlanMeshCache` y `PlanRing`: caché por pieza)
- src/Game/Tools/PlanDrawing.cs (usa `PlanMeshCache`; no redibuja las piezas si son las mismas)

Tests: `tests/Presentation.Tests/Tools/PlanMeshCacheTests.cs` y `PlanTriangulationSpeedTests.cs` (nuevos); `PlanPieceMeshTests.cs` (`GridStroke` pasa a `internal`).

## Fuera de alcance
Hilos: si hace falta mover la triangulación fuera del hilo principal, es otra historia (propuesta en el informe de la 059).

## Dependencias
- Depende de: 040 integrada. En serie con la 058 por `PlanMarkModel.cs` (que esta historia ya no toca).

## Notas de implementación
- **Corte (`EarCutter`):** el anillo se gira a antihorario como en la 040 y se recorre en una lista doblemente enlazada por posición. Las orejas esperan en una cola de prioridad por **(lado nuevo al cuadrado, posición en el anillo)**: el desempate explícito por la posición es el «la primera del anillo» de la 040, porque quitar vértices no cambia el orden de los que quedan. Una esquina se vuelve a mirar solo si se corta un vecino suyo, o si se corta el vértice que la bloqueaba (cada esquina que no es oreja guarda el primero que encontró dentro de su triángulo). Es exacto: sin vecinos nuevos, el triángulo de una esquina no cambia y el conjunto de vértices solo pierde el cortado, así que solo puede pasar a ser oreja si ese era el que la bloqueaba. El «dentro o sobre el borde» de la 040 se conserva con todos los vértices, no solo los cóncavos (en un polígono simple un vértice convexo puede tocar la diagonal). Las orejas que dejan de serlo se descartan al llegar al frente de la cola.
- **Rejilla (`PlanPointGrid`):** celdas de la arista media del anillo (medida en su eje mayor), dobladas hasta que haya como mucho 4 celdas por vértice; enteros y sin diccionarios. Solo acelera la búsqueda: el resultado no depende de qué bloqueador se encuentre.
- **Caché (`PlanMeshCache`):** clave = los puntos del anillo ya partido (`PlanRing`, igualdad por secuencia); valor = sus triángulos por posición. Solo se guardan los anillos del último dibujo, así que no crece con la sesión. El `GetHashCode` es solo de la caché en memoria, nunca se guarda ni se compara entre ejecuciones.

## Evidencias
**Fallo inicial**
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMeshCacheTests|FullyQualifiedName~PlanTriangulationSpeedTests" -m:1`, con la firma `PlanMeshCache` sin caché (cuenta todas las piezas y llama a `PlanPieceMesh.Of`) y el corte de la 040 sin tocar (commit `4c66ecb5`):
- `TheSamePieces_WithOtherClasses_AreNotTriangulatedAgain` (CA-2): `Assert.Equal()` línea 26: esperado 5, real 10.
- `OneChangedPiece_IsTheOnlyOneTriangulatedAgain` (CA-2): `Assert.Equal()` línea 50: esperado 6, real 10.
- `TheWholePlanOf600M_IsTriangulatedWithinTheBudget` (CA-1/3): `Assert.True()`: `86,86 ms for 1340 vertices, over 2 ms`. Sustituido en `235498ef` (ver Desviaciones).
- `AClickOnThePlanOf600M_IsTriangulatedWithinTheBudget` (CA-3): `Assert.True()`: `89,28 ms per click, over 2 ms`.
- `GridStrokes_AreCutIntoTheSameEars_AsStory040` (CA-1) pasa: es la red de equivalencia contra una copia del corte de la 040 (el oráculo), no puede fallar antes del cambio.

`CuttingTheWholePlan_CostsTheSamePerVertex_WhenThePlanIsTwiceAsLong` (CA-1, commit `235498ef`), con el corte de la 040 (implementación apartada en un stash con etiqueta y restaurada): `Assert.True()` línea 62: `Per vertex 0,14234 ms against 0,06305 ms: it grows with the plan` (600 m: 1340 vértices, 84,49 ms; 1200 m: 2568 vértices, 365,52 ms).

**Arreglos de la previa (`previa-r478-caminos-059.md`, M1 y m1), commit `f99fdecc`:**
- m1: los trazos de la 040 nunca dan un contorno con un punto repetido (el filtro anterior no quitaba ninguna pieza), así que la equivalencia se compara ahora sobre el anillo de cada pieza (un vértice por posición) y sobre anillos con un punto repetido hechos a propósito. **Prueba de que muerde:** con `PlanPointGrid.FirstIn` cambiado a excluir por punto en vez de por posición (mutación temporal, deshecha), `GridStrokes_…` sigue pasando y `RingsWithAPointTwice_AreCutIntoTheSameEars_AsStory040` falla: `Assert.True()`: `Other ears than story 040 for pinched`. Con el código de la rama pasa: no había defecto, faltaba la red.
- M1: el peor clic (`AClickThatDrawsAStraightStrokeOf600M_…`, sin nada dibujado antes, un tramo recto de 600 m: 1208 vértices a 1 m sin nada guardado) pasa con la máquina libre y falla con carga (cifras en Verde final). No hay código nuevo de producción: ver Desviaciones.

**Línea base:** 160 ms por triangulación, dos por clic (sesión r464, plano de 600 m, 6 piezas, 1858 vértices, prueba temporal descartada). El plano del test es una reconstrucción (zigzag de 4 lados de 150 m con giros de 30° y un cruce en el primero, aristas a 1 m): 5 piezas, 1340 vértices, 87 ms por triangulación.

**Verde final**
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Tools" -m:1`: 256/256 (antes del paso a `Slow`).
- Lentas de la carpeta: `dotnet test tests/Presentation.Tests --filter "Category=Slow&FullyQualifiedName~Tools" -m:1`: 2/2. Plano de 600 m entero sin caché: 2,20 ms (antes 84-87 ms); plano de 1200 m: 3,93 ms (antes 366 ms); **un clic** (un punto más al final, el tramo largo cambia y se vuelve a cortar): **0,99 ms** con la máquina libre, 1,87 ms con carga (presupuesto 2 ms); la segunda reconstrucción del clic no corta ninguna oreja (CA-2).
- Tras la previa (2026-12-20, mediana de 7, 24 hilos lógicos; la carga son bucles de PowerShell que ocupan N hilos, sin otro `dotnet`):

  | Clic en el plano de 600 m | Máquina libre | 12 de 24 hilos ocupados | 24 de 24 ocupados |
  |---|---|---|---|
  | Peor: tramo recto nuevo, 1208 vértices sin nada guardado | **0,93 ms** | 2,51 ms | 5,29 ms |
  | Favorable: 20 m más al final del zigzag | 1,14 ms | 2,77 ms | 5,63 ms |

  Dos pasadas más de las lentas de `Tools`, solas y sin carga mía, tras la batería rápida (con otras sesiones abiertas en la máquina): peor clic 1,79 y 1,86 ms; favorable **2,04 y 2,07 ms (falla)**. Así que, «libre», el intervalo real es 0,9-1,9 ms el peor y 1,1-2,1 ms el favorable.

  Presupuesto 2 ms (ADR-0016 D6): **dentro solo con la máquina de verdad libre, en el límite en el uso normal y fuera con carga**. Los dos tests `Slow` pueden fallar según el estado de la máquina. Por eso CA-H059-3 queda PARCIAL (ver Desviaciones). Los tests no se han rebajado: los dos pasan solos con la máquina libre y fallan con carga.
- Batería rápida tras los arreglos de la previa (una vez, 2026-12-20), `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation **8846/8846**; Presentation **1920/1920** (más el test nuevo de anillos con un punto repetido).
- Batería rápida antes de la previa: Simulation **8846/8846**; Presentation **1918/1919**. El único fallo es `CameraProjectionTests.VisibleGround_AllocatesNothing` (cámara, sin código común con esta historia). Pasa al repetirlo aislado (`CameraProjectionTests`, 37/37): es intermitente (mide las reservas del hilo con `GC.GetAllocatedBytesForCurrentThread`). En la primera pasada de la batería pasó; entonces el único fallo fue el clic medido con carga (1920/1921), y por eso las dos medidas de tiempo pasaron a `Slow`.
- `dotnet format TheGrass.sln --verify-no-changes`: sin cambios. Build sin warnings (lo compila el hook en cada edición). `tools/comprobar-premisas.ps1` en los dos archivos: sin hallazgos.
- Deuda (`comprobar-deuda.ps1`): solo TD-527 (EXACTA de `PlanMarkModel.cs`, CARPETA para la rama), ya `Lista (historia 058)`: no se paga aquí. Ninguna CARPETA con el disparador cumplido.

### Desviaciones
- **Presupuesto:** decisión de la principal (2026-12-20): los 2 ms de ADR-0016 D6 viven como constante del test (`BudgetMs`), que cita el ADR, mientras `data/` no tenga presupuesto del plano. Ningún número de diseño en producción.
- **CA-H059-3 PARCIAL (decide el usuario):** el peor clic cabe con margen ×2 con la máquina libre (0,93 ms), pero llega a 1,9 ms con la máquina en uso normal, y con la mitad de los hilos ocupados ya pasa (2,5-2,8 ms); el favorable llega a fallar en uso normal (2,07 ms). No he encontrado un camino claro para que quepa con carga: un tramo nuevo no tiene nada que reutilizar en la caché (ni por anillo parcial: el anillo entero es nuevo), y las microoptimizaciones de la previa (la lista de `_blocks ?? []` y el `ImmutableArray` intermedio por pieza) ganarían una fracción, no el ×2,5 que pide la media carga. Opciones para el usuario: (a) aceptar CA-3 medido con la máquina libre; (b) la propuesta de hilos (triangular fuera del hilo principal, otra historia), que además cubriría el corte de piezas de la simulación (2,5 ms, ver abajo).
- **Plano entero frente a presupuesto (sustituido):** el plano de 600 m entero y en frío queda en 1,8-2,4 ms, en el límite del presupuesto, y el test habría sido intermitente. Además, no es lo que pasa en un clic: con la caché, en un clic solo se vuelven a cortar las piezas que cambian. CA-1 se mide ahora por escala (el coste por vértice no crece al doblar el plano; tolerancia técnica 1,5) y el presupuesto se comprueba por clic (CA-3).
- **Medidas en `Slow` aunque duran menos de 10 s:** bajo la batería rápida en paralelo, un clic de 1 ms se midió por encima de 2 ms. Las lentas se pasan aisladas.
- **Margen del clic:** 0,99 ms con la máquina libre, pero 1,87 ms con otra carga. Además, el corte de las piezas en la simulación (`RoadPlanPieces`, 2,5 ms según la 040) va también por clic en el hilo principal y por sí solo supera los 2 ms: queda para la propuesta de hilos.
- **1858 frente a 1340 vértices:** el plano de la 040 no se guardó; la reconstrucción tiene menos vértices, pero el test de 1200 m (2568) cubre de sobra el tamaño original.

### Decisiones propias
- Desempate de orejas: (lado nuevo², posición en el anillo ya girado), que reproduce la 040 (`PlanPieceMesh.cs`, `EarCutter`).
- Caché por puntos del anillo partido, solo con el último dibujo (`PlanMeshCache`).
- `CellsPerVertex = 4` (valor técnico de la rejilla; con 16 la medida no cambió).
- `GrowthPerVertex = 1,5` y 7 ejecuciones con mediana (tolerancia técnica de la medida, en el test).

### Captura
**PENDIENTE:** no se puede tomar desde un worktree sin ventana. Qué debe mirar el usuario: dibujar un camino largo (cientos de metros) con un cruce y comprobar que cada clic no da tirones visibles, que el plano se ve igual que con la 040 (mismos triángulos, misma transparencia) y que al llegar el resultado solo cambian los colores.

## Revisión de código
> Autorrevisión de la sesión r478 (sin subagentes), tras el filtro sin modelo (premisas sin hallazgos, batería rápida arriba). Falta la revisión independiente previa a integrar.
- **Exactitud:** la equivalencia la comprueban los 400 trazos con semilla 39, sin partir y partidos a 1 m, contra una copia literal del corte de la 040. El argumento de por qué basta mirar los vecinos y lo bloqueado está en las Notas.
- **Determinismo:** sin diccionarios en el corte; la cola ordena por una clave total (lado, posición); la caché usa un hash solo en memoria y no cambia el resultado.
- **Memoria:** el corte reserva sus arrays por pieza y por reconstrucción, nunca por fotograma. `foreach (... _blocks[at] ?? [])` crea una lista vacía por vértice cortado: es menor y no se ha tocado.
- **Tamaño:** `PlanPieceMesh.cs` pasa de 292 a unas 540 líneas, repartidas en clases de menos de 300 (`EarCutter` unas 150, `PlanPointGrid` unas 100). Separarlas en archivos pide rutas no reclamadas: queda propuesto.
- **Sugerencias pendientes:** (1) mover `EarCutter` y `PlanPointGrid` a su propio archivo; (2) que la principal pase el presupuesto por clic a `data/`.
- **Previa independiente** (`production/informes/revisiones/previa-r478-caminos-059.md`): M1 y m1 tratados en `f99fdecc` (solo tests). m1 cerrado; M1 cerrado como medida, con CA-H059-3 PARCIAL para decisión del usuario. Falta el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Un fallo intermitente ajeno, anotado arriba.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (PENDIENTE)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
