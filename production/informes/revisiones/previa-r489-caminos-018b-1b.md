---
estado: borrador
fecha: 2026-12-20
autor: sesión r490-previa-r489 (revisión independiente, solo lectura)
---

# Revisión previa: sesion/r489-caminos-018b-1b (historia 018b-1b)

Diff `main...sesion/r489-caminos-018b-1b` (7 commits, `e7154ae0..5fd90d99`), con la ficha completa leída.

## Filtro sin modelo
- `comprobar-premisas.ps1` con `-Ruta` `src/Presentation/Tools`, `src/Game/Tools`, `src/Game/Valley` y `src/Content`: sin hallazgos.
- `validar-docs.ps1`: 1069 archivos, 0 errores y 0 avisos.
- No he compilado ni pasado los tests. Tomo el verde de la ficha (Presentation 1946, Simulation 8858, Content lentas 381).

## Lo comprobado sin hallazgo
1. **El resultado llega al dibujo.** `RoadToolSession.Frame` pasa `_feed.Result`, que es `controller.View`, a `RoadToolNode.ShowResult`. Sin cambios no hay reservas: `RegionOf` y `SeenChunks` guardan su valor, `Declare` devuelve la misma referencia y `TakeWhatIsShown` solo compara. Lo prueba `AFrameWithNothingNew_…`, con 100 fotogramas y 0 bytes. `FullSnapshotRequest` no pide otra instantánea por un `ViewInterest` nuevo con `NeedsFullSnapshot` (`FullSnapshot.cs:46-50`).
2. **Hilo de trabajo.** `Seen.Collect` y `Poll` se llaman desde `_Process`, y Undo, Redo y Discard desde señales de botón: todo en el hilo principal. `View` filtra por `answer.Version == _plan.Version` (`RoadPlanController.cs:62-63`), y `Version` solo crece, así que no puede volver a un número anterior. Una respuesta superada no se pinta y `Summary` solo sale de una respuesta de la versión actual.
3. **Deshacer, rehacer y descartar.** Cada uno sube `Version`, así que la consulta se repite. Al descartar con una consulta en vuelo, el plano queda vacío, no se pide nada (no hay secciones) y la respuesta vieja no coincide con la versión. El caso de vaciar un plano que solo tiene «rehacer» sin cambiar `Version` no es alcanzable: el botón Descartar está desactivado sin plano (`ToolPanel.cs:213`).
4. **Herramienta cerrada.** Se declara `Close`, con la región vacía y `NeedsFullSnapshot` conservado. No se llama a `controller.Frame`, así que no hay consultas nuevas. Undo y Discard no hacen nada. `RegionMirror` olvida los trozos que quedan fuera de la región (`RegionMirror.cs:130`), así que al reabrir no se evalúa sobre datos viejos.
5. **`ToolRegion`.** Lee `ColumnFillsDepthMax` y `ToolRegionMarginChunks` de la misma tabla `terraforming` que el publicador (`SessionProcesses.cs:42`), y hay test.
6. **Desviación aceptable.** `ToolPanelState` vive en Game, junto a Godot. Que lo calculado esté probado en `RoadToolFeed` y la sesión solo lo copie no deja lógica sin test.
7. **TDD.** Cada `test(...)` va antes de su `feat(...)` o `fix(...)`. El fallo inicial se anota con su aserción. Hay 4 archivos de producción. No hay textos nuevos para el jugador ni números de diseño.

## Hallazgos

**M1 (medio): con el juego en pausa la región nunca llega y el plano sale «No se pudo comprobar el plano».**
- **Dónde:** `RoadToolFeed.cs:119-127` envía el interés nuevo. Pero en la partida solo `GameSession.Deliver` llama a `PublishBetweenSteps` (`GameSession.cs:278`), al crear o cargar. Nada vuelve a publicar cuando cambia el interés en pausa: TD-359, «Espera». `CaptureBuilder.Build` falla con «Chunks … have not arrived» (`CaptureBuilder.cs:97-100`) y la sesión entra en pausa (`StepPlanner.FinishSettling`).
- **Escenario:** cargar o crear una partida, que queda en pausa, abrir Caminos y trazar dos puntos. Todo queda en rojo con «No se pudo comprobar el plano» hasta que el jugador pone el tiempo en marcha. CA-H018b-1 está marcado `[x]`, pero no se cumple en el estado inicial del juego. La captura CA-H018b1-4 fallará si se toma en pausa.
- **Arreglo:** el disparador de TD-359 se ha cumplido, porque esta historia es el primer consumidor que cambia el interés en pausa. Según la regla 3 de deuda, la principal la pasa a `Lista (historia X)`: volver a publicar entre pasos, vía `RunBetweenSteps`, cuando cambia el interés. En la rama, la ficha debe decir que CA-H018b-1 en pausa depende de esa historia. En «Pendiente para el usuario» debe pedir que la captura se tome con el tiempo en marcha, o después de esa historia.

**M2 (medio): falso «No se pudo comprobar el plano» cada vez que el plano entra en trozos que todavía no se han declarado.**
- **Dónde:** `RoadToolFeed.cs:81-89` llama a `controller.Frame()`, que pregunta (`Ask` → `Build`), antes de `Declare`. Aunque se invirtiera el orden, los trozos solo llegan con la publicación siguiente. El controlador pregunta igualmente y la respuesta es un fallo para la versión actual. `PlanMarkModel.cs:177` y `ToolPanel.ShowSummary` lo pintan como fallo, no como «Calculando…». El test lo da por bueno: `AnswerTheQueryBeforeTheRegion` afirma `Succeeded == false` (`RoadToolFeedTests.cs:270-275`).
- **Escenario:** con el tiempo en marcha, poner un punto y el siguiente a más de un trozo de margen, o empezar el primer tramo. Durante una publicación, hasta que llega la región y se vuelve a preguntar, el tramo sale en rojo y el panel dice «No se pudo comprobar el plano». Pasa en cada tramo largo.
- **Arreglo, en la rama (≤ 5 archivos con `RoadPlanController.cs`):** declarar antes de preguntar y no pedir la consulta mientras falten trozos de la región ya declarada. Así se queda en «Calculando…» y se pregunta tras `PublicationApplied`. Test primero: cambiar el ayudante del test para que afirme `Result is null` y `IsCalculating` antes de que llegue la región.

**m3 (menor): con Terreno activo, el panel muestra los recuentos del plano de caminos.**
- **Dónde:** `RoadToolFeed.Summary` se conserva con la herramienta cerrada y `RoadToolSession.cs:34-35` lo copia con `HasPlan=false`. `ToolPanel.CountsText` no mira `HasPlan` (`ToolPanel.cs:210,235-255`).
- **Escenario:** trazar un camino con un quiebro no construible y pasar a Terreno. El panel de Terreno dice «1 no construible».
- **Arreglo:** que `Summary` sea `null` con la herramienta cerrada, y un test en `WithTheToolClosed_ThePanelShowsNoPlan_…`.

**Aceptado, no queda abierto:** con un trazo de un solo punto o sin reglas, `IsCalculating` sigue verdadero. Está anotado en la ficha como `[PREGUNTA: aplicada la recomendada]` y coincide con lo que hace el dibujo.

## Para la principal
- TD-359: el disparador se ha cumplido (M1). Pasarla a `Lista` con su historia (Simulation/Session y Loop, fuera de esta rama).
- Antes del repaso hacen falta: el arreglo de M2 y m3 con sus tests, y la nota de M1 en la ficha.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
