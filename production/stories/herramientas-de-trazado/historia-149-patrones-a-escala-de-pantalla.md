# Historia 149: De lejos, la línea «en cola» se sigue leyendo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-27)
> **Rama**: sesion/r949-149
> **Capa**: Presentación · **Tipo**: Visual (con tests de la escala y del dato) · **Estimación**: S
> **Origen**: previas r924-141 y r937-117 (2026-12-27): lo que va en metros del mapa no llega a un píxel de lejos
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), «Requisitos visuales y sonoros», «Patrones a escala de pantalla» (tamaño y grosor mínimos en píxeles) y «Plano confirmado»
> **Requisitos**: TR-trazado-007 · **ADR**: ADR-0017 (marcas de interfaz en el mundo, D9; aprobado)
> **Cambia la simulación**: no
> **Última actualización**: 2026-12-27

## Contexto
La sección de la especificación se reparte en tres historias: **149** (la escala de pantalla y la línea «en cola»), [149b](historia-149b-tramas-a-escala-de-pantalla.md) (tramas, contornos y silueta) y [149c](historia-149c-contorno-grueso-e-icono-de-lejos.md) (contorno grueso e icono cuando la trama no cabe). Hoy `QueuedPlanMarks` dibuja una línea de `0,25 × pattern_tile_m` a cada lado y un guion de `pattern_tile_m` (0,5 m y 1 m), sea cual sea el zoom.

## Regla
- Una sola escala para toda la pantalla: `f` = la menor potencia de 2, y nunca menor que 1, con `f × pattern_tile_m / mpp ≥ pattern_min_tile_px`, donde `mpp` son los metros por píxel en el suelo del centro de la vista (`CameraProjection.MetresPerPixel`). A potencias de 2 para que la trama no resbale al mover la cámara y solo se rehaga la malla al cambiar de escalón. [PREGUNTA: aplicada la recomendada — una escala por pantalla, no una por marca.]
- Si la vista no corta el suelo delante de la cámara, se usa como distancia el plano lejano (`Camera3D.Far`). Es la guarda contra una escala infinita.
- Solo cambia el grosor y el ritmo en pantalla; el eje dibujado no cambia («se ensancha el trazo en pantalla, no la geometría»).

## Valor que va a data/
| Clave (`data/game/tools/drawing.jsonc`, bloque `plan_view`) | Valor | Rango del esquema |
|---|---|---|
| `pattern_min_tile_px` | 12 [PREGUNTA: aplicada la recomendada — 12 px: línea «en cola» de 6 px, guion y hueco de 12 px] | 4–64 |

Con 12 px y `pattern_tile_m` = 1, la escala sigue en 1 hasta que un píxel cubre más de 1/12 m: a 1080 px de alto y 50° de campo, unos 97 m. A la distancia inicial (150 m) ya vale 2, y a 1000 m vale 16. El dato es de presentación (`drawing*`): no entra en el hash.

## Criterios de aceptación
**Con test**
- [x] CA-H149-1: la función de escala de `Presentation` da 1 con `pattern_min_tile_px × mpp ≤ pattern_tile_m` (también en el valor exacto); 2 justo por encima; 4 justo por encima del doble. En todos los casos con `f > 1`, el lado en pantalla queda en `[mín, 2 × mín)`. — `ScreenPatternTests.Scale_*`
- [x] CA-H149-2: la distancia al suelo del centro de la vista es la del **primer corte** de la vista con el relieve (también mirando ladera arriba con la cámara baja); si la vista no lo corta delante de la cámara dentro de la distancia máxima, da la máxima. — `ScreenPatternTests.ViewDistance_*`
- [x] CA-H149-3: `pattern_min_tile_px` se carga de `drawing.jsonc` a `PlanViewParameters.PatternMinTilePx`; el esquema rechaza que falte, 3 y 65. — `PlanViewDataTests`

**Con captura** (semilla 1, las mismas escenas de las capturas de la 117)
- [ ] CA-H149-4: con una zanja y un camino confirmados en pausa, a distancia inicial (150 m) y muy alejada (unos 1000 m), la línea «en cola» se ve entera en las dos, y discontinua en los trazos de al menos tres guiones de largo; se compara con `05-vista-lejana-linea-fina.png` de la 117.
- [ ] CA-H149-5: de cerca (unos 20 m) la línea mide lo de hoy (0,5 m de ancho, guiones de 1 m).

**Sin test ni captura propia (lo comprueba la revisión)**
- [ ] CA-H149-6: con la cola y el escalón quietos no se rehace la malla ni se reserva memoria por fotograma; la malla se rehace al cambiar la cola o el escalón, con o sin herramienta abierta.

## Notas de implementación
- `QueuedPlanMarks` guarda las líneas del último `Draw`, mira la cámara en `_Process` (`GetViewport().GetCamera3D()`) y redibuja si cambia `f`. `RoadToolNode` y `TerrainToolNode` no cambian.
- El corte sale de un `TerrainPicker` sin ángulo rasante mínimo, hecho sobre el `TerrainHeightSampler` que ya recibe en `Attach`; `CameraNode` ya fija `Far` en cada fotograma. No hay cableado nuevo.
- La función de escala es la que reutilizan la 149b y la 149c.

