---
titulo: Revisión independiente del módulo de acequias
sistema: agua/obras-hidraulicas
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/epics/obras-hidraulicas.md
  - production/informes/revisiones/hallazgos-abiertos.md
  - docs/10-sistemas/agua/obras-hidraulicas/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
---

# Revisión independiente del módulo de acequias (2027-01-01)

Sesión `r1311-modulo-acequias`, solo lectura, sobre `44c4fea57`. **No se ha compilado ni se han pasado tests**: los hallazgos están verificados leyendo el código de punta a punta, no reproducidos en una partida. El primer paso de cada arreglo es su test en rojo.

**Filtro previo.** `comprobar-premisas.ps1`: sin hallazgos. Último registro de batería: `2026-12-31-bateria.md`, PASS sobre `dfb1ca3f1`. Es anterior a las últimas integraciones (entre ellas 015e, 015h y 015i) y no las cubre; lo hará la que está pasando la principal.

**Veredicto: CON DEFECTOS.** Hallazgos abiertos: 6 (1 serio, 3 medios, 2 menores). Los cuatro primeros son cruces entre la acequia y otro sistema.

## Hallazgos

### M1 (serio) — Cancelar una obra junto a una acequia puede dejar el encargo en «Cerrando» para siempre
- **Dónde:** `World/Terraforming/ClosingSurroundings.cs:23` (`IsOccupied` mira caminos, edificios y encargos, no columnas bloqueadas) y `ClosingBatters.cs:198` (`Treads`). `Batters.cs:53` tampoco lo mira. El editor rechaza después la celda: `TerrainEditor.cs:263`.
- **Escenario:** un corte de 2 m ya terminado, a su lado una celda sin terminar (por ejemplo, un relleno que espera tierra) y, al otro lado de esa celda, una acequia. Se cancela el encargo. El talud de cierre sale de la huella y alcanza una celda de la acequia, así que `ApplySegmentHandler.cs:31` rechaza el tramo entero con `CellBlocked`. `ValidationModeExecutor.cs:22` lo vuelve a mandar en cada paso y siempre se rechaza.
- **Consecuencia:** el encargo no termina, y no se puede cancelar otra vez (`CancelWorkOrderHandler.cs:65`: solo sin empezar o empezado). Su huella queda ocupada. Hoy no hay salida, porque quitar una acequia (053) no está hecho. Contradice la regla 12 de terraformación: «Cerrando siempre termina». Vale igual para el encargo de un camino, que usa el mismo cierre.
- **Arreglo:** una columna bloqueada cuenta como ocupada al planear el cierre; el borde queda como escalón abierto (`Treads`). Archivos: `ClosingSurroundings.cs` (recibe el terreno) y `Session/SessionTerraforming.cs:178`. Tests: corte y relleno de cierre que alcanzan una acequia; el encargo acaba en Cancelado. La regla 12 no nombra la acequia entre las causas: proponer el añadido.

### M2 (medio) — Un plano que continúa otro todavía en cola deja un escalón sin decirlo
- **Dónde:** `Preview/DitchJoint.cs:205` (`BedOf` mira la captura y los trazos anteriores del mismo plano) y `Presentation/Tools/DitchPlanController.cs:195` (`PlanOf` solo lleva los trazos del plano abierto; `Queued` existe, pero solo se dibuja).
- **Escenario:** en pausa y en llano, se confirma una acequia de 0,5 m de hondo. Sin reanudar, se traza otra desde su punta con 0,3 m y se confirma. La vista previa no conoce la primera. Al reanudar se aplican las dos y la unión queda con un escalón de 20 cm. Confirmadas a la vez, o con la primera ya construida, no lo habría.
- **Consecuencia:** incumple la regla 3 («Continuar una acequia construida»). La pregunta 5 de la 015i quería justo que el resultado no dependiera de cuándo se confirma. Si comparten cara, el segundo plano vuelve rechazado: es el caso J2 de los caminos.
- **Arreglo:** pasar los planos en cola al evaluador como trazos anteriores (caras ocupadas y fondos), sin meterlos en el comando. Archivos: `DitchPlanController.cs`, `DitchConfirmation.cs`, `DitchPreview.cs`, `Preview/DitchPlanEvaluator.cs`.

### M3 (medio) — Una acequia puede cortar la plataforma de un cruce de caminos llano
- **Dónde:** `HydraulicWorks/DitchFaceUse.cs:83-101` y, en la vista previa, `Preview/DitchPlanEvaluator.cs:343`. Un camino sin encargo solo ocupa su franja (`Roads/RoadFootprints.cs:90`).
- **Escenario:** cruce en T en llano. No pide encargo, porque no mueve tierra, y su plataforma sobresale de las franjas. Una acequia por esas celdas se acepta. En el orden contrario se rechaza: `RoadPlanEvaluator.cs:304-321` sí cuenta la plataforma, y `SessionRoadOverDitchTests.cs:97` lo fija con «it is road all the same».
- **Consecuencia:** el resultado depende del orden de construcción. Después, un plano de caminos que vuelva a poner plataforma en ese cruce se rechaza con `on_ditch`.
- **Arreglo:** contar las celdas de las plataformas de los cruces vivos, igual en el estado y en la captura. La red no guarda esas piezas (hallazgo H2 de `hallazgos-abiertos.md`), así que hay que calcularlas o esperar a 052a y 052b. Archivos: `RoadFootprints.cs`, `DitchFaceUse.cs`, `DitchPlanEvaluator.cs`. Conviene decidir antes cuál de las dos vías.

