# Revisión independiente: herramientas de trazado (017a, 017b, 019, 027b, 032-036)

Sesión de solo lectura `r322-revision-herramientas`, 2026-12-19. Regla 1 de «Revisión independiente y agentes especialistas» (`.claude/rules/sesiones.md`).

## Filtro sin modelo
- `tools/comprobar-premisas.ps1`: sin hallazgos.
- Última batería: `production/informes/baterias/2026-12-19-bateria.md` (c0f6c8e2, PASS, 1732 + 9398). No he compilado ni pasado tests.
- No repito lo que ya está en `hallazgos-abiertos.md` ni en `2026-12-19-herramientas-028-033-especialista.md`. Siguen abiertos de antes: relieve tras la instantánea (018b-1), firma por referencia (018b-1), subherramientas duplicadas, texto del reloj con el cambio de idioma.

## Qué he leído
- `RegionMirror`, `CaptureBuilder`, `RoadPlanController`, `SiteInspection`, `GroundSection`, `ISiteSection`.
- `ToolSelectorBar` y `ToolPanel` (código y escenas), `ClockTextGate`, `ClockLabel` y el cableado de `ValleyView`.
- `CaptureRoadReader`, `WorldCapture` y `ColumnChunkSet`.
- Los tests de `CaptureBuilderTests`, `RoadPlanControllerTests` y `ToolRegionPublicationTests`.
- Las fichas de las 9 historias y los commits de cada una (`git log --stat`).

Lo he comprobado leyendo el código, y está bien:
- **Caché de `Take` por cuatro versiones.** `ColumnChunkSet.cs:50-57` publica todas las capas de la columna con la misma versión. Basta con la versión de `ColumnFillCount`, y las capas de fill que quedan viejas por encima de `counts.Max()` no se copian.
- **Olvido y fusión.** La instantánea más región en la misma llamada lleva la región en el delta (`ToolRegionPublicationTests:156`), y la réplica no la olvida.
- **`Apply` sin herramienta y `Frame` sin novedades.** Ninguno de los dos reserva memoria: son enumeradores de `HashSet` y spans.
- **`Signature`.** Cambia al llegar un trozo, al editarlo y al publicar la red o los encargos.
- **TDD.** En todas las historias de código el commit `test` va antes del `feat`/`fix`. La 017b es de presentación pura, y solo sus textos tienen test previo.

## Hallazgos

### 1. Medio: con el diálogo de descartar abierto, el teclado sigue actuando (CA-H017b-4 sin cumplir)
- **Dónde:** `src/Game/Tools/ToolPanel.cs:114` y `src/Game/Input/GodotInputAdapter.cs:39-45`.
- **Qué pasa:** `IsDialogOpen` no lo lee nadie en `src/` (Grep). `GodotInputAdapter._Input` lee las teclas antes que la interfaz («so that no control can keep them»), así que el velo del diálogo solo para el ratón.
- **Escenario:** el jugador tiene un plano y pulsa «Descartar». Con el diálogo abierto, Espacio pausa y reanuda, 1-5 cambian la velocidad y las teclas de la cámara la mueven. El criterio dice «nada de debajo actúa».
- **Lo sabía la ficha:** la propia ficha lo anota en «Decisiones propias» («las teclas del juego aún no las bloquea»), pero no está en el registro de hallazgos ni en ninguna historia (018a-1, 018b-1 y 018b-2 no lo citan).
- **Hoy está latente:** «Descartar» está desactivado sin plano, y nadie le da un plano al panel hasta la 018b-1.
- **Arreglo propuesto:** historia pequeña, o criterio dentro de la 018b-2, que es quien conecta las acciones del panel. Mientras el diálogo esté abierto, el despachador de teclas solo deja pasar las acciones del contexto del diálogo, como ya se hace con `TextFieldHasFocus`. Hace falta un test de la regla en `Presentation` y una captura. Archivos: unos 3 (el adaptador o el despachador de contextos, `ValleyView.cs` y, si hace falta, el contexto en `data/game/controls/`).

### 2. Menor: el selector no recompone sus textos al cambiar de idioma
- **Dónde:** `src/Game/Tools/ToolSelectorBar.cs:51-55`.
- **Qué pasa:** pone los textos una sola vez en `Attach` y no se suscribe a `LanguageChanged`. El panel sí lo hace (`ToolPanel.cs:153`).
- **Escenario:** al cambiar el idioma, el panel pasa al nuevo y el selector («Caminos», «Terreno», «plano pendiente») se queda en el anterior.
- **Arreglo propuesto:** el mismo disparador que el hallazgo 11 de r295 (el selector de idioma). Se agrupan los dos en la historia que lo monte, con 1 archivo más.