## Fuera de alcance
- Tramas del plano, marcas de Editar y silueta (149b); contorno grueso e icono (149c).
- Chevrones, punteados de relleno, rayado de corte y de "respetar caminos": aún no se dibujan; quien los dibuje usa la misma escala.

## Archivos (6 de producción)
- `src/Presentation/Tools/ScreenPattern.cs` (nuevo: escala y distancia al suelo)
- `src/Presentation/Camera/TerrainPicker.cs` (constructor sin ángulo rasante; arreglo de H1 de la previa)
- `src/Game/Tools/QueuedPlanMarks.cs`
- `src/Content/PlanViewParameters.cs`
- `data/game/tools/drawing.jsonc`
- `data/game/tools/drawing.schema.json`
- Tests: `ScreenPatternTests.cs` (nuevo, `Presentation.Tests`) y `PlanViewDataTests.cs`.

## Dependencias
141 y 117, `Hecha`. Antes que 149b y 149c.

## Evidencias
**Exigido**: test antes que la implementación (CA-H149-1 a 3) y capturas revisadas por el usuario (CA-H149-4 y 5).
**Fallo inicial** (commit `119fca1eb`, firmas sin comportamiento):
```
dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ScreenPatternTests" -m:1
System.NotImplementedException (ScreenPattern.Scale y ScreenPattern.ViewDistanceM)
Con error: 16, Superado: 0

dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~PlanViewDataTests" -m:1
BaseData_PlanView_HasTheStartingValues: Assert.Equal() Failure ... PatternMinTilePx = 12 / Actual PatternMinTilePx = 0
Load_MissingPatternMinTilePx_IsRejectedNamingIt: Assert.Throws() Failure: No exception was thrown
Load_PatternMinTilePxAtAnEndOfItsRange_IsTaken (4 y 64): propiedad rechazada por el esquema
Con error: 4, Superado: 10
```
Los casos 3 y 65 ya pasaban en rojo (el esquema rechazaba la clave entera): son guardas del rango.

**Verde final** (2026-12-27): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: `Presentation` 2988 pasan, `Simulation` 10708 pasan y 1 omitido, 0 fallan. Lentas en Release: `Content` 381 pasan; `Presentation` `Tools` 4 pasan. Build sin warnings y `dotnet format --verify-no-changes` limpio. Sin las lentas de `SimCli` y `Session` ni hash: el dato es `drawing*` (`sesiones.md`).

**Captura** (2026-12-27, semilla 1, jugando con el MCP, ventana de 1152 × 648; en `production/informes/evidencias/herramientas-de-trazado-149/`; **pendiente de revisión del usuario**, CA-H149-4 y 5):
- `01-distancia-inicial-150m.png`: zanja de dos tramos y camino, «En cola», en pausa; líneas enteras y discontinuas.
- `02-vista-alejada-1100m.png`: **qué mirar**: el mismo sitio a unos 1100 m; se ven los guiones de las dos (comparar con `05-vista-lejana-linea-fina.png` de la 117). El camino (el trazo recto) tiene menos de tres guiones de largo. Los dos textos «En cola» se apoyan sobre su punto, enteros, y la línea no los pisa (repetida tras la previa; 01 y 03 son de antes y en ellas el texto va centrado en su punto).
- `03-de-cerca-20m.png`: guiones de 1 m, como antes.
- `04-alejada-sin-herramienta.png`: lo mismo que la 02 sin herramienta abierta.
- A 648 px de alto el escalón a 1100 m es 32 (la ficha da 16 a 1000 m con 1080 px): sale de la misma fórmula.

**Tras la previa r953** (2026-12-27). Fallo inicial de H1 (commit `test(...)`, firma que devolvía la distancia máxima):
```
dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ScreenPatternTests" -m:1
ViewDistance_LookingUpAHillside_IsThatToTheFirstCut(14, 10) y (15, 20): Expected 20, Actual 20000
ViewDistance_LookingDown_...: Expected 28,284, Actual 1000
Con error: 3, Superado: 15
```
Verde: `Presentation` sin lentas 3004 pasan, 0 fallan; `dotnet build TheGrass.sln` sin warnings. H2 (altura sobre el suelo en proporción a la escala) no tiene captura sobre un borde de escarpe.

## Revisión de código
Autorrevisión, 2026-12-27, sobre el `feat` (la independiente previa a la integración queda pendiente).
- Solo presentación: no lee ni envía nada nuevo. El dato es `drawing*`: fuera del hash.
- CA-H149-6: `_Process` sale sin hacer nada con la cola vacía; con la cola y el escalón quietos solo calcula estructuras por valor y compara un número. La malla se rehace en `Draw` y al cambiar de escalón. `QueuedPlanMarks` no depende de la herramienta abierta.
- Previa r953 (H1 a H3), arreglada: la distancia es la del primer corte de la vista (`TerrainPicker`); la línea se levanta del suelo en proporción a la escala; el texto «En cola» se apoya en su punto y se pinta sobre la línea.
- Una escala no finita (ventana sin alto) da 1, para no dibujar vértices inválidos.
- `comprobar-deuda.ps1`: ninguna deuda EXACTA; las CARPETA de `src/Content` no cumplen su disparador (solo se añade un campo).
- Sin hallazgos abiertos propios.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

**Captura aceptada por el usuario el 2026-12-27** (`02-vista-alejada-1100m`).

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
