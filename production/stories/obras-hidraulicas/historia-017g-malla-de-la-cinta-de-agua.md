# Historia 017g: La malla de la cinta de agua a lo largo del trazo

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1200-cinta
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1116: partida de la [017](historia-017-ver-la-acequia-y-su-agua.md))

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41 (dónde está el agua).
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Presentation, sin Godot

### Por qué una cinta
La lámina del juego tiene un vértice cada 4 m y busca el agua de zanjas de 2 m o más. La de prueba, una malla de 0,25 m, no vale para el mapa entero. La cinta solo existe donde hay acequia. **No está probada en el prototipo**: es su recomendación.

## Criterios de aceptación
Test antes en todos; aserción que falla en el primero: una recta de 10 m da 0 vértices.
- [x] Por trozo de vista, una tira de triángulos sobre el trazo, más ancha que la boca de la acequia en ese punto, para que la recorte la forma y no la malla. — `Update_OfAStraightDitch_…`, `Update_OfAWidth_…`, `Update_OnAHillside_…`.
- [x] El ancho sale de `PublishedDitch`, no del tipo: casos de 0,2, 0,5 y 1 m (r1137). — `Update_OfAWidth_IsWiderThanItsMouthByLittle`.
- [x] En una boca (la solera por encima del terreno de la celda de fuera), la cinta acaba en la cara de la orilla: no entra en el hueco `[PREGUNTA: aplicada la recomendada: la caída no se dibuja aparte]`. — `Update_OfADitchThatOpensOverAHole_EndsAtTheFaceOfTheBank`.
- [x] Cada vértice lleva las dos celdas de la cadena entre las que está y su peso (la celda *k* está en *k* · T/n; son las de `PublishedDitch.Cells`, n + 1 en orden desde el inicio del trazo, y n es `Faces.Count`), nunca celdas de fuera de la cadena. Los dos bordes de una misma sección llevan los mismos valores: el nivel no cambia a lo ancho. — `Update_OfADitch_GivesEachVertexTheTwoCellsItLiesBetween`.
- [x] En arcos de 2 m no hay triángulos del revés. En la frontera entre trozos las secciones coinciden, sin hueco ni solape. — `Update_OfAnArcOfTwoMetres_…`, `Update_OfADitchOverTwoChunks_…`.
- [x] En una unión, cada acequia trae su cinta; donde se cruzan se marca cuál dibuja, para que no se sumen dos transparencias. — `Update_OfTwoDitchesThatCross_…`, `Update_OfADitchThatGoesOnFromAnother_HidesNothing`.
- [x] Solo se rehacen los trozos que dice `DitchMirror`. — `Update_RemakesOnlyTheChunksThatTheChangeReaches`.

## Archivos
Producción: 3 (≤ 5).
- src/Presentation/View/DitchWaterRibbon.cs (nuevo: la malla de un trozo y cómo se corta)
- src/Presentation/View/DitchRibbonLine.cs (nuevo: el trazo medido por su longitud y su banda)
- src/Presentation/View/ValleyDitches.cs (nuevo: guarda las cintas; la 017f la amplía)

## Fuera de alcance
- Dibujarla (017h). La interpolación en el tiempo: la vista no interpola el agua (ADR-0010 D9).

## Dependencias
- Depende de: 013 (con las caras y las celdas de la cadena, ya publicadas en su rama) y 017c (la boca en cada punto).
- Desbloquea: 017h. En serie con 017f (comparten `ValleyDitches.cs`).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchWaterRibbonTests" -m:1`,
con `ValleyDitches` solo como firmas: 14 fallan, 0 pasan.
- `Update_OfAStraightDitch_GivesVerticesAlongIt` (recta de 10 m): `Assert.NotEmpty() Failure: Collection was empty`.
- `Update_OfADitchOverTwoChunks_…`: `Assert.Equal() Failure: Collections differ — Expected: [0, 1], Actual: []`.
**Verde final** (2026-12-30):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: 3.824 de Presentation y 12.161 de Simulation
  (1 omitido), 0 fallos.
- `dotnet format --verify-no-changes`: sin cambios.
- Sin lentas propias: la de `View.Ditch` es el tiempo de la tesela de la 017c, que pide Release y sola; dio
  5,25 ms al pasarla por error en Debug con las demás, y la historia no toca ese código.
**Capturas**: no aplica. Nada dibuja todavía la cinta (017h).

**Desviaciones y decisiones propias**:
- Ancho a cada lado: donde el talud llega al terreno (en el eje o en el borde más alto) más una muestra del
  campo (250 mm). `[PREGUNTA: aplicada la recomendada: sin dato nuevo de margen]`
- Cada tramo tiene sus cuatro vértices; `Draws` es falso donde el eje pasa por la banda (medio ancho, extremos
  planos) de una acequia de id menor. `[PREGUNTA: aplicada la recomendada: manda el id menor]`
- La boca se mira en los dos extremos con la condición del criterio; también vale para un extremo sin marcar o
  que desagua si su solera queda sobre el terreno de la última celda. `[PREGUNTA: aplicada la recomendada]`
- En el interior de una curva más cerrada que el ancho, el borde no retrocede (triángulos sin área).
- Como pide el criterio, solo rehace con un cambio de acequias: si se terraforma al lado, el ancho y la boca
  quedan como estaban. A tener en cuenta al montarla (017f, 017h).
- El relieve ha de estar aplicado en la réplica antes de `Apply`.
- Un archivo más de los previstos (`DitchRibbonLine.cs`), por el umbral de tamaño de clase.

## Revisión de código
Autorrevisión de la sesión sobre `main...HEAD` (hasta `465588a1b`). No sustituye a la revisión antes de integrar;
la rama es dibujo, así que puede hacerla la principal.
- Solo `src/Presentation`, sin Godot; sin valores de diseño nuevos en el código.
- Límite conocido: cada cambio vuelve a cortar enteras las acequias que alcanzan los trozos marcados, y compara
  cada una con las de id menor; con kilómetros de acequia se verá en la medida de la 017i.
- Hallazgos abiertos: ninguno.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