### M4 (medio) — Los acopios y las acequias no se ven entre sí
- **Dónde:** `World/Terraforming/StockpilePlacement.cs:16-38` y `StockpileSurplus.cs:226` (el acopio automático) no miran canales. `DitchFaceUse.cs:62-77` no mira acopios: solo el bit `NoBuilding`, que ningún código de `src/` pone.
- **Escenario:** se excava junto a una acequia recién hecha y seca, sin acopio con sitio. El automático nace en la celda libre más cercana, que puede ser la de la acequia. Al llegar el agua, si la celda pasa del umbral de «con agua», el acopio queda mojado y su tierra no se puede usar.
- **Consecuencia:** obras que se quedan esperando una tierra que existe. Cuando se dibujen los acopios, además, un montón taparía la acequia. Hoy no se dibujan.
- **Arreglo:** que una celda con columna bloqueada no admita acopio, puesto o automático. Archivos: `StockpilePlacement.cs`, `StockpileCommands.cs` (motivo) y su texto en `data/locale/`. `[PREGUNTA]` La regla 5 de terraformación excluye edificios, caminos y agua visible, pero no acequias; y la regla 3 de obras no dice si se puede trazar sobre un acopio. Recomendado: no, en los dos sentidos.

### M5 (menor) — Al confirmar no se compara el fondo que vio el jugador
- **Dónde:** `Presentation/Tools/DitchConfirmation.cs:221` (`IsSame`: clase, trazo, motivos y caras).
- **Escenario:** entre la última vista previa y la revalidación se aplica un paso que baja el terreno del trazo o construye la acequia que continúa. Las caras son las mismas y el fondo no: se manda la nueva sin avisar. La ventana es corta, porque la vista previa se rehace con cada publicación.
- **Arreglo:** comparar también los fondos y las bocas (`Levels` y `Order.Profile`). Archivo: `DitchConfirmation.cs`. La `[PREGUNTA]` del código solo habla de las caras.

### M6 (menor) — La cinta de agua rehecha por un cambio de terreno no avisa a quien la dibuja
- **Dónde:** `Presentation/View/ValleyDitches.cs:74` y `:108-122`: `Remake` devuelve los trozos cambiados, pero `RemakeStale` descarta la lista y `Frame` no devuelve nada.
- **Escenario:** al montar la cinta en el valle (017i), excavar junto a una acequia rehace su malla en memoria y la pantalla sigue con la vieja. Hoy no se ve, porque la cinta no está montada.
- **Arreglo:** que `Frame` devuelva los trozos, como `Apply`. Añadirlo como criterio de la 017i, que ya toca `ValleyDitches.cs` y `ValleyView.cs`.

## Mirado y sin defecto
- **Guardar y cargar:** acequias, canales, caudales y profundidades nuevas; la tabla se manda entera tras cargar.
- **Agua en los extremos:** un extremo abierto que pasa a canal al continuar la acequia, y uno que se tapa y se vuelve a abrir. Excavar junto a un extremo cuenta como cara nueva para los subpasos.
- **GPU y gemela:** `water_step`, `water_ditch`, `water_summary` y `water_surface` repiten las fórmulas de la gemela (nivel, reparto entre canales, caída en la boca, roce, tope y resumen). Comparado a mano; no se ha pasado el arnés.
- **Deshacer y rehacer** cortes y trazos reabiertos, y a qué trazo apunta un plano devuelto.
- **Bordes del mapa:** trazo, caras, extremos abiertos y difusión.
- **Encargos en cierre:** el estado y la captura los leen igual.
- **Descartado por estar ya decidido o previsto:** muro sobre acequia (025-027 de `acequias-que-riegan`), escalón cuando la nueva es más honda (pregunta 1 de la 015i) y J6, L1, L4 y L5.

## Historias `Implementada` de obras-hidraulicas
| Grado | Historias |
|---|---|
| **Revisadas** (código de producción leído) | 012a2, 014, 015, 015d, 015e, 015f, 015g, 015h, 015i, 016a, 017g, 036, 037, 039, 040, 041, 043, 044, 046, 050, 051, 052, 054, 055 |
| **Revisadas en parte** | 012a, 012b y 038 (sombreadores sí; el C# de `WaterGpu` y el arnés no) · 015c (motivos sí; selector no) · 016d y 016e (opciones sí; panel no) · 035 (lector sí; esquema no) · 016b, 016c, 016f, 017f y 017h (código sí; faltan capturas) |
| **No revisadas** | 015a, 015b y 045a (datos y esquemas) · 017a (medida de GPU) · 031 y 032 (solo tests y arnés) · 042 (prototipo) |

Las historias con M1-M4 en su terreno son 005 (ya `Hecha`), 014, 015 y 015i. Las visuales siguen necesitando capturas aceptadas por el usuario antes de cerrarse.

## Para el bloqueo de `integrar.ps1` (añadido por la principal)
Cuentan las revisadas, las que tienen el código leído y solo les faltan capturas, y la 045a (revisión independiente propia). Faltan: 012a, 012b, 038, 015c, 016d, 016e, 035, 015a, 015b, 017a, 031, 032 y 042.

Historias revisadas: 012a2, 014, 015, 015d, 015e, 015f, 015g, 015h, 015i, 016a, 017g, 036, 037, 039, 040, 041, 043, 044, 046, 050, 051, 052, 054, 055, 016b, 016c, 016f, 017f, 017h, 045a

## No mirado
- Los sombreadores del terreno (`terrain_surface.gdshader`, `dug_field.gdshaderinc`) y `water_look.gdshaderinc`; `Terrain3DView` y `DugTileTextures`.
- El C# de `src/WaterGpu`, `DrawingToolBinding`, `DitchView`, el panel y el selector de herramientas, y los textos de `data/locale/`.
- La calidad de los tests: solo se ha leído `SessionRoadOverDitchTests`.
- Qué pasa con los árboles que ya están en la celda de una acequia nueva.
- El coste con muchas acequias: está previsto medirlo en la 016g y la 017i.
