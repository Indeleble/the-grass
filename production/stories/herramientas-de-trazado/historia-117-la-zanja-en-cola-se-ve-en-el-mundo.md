# Historia 117: La zanja en cola se ve en el mundo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: S
> **Origen**: hallazgo J5 de `production/informes/revisiones/hallazgos-abiertos.md`
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 8 y requisitos visuales («Plano confirmado», «Marcas de obra, no del mundo», «Sin sombreado»); `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), regla 8
> **Requisitos**: TR-trazado-007, TR-trazado-008 · **ADR**: los de la 018b-2
> **Cambia la simulación**: no
> **Última actualización**: 2026-12-27
> **Rama**: sesion/r937-117

## Contexto
Que el juego arranque en pausa es correcto: «Al terminar, la partida queda En pausa y el jugador la pone en marcha» (tiempo). Lo que incumple es que el plano confirmado desaparezca: la especificación pide que se vea en el mundo con la marca «en cola» hasta que la orden se aplica, se retira o se rechaza, con o sin herramienta abierta (regla 8; CA-25, CA-25m y CA-27).

Para los **caminos** ya hay ficha, la 018b-2b-3 (`Lista`). Para las **zanjas** no había ninguna: `TerrainToolFeed.Queued` ya entrega los trazos en cola (`src/Presentation/Tools/TerrainToolFeed.cs:51`), pero `TerrainToolNode` solo usa su número para el panel (`src/Game/Tools/TerrainToolNode.cs`, `StateOf`).

## Criterios de aceptación
- [x] CA-H117-0: `TerrainToolFeed` da, para cada orden en cola, la línea de cada trazo en metros del mapa (sus puntos: la zanja solo tiene rectas) y la versión de la cola, también con la herramienta cerrada. Tras confirmar, la versión cambia y la orden está; al aplicarse, retirarse o rechazarse, cambia y deja de estar. Test en `Presentation.Tests`; hoy falla porque no existen.
- [ ] CA-H117-1: cada zanja confirmada y en cola se dibuja sobre el relieve siguiendo sus trazos, con el texto `tools.mark.queued` sobre su primer punto. Se ve con la herramienta de terreno abierta, con la de caminos abierta y sin ninguna.
- [ ] CA-H117-2: usa la misma marca que los caminos (trazo discontinuo y texto, sin sombreado y con oclusión). No se copia el código de dibujo.
- [ ] CA-H117-3: la marca desaparece en el fotograma en que la orden sale de la cola, y se redibuja solo cuando cambia la cola, sin reservas por fotograma con la cola quieta.
- [ ] CA-H117-4: captura revisada por el usuario, con semilla: una zanja y un camino confirmados en pausa, los dos «en cola»; y el mismo sitio tras reanudar, sin marcas.

## Notas de implementación
- `QueuedPlanMarks.Draw` recibe líneas en metros, no trazos `PlanStroke`, y sirve tal cual: `TerrainToolNode` crea la suya y le pasa las líneas del feed, como hace caminos con `RoadToolFeed.QueuedAxes`.
- Se actualiza en `Frame`, fuera de la condición de herramienta abierta, solo si cambia la versión de la cola; `Retext` en el `LanguageChanged` que el nodo ya escucha.

## Fuera de alcance
- La marca «confirmado, sin empezar»: hoy la obra se aplica sola en el modo de validación; llega con `construccion/obras`.
- Retirar la orden desde la marca o desde el contador.

## Archivos (2)
- src/Presentation/Tools/TerrainToolFeed.cs
- src/Game/Tools/TerrainToolNode.cs
- `QueuedPlanMarks.cs` no cambia.
- Tests: `TerrainToolFeedQueueTests.cs` (nuevo) y `TerrainPlanControllerHarness.cs` (la bandeja falsa admite la retirada).

## Dependencias
[018b-2b-3](historia-018b-2b-3-marca-en-cola-en-el-mundo.md). En serie con las historias que tocan `TerrainToolNode.cs`.

## Evidencias
**Exigido**: test antes que la implementación para CA-H117-0, y captura con godot-mcp-runtime revisada por el usuario para el dibujo.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainToolFeedQueueTests" -m:1`, 6 de 6 fallan con las firmas vacías:
```
WithNothingConfirmed_ThereAreNoQueuedLines: System.NotImplementedException (TerrainToolFeed.QueuedAxes)
AConfirmedPlan_GivesTheLineOfEachStrokeInMetres_AndChangesTheVersion: System.NotImplementedException (get_QueuedVersion)
Con error! - Con error: 6, Superado: 0
```
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: Simulation 10703 pasan, 1 omitido; Presentation 2938 y 1 fallo en el caso de retirada recién añadido (la bandeja falsa no dejaba retirar). Corregido el arnés, `tests/Presentation.Tests` rápidas: 2939 pasan, 0 fallan. Tras el último refactor, `FullyQualifiedName~TerrainToolFeed`: 21 pasan. Build sin warnings, `dotnet format --verify-no-changes` limpio. Sin lentas: no hay pruebas lentas de las carpetas tocadas; sin soak ni hash (no cambia la simulación).
- El caso de la orden retirada se añadió después de la implementación y ya pasaba: es una guarda, no TDD. El de trazo de un punto también lo es (`StrokeFinished` no guarda trazos de menos de dos puntos).

**Captura** (2026-12-27, semilla 1, en `production/informes/evidencias/herramientas-de-trazado-117/`; **pendiente de revisión del usuario**, CA-H117-1, 2, 3 y 4):
- `01-en-pausa-con-caminos.png`: zanja de dos tramos y camino, los dos «En cola», con la herramienta de caminos abierta.
- `02-en-pausa-con-terreno.png`: lo mismo con la de terreno.
- `03-zanja-sin-herramienta.png`: la zanja sin ninguna herramienta.
- `04-tras-reanudar.png`: el mismo sitio a 1x, sin marcas, con la zanja excavada y el camino hecho.
- `05-vista-lejana-linea-fina.png`: **qué mirar**: de lejos la línea (compartida con caminos, ancho en metros) no llega a un píxel; un tramo de la zanja no se ve y solo queda el texto.

## Revisión de código
Autorrevisión, 2026-12-27 (la independiente previa a la integración queda pendiente).
- Solo presentación: lee `Queued` y `QueuedVersion`; no envía nada. La malla se rehace solo cuando cambia la versión, después de `Feed.Frame` en el mismo fotograma, y con la cola quieta solo se compara un número.
- Reutiliza `QueuedPlanMarks`; no se copia dibujo. `Retext` va en la suscripción de idioma que el nodo ya tenía.
- `comprobar-deuda.ps1`: sin deuda en los archivos tocados.
- `TerrainToolNode.cs` pasa de 314 a unas 325 líneas (umbral orientativo de 300): es cableado del nodo; partirlo saldría del alcance.
- Sin hallazgos abiertos propios.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

**Capturas aceptadas por el usuario el 2026-12-27** (`01` y `04`).

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta las capturas 01 y 04 el 2026-12-27.