### 3. Menor: `IsTooDeep` reserva memoria en cada llamada, y `Build` la llama dos veces por trozo
- **Dónde:** `src/Presentation/Tools/RegionMirror.cs:98`, llamado desde `CaptureBuilder.cs:102` y otra vez desde `Take`, en `RegionMirror.cs:104`, aunque `Take` acierte en la caché. A eso se suman los `Where/ToArray` de `CaptureBuilder.cs:96,102`.
- **Qué pasa:** `.ToArray().Max()` copia los 256 `ushort` del trozo (unos 540 B).
- **Escenario:** mientras se dibuja, el plano cambia de versión casi cada fotograma, y cada `Ask` llama a `Build`. Un camino de 200 m con margen 1 ocupa unos 40-50 trozos, así que son unos 50 KB de basura por fotograma, sin contar la captura en sí.
- **Origen:** viene de la 031, no de estas historias, pero la 035 la mantuvo.
- **Arreglo propuesto:** máximo sobre el span con un bucle, y comprobar «demasiado profundo» una sola vez por trozo. Va con un test de asignaciones de `Build` sin cambios (la cota la fija el test). 1-2 archivos, en una limpieza de la réplica o junto a la 018b-1.

### 4. Menor: el plano de terreno usa el espaciado de nodos de los caminos
- **Dónde:** `src/Game/Valley/ValleyView.cs:114-116` (desde la 017a).
- **Qué pasa:** los dos `ToolPlan` se crean con `RoadPlanning.Rules.MinNodeSpacingMm` (`data/logistics/roads/limits.jsonc:7`), y en `data/` no hay espaciado propio de terraformación.
- **Escenario:** si se cambia `min_node_spacing_m` para los caminos, también cambian los trazos del terreno (muro libre, plano inclinado), y no hay ningún `[PREGUNTA]` que lo diga.
- **Arreglo propuesto:** ninguno ahora. Disparador: la primera historia que haga funcionar una subherramienta de terreno, que decide si el espaciado es de terraformación (clave en `data/world/terraforming/`) y lo anota.

### Descartados (verificados, sin consecuencia)
- **Test `Confirm_WithAStrokeInProgressInOtherChunks_…`** (`RoadPlanControllerTests.cs:245-246`): pone el trazo en curso a 140 m, en un mapa de 128 m. `ChunkOf` lo lleva al trozo 15, así que el test sí cubre trozos distintos de los confirmados, solo que fuera del mapa. Es un detalle menor del test.
- **`CaptureRoadReader.Section(id)` con un id degenerado** sigue lanzando. Todos los ids que se leen salen de `SectionsNear`, también los de `RoadPlanJunctions.SectionsAt`, que pasa por `RoadPlanTopology.Near`. Ya estaba anotado en la revisión de la 036.
- **`ToolPanel` no se desuscribe de `LanguageChanged`:** el panel vive lo mismo que el catálogo.
- **`GroundSection` antes de que llegue el relieve:** no se puede consultar un punto del suelo que todavía no se ve.
- **Cadena del texto de la cota (019):** la cubre CA-H020-5.

## Huecos de cruce (práctica 5)
- **Lote con muro, cancelar con agua y vaciado con reserva:** no tocan a estas historias. La captura lleva `PublishedEarthworks` por referencia y la tasación no es de este alcance.
- **Cruce réplica-captura:** está cubierto por la 035 (fusión, pausa con instantánea y región, profundidad).
- **Cruce diálogo-entrada:** no está cubierto. Es el hallazgo 1.

## Veredicto por historia
| Historia | Veredicto | ¿`Hecha` en lote? |
|---|---|---|
| 017a | APROBADA CON SUGERENCIAS (hallazgos 2 y 4) | No: falta la captura CA-H017a-4 revisada por el usuario |
| 017b | CON DEFECTOS (hallazgo 1: CA-H017b-4) | No: criterio sin cumplir y 4 capturas pendientes (018b-1) |
| 019 | APROBADA (deuda de `Selected` ya anotada en la ficha, con disparador en la 020) | Sí |
| 027b | APROBADA | No por sí sola: falta que el usuario acepte CA-H027b-2 (rueda no probada) |
| 032 | APROBADA | Sí |
| 033 | APROBADA | Sí |
| 034 | APROBADA | Sí |
| 035 | APROBADA CON SUGERENCIAS (hallazgo 3, heredado de la 031) | Sí |
| 036 | APROBADA | Sí |

**Pueden pasar a `Hecha` en lote:** 019, 032, 033, 034, 035 y 036.

**Para la principal:**
- Meter los hallazgos 1-4 en `hallazgos-abiertos.md`. El 1 es medio y necesita historia o criterio (propuesta: criterio en la 018b-2).
- Agrupar el 2 con el hallazgo 11 de r295.
- Poner el 3 como limpieza junto a la 018b-1.
- Dejar el 4 como deuda con disparador.
