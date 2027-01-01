# Historia 045: El imán en el valle: anillo del radio real, anuncio y Alt

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r579-045
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`: «no hay imán ni feedback de snap». `RoadToolNode` (`src/Game/Tools/RoadToolNode.cs:97-115`) solo atiende el clic y la tecla Intro: no sigue el cursor ni lee Alt. `controls.jsonc` no tiene contexto de nivel 4 para Trazar ni las teclas Alt y Mayús en `inputs` (`data/game/controls/controls.jsonc:19-37`).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 2 (acciones «Alternar imán · Suspender imán (mantener)», contexto Trazar, nivel 4; alternativa a mantener pulsado, regla 2c), regla 9 (el imán vuelve a activarse al abrir la herramienta), regla 11, Requisitos visuales «Imán y uniones» («el punto de enganche se marca con un anillo del radio real del imán y el anuncio de la regla 11, icono y texto»), Parámetros (nota de `distancia_iman_px`: «el anillo del imán se dibuja con su radio real») y Requisitos de interfaz «Accesibilidad» (imán que se puede desactivar).
**ADR**: ADR-0011 (aprobado): entrada por acciones con nombre y lógica sin Godot; ADR-0017 (aprobado) D9 (marcas en el mundo: sin sombreado, sin niebla, con desplazamiento de profundidad; nunca solo por color).
**Ensamblado**: Game · **APIs de Godot**: `MeshInstance3D`/`ImmediateMesh`, `Label3D`

## Criterios de aceptación
- [x] CA-H045-1 (`RoadMagnetCursorTests`: `Frame_NothingMoved_DoesNotAskAgain`, `Frame_CursorCameraOrPlanMoved_AsksAgain`, `Frame_ViewHeightOrFieldOfViewChanged_AsksAgain`, `Frame_NothingMoved_ReservesNoMemory`, `Frame_NoGroundUnderTheCursor_ShowsNothing`, `Frame_CursorOffTheValley_…`, `Frame_NoToolOpen_ShowsNothing`, `ResolveAt_NearTheEnd_…`; `RoadMagnetNetworkTapTests`; cableado en `RoadToolNode`/`ValleyView`, sin test: Game): `RoadToolNode` crea el `RoadMagnet` de la 043 con la red publicada y los parámetros de la 042 (copiados de `DrawingToolParameters`, de `Content`, al registro de parámetros de `Presentation`) y se lo pasa a `RoadToolInput` (`RoadToolNode.cs:64`); con Trazar activo, cada fotograma en que el cursor o la cámara se mueven pide el punto resuelto (sin reservar memoria por fotograma); sin punto bajo el cursor no hay anillo ni anuncio.
- [x] CA-H045-2 (`RoadMagnetCursorTests`: `Frame_CursorNearTheEndOfAStroke_…`, `RingRadius_IsTheReachOfTheMagnetAtThePoint` ×4, `Frame_RingRadius_UsesTheScaleAtTheJoinedPoint`, `Frame_NothingInReach_ShowsNothing`, `Frame_TooFarToJoin_…`; `ProjectedMagnetScreenTests`; el dibujo, pendiente de captura): con ancla, un anillo marca el punto de enganche con el radio real del imán en el suelo (el menor de `snap_distance_px` convertido a metros en ese punto y `max_snap_distance_m`, y nunca menos de `min_node_spacing_m`, que engancha siempre: CA-H043-2); y junto a él, el icono y el texto del anuncio de la 044. Sin ancla, ni anillo ni anuncio.
- [x] CA-H045-3 (`RoadMagnetCursorTests`: `SuspendHeld_…`, `SuspendHeld_WithCtrlOrShift_StillSuspends` ×3, `ReleaseAll_EndsTheSuspension`, `Toggle_TurnsTheMagnetOffAndOn`, `Toggle_ThenCloseAndOpenTheTool_…`, `Toggle_WithNoToolOpen_DoesNothing`; `RoadMagnetControlsDataTests` ×5; `ControlsDataTests.BaseData_Controls_PassTheBindingValidator` sigue verde): mientras se mantiene Alt («suspender imán») no hay enganche; la acción «alternar imán» lo apaga y lo enciende (alternativa a mantener, regla 2c), y al cerrar y abrir la herramienta vuelve activado. `controls.jsonc` añade a `inputs` las teclas Alt, el contexto de Trazar (nivel 4) en el perfil `roads_draw` y las dos acciones con la asignación de `interfaz/camara-y-controles`, regla 19 (I: alternar imán; Alt mantenida: suspender; Alt es un estado, no un modificador, regla 15 de esa especificación, línea 161).
- [ ] CA-H045-4 (**pendiente de captura**: sesión sin ventana; ver «Captura pendiente» en Evidencias) (captura, la revisa el usuario): con un camino del plano ya puesto, el cursor cerca de su extremo (prolongar), de un nodo intermedio (unión a nodo), a mitad de tramo (T) y enganchado a un punto cuyo tramo nuevo cruza otro camino (X); y con Alt pulsado (sin anillo). Semilla anotada. Decisión del usuario (2026-12-21): el aviso solo sale con el cursor enganchado; los cruces que crea el trazo sin enganche los muestra el fantasma (046).

**Qué debe mirar el usuario en la captura**: que el anillo se ve sin tapar el camino, del tamaño en que de verdad engancha; que el icono y el texto dicen qué pasará antes de hacer clic; que con Alt el cursor deja de pegarse; y que se distingue sin color (forma del icono y texto).

## Archivos
Producción: 5 (la ficha preveía 4; se añade la lógica sin Godot en Presentation, como pedía el prompt), recontados contra `main` (`git diff --stat main...HEAD`).
- src/Presentation/Tools/RoadMagnetCursor.cs (nuevo: `RoadMagnetCursor` decide cuándo pedir el punto, el estado del imán y el anillo; `RoadMagnetNetworkTap`, la red de la última publicación; `ProjectedMagnetScreen`, la pantalla del imán en metros)
- src/Game/Tools/MagnetMarker.cs (nuevo: anillo e icono con texto)
- src/Game/Tools/RoadToolNode.cs (crea el imán y se lo pasa a `RoadToolInput`; cursor por fotograma, Alt y la acción de alternar)
- data/game/controls/controls.jsonc (teclas, contexto de Trazar y acciones)
- src/Game/Valley/ValleyView.cs (pasa la red publicada y los parámetros de la 042 a la herramienta; permiso P-S, D128)

## Dependencias
- Depende de: 040, 043 y 044 (con la 040 comparte `RoadToolNode.cs`, `ValleyView.cs` y la `RoadToolSetup` que lleva las reglas: va después). La 042 llega por la 043. En serie por `ValleyView.cs` con render 020, 023b, 023c y 026 y con 018b-1b.
- Desbloquea: 046.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura; la lógica es de la 043 y la 044.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial** (commit `test(herramientas-de-trazado-045)`, firmas que compilan y devuelven valores inertes):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadMagnetCursorTests|FullyQualifiedName~RoadMagnetControlsDataTests" -m:1`
```
Con error RoadMagnetCursorTests.Frame_CursorNearTheEndOfAStroke_ShowsTheRingAtTheEndAndAnnouncesExtend: Assert.True() Failure Expected: True Actual: False
Con error RoadMagnetCursorTests.Frame_NothingMoved_DoesNotAskAgain: Assert.Equal() Failure Expected: 1 Actual: 0
Con error RoadMagnetCursorTests.RingRadius_IsTheReachOfTheMagnetAtThePoint(0,25, 3): Assert.Equal() Failure Expected: 3 Actual: 0
Con error RoadMagnetCursorTests.SuspendHeld_NothingEngages_AndReleasedItEngagesAgain: Assert.True() Failure
Con error RoadMagnetCursorTests.Toggle_TurnsTheMagnetOffAndOn: Assert.False() Failure Expected: False Actual: True
Con error RoadMagnetCursorTests.Frame_TooFarToJoin_AnnouncesComeCloserWithoutARing: Assert.IsType() Failure: Value is null
Con error RoadMagnetControlsDataTests.BaseData_AltHeld_SuspendsTheMagnetInTrazar(AltLeft): Assert.Contains() Failure: Item not found in set
Con error RoadMagnetControlsDataTests.BaseData_KeyI_TogglesTheMagnetInTrazar: Assert.True() Failure
Con error! - Con error: 17, Superado: 8, Total: 25
```
Los 8 que pasan con las firmas inertes son los de guarda (sin punto, sin herramienta, sin nada al alcance, liberar teclas, sin reservar memoria): fallarán si la implementación muestra o reserva de más.

Segundo rojo (la red publicada para el imán, `RoadMagnetNetworkTap`): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadMagnetNetworkTapTests" -m:1`
```
Con error RoadMagnetNetworkTapTests.TakenPublication_GivesItsNetwork_AlsoAfterItIsReleased: Assert.Same() Failure: Values are not the same instance Expected: PublishedRoadNetwork { ... } Actual: null
Con error! - Con error: 1, Superado: 2, Total: 3
```

Tercer rojo (la pantalla del imán en metros, `ProjectedMagnetScreen`, para que `Game` no nombre `Mm2`: lo exige `Game_NamesNoWorkingStateOfTheSimulation`): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ProjectedMagnetScreenTests" -m:1`
```
Con error ProjectedMagnetScreenTests.PixelsFromCursor_BehindTheCamera_IsNull: Assert.Null() Failure: Value of type 'Nullable<double>' has a value Actual: 0
Con error ProjectedMagnetScreenTests.PixelsFromCursor_WithAHeight_ProjectsThePointAtThatHeight: Assert.Equal() Failure Expected: <13. 2,5. 14> Actual: <0. 0. 0>
Con error ProjectedMagnetScreenTests.PixelsFromCursor_WithoutAHeight_ProjectsThePointOnTheTerrain: Expected: <13. 7. 14> Actual: <0. 0. 0>
Con error ProjectedMagnetScreenTests.MetresPerPixel_AtTheCursorAndAtAPoint_AreMeasuredWhereTheyAre: Expected: 27 Actual: 0
```

**Captura pendiente** (CA-H045-4; sesión sin ventana: no se ha tomado ninguna, no se da por hecha). Para reproducirla:
1. Lanzar el juego desde `src/Game` con `-- --seed development` (la semilla por defecto, `HostedGame.DevelopmentSeed`) y esperar a que el valle esté generado.
2. C (herramienta de caminos; abre Trazar). Colocar un trazo del plano de tres puntos en llano (clic, clic, clic, Intro) y un segundo trazo que pase a unos 20 m del primero.
3. Con la vista media, capturar con el cursor: (a) a menos de 1 m del extremo del primer trazo (anuncio «prolongar camino», icono flecha); (b) sobre su punto intermedio (unión a nodo «2 → 3 ramas», icono estrella); (c) a mitad de un tramo (unión en T, icono T); (d) con un trazo en curso empezado en el otro lado del segundo trazo y el cursor enganchado al primero, de modo que el tramo nuevo cruce el segundo (cruce en X, icono X); (e) como (a) con Alt mantenido (sin anillo ni anuncio); (f) como (a) tras pulsar I (sin anillo), y otra vez I (vuelve).
4. Repetir (a) acercando y alejando la vista: el anillo crece en metros con la distancia hasta 5 m y no baja de 2 m.

**Qué debe mirar el usuario**: lo de arriba de la ficha; además, que el texto y el icono no se pisan y se leen a la distancia normal, y que el anillo se dibuja por encima del plano sin taparlo (es una banda, no un disco).

**Decisiones propias** (`[PREGUNTA: aplicada la recomendada]` cada una; `/story-done` pregunta si se quedan):
- La lógica sin Godot va en un archivo nuevo de Presentation, `src/Presentation/Tools/RoadMagnetCursor.cs` (5 archivos de producción, no 4): `RoadMagnetCursor` (cuándo pedir el punto, estado del imán, anillo), `RoadMagnetNetworkTap` (la red de la última publicación: `CaptureBuilder` no la expone y no estaba reclamado) y `ProjectedMagnetScreen` (milímetros y décimas a metros, para que `Game` no nombre `TheGrass.Simulation.Geometry`: lo prohíbe `Game_NamesNoWorkingStateOfTheSimulation`).
- Se vuelve a pedir el punto cuando cambian el cursor, la posición o la dirección de la cámara, el alto de la vista o el campo de visión, la versión del plano, la red publicada (por referencia), el estado del imán o si Trazar está activo. Sin cambios no se pide nada y no se reserva memoria (test).
- Con «acércate para unir» (044, `MustComeCloser`) se muestra el anuncio sin anillo: no hay punto de enganche, y el anuncio es lo que dice qué pasa.
- Con el cursor sobre un control de la interfaz o fuera de la ventana no hay punto bajo el cursor (regla 11): ni anillo ni anuncio.
- Alt izquierda y derecha suspenden; el contexto se llama `draw` (nivel 4, como en `BindingValidatorTests`); las acciones, `magnet_toggle` y `magnet_suspend`. Un campo de texto con el teclado se queda las pulsaciones (regla 15); las sueltas pasan siempre; perder el foco suelta Alt.
- Anillo: banda del 8 % de su radio, 48 lados, 0,12 m sobre el suelo (por encima del plano, 0,08 m) y prioridad de dibujo sobre él; sin sombreado ni niebla (ADR-0017 D9). Icono: líneas de 1,6 m mirando a la cámara, una forma por tipo de unión (T, X, estrella, flecha, círculo, círculo tachado, lupa); texto con el mismo `Label3D` que el plano. Valores técnicos del greybox, como los de `PlanDrawing`.
- El anuncio usa el ancho del camino de tierra (`Types[0].MinWidthMm`), el mismo con el que la 040 dibuja el plano.

**Verde final** (2026-12-21, tras el último commit de código `efe0dc2e`):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2182 superadas, Simulation 9015 superadas, 0 con error.
- Lentas de lo tocado (cambió `data/`): `dotnet test tests/Simulation.Tests --filter "Category=Slow&(FullyQualifiedName~Content|FullyQualifiedName~Session|FullyQualifiedName~SimCli)" -m:1`: 438 superadas, 0 con error.
- `dotnet build src/Game/TheGrass.Game.csproj`: 0 advertencias; `dotnet format --verify-no-changes` de Game y Presentation sin cambios; `tools/comprobar-premisas.ps1` sin hallazgos.
- SimCli Release `--seed 1 --days 1`: `hash day=1 time=12:00 step=360 total=b8dd4e089ab7259d` (sin cambios; `controls.jsonc` es dato de presentación, fuera del hash).

**Arreglos de la revisión previa** (`previa-r579-045.md`, m2, m3 y m4; m1 descartado por el revisor):
- Fallo inicial (commit `36d54e4e`, la pose ya lleva alto y campo de visión pero compara solo posición y dirección): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadMagnetCursorTests" -m:1`
```
Con error RoadMagnetCursorTests.Frame_ViewHeightOrFieldOfViewChanged_AsksAgain: Assert.Equal() Failure: Values differ Expected: 3 Actual: 1
Con error RoadMagnetCursorTests.SuspendHeld_WithCtrlOrShift_StillSuspends(key: "AltLeft", modifiers: Ctrl): Assert.False() Failure Expected: False Actual: True
Con error RoadMagnetCursorTests.SuspendHeld_WithCtrlOrShift_StillSuspends(key: "AltLeft", modifiers: Shift): Assert.False() Failure Expected: False Actual: True
Con error RoadMagnetCursorTests.SuspendHeld_WithCtrlOrShift_StillSuspends(key: "AltRight", modifiers: Ctrl): Assert.False() Failure Expected: False Actual: True
Con error! - Con error: 4, Superado: 20, Total: 24
```
- m2 (`56531135`): `MagnetCameraPose` lleva `ViewHeightPx` y `FieldOfViewDeg`; `RoadToolNode` pasa `GetVisibleRect().Size.Y` y `Camera3D.Fov`.
- m3 (`bc4bc402` test, `6118cb63` arreglo): la tecla mantenida se guarda sin modificadores; la alternancia con I sigue con modificadores exactos. La asignación de prueba añade Alt derecha, como `controls.jsonc` (sin ella el caso AltRight fallaría también tras el arreglo).
- m4 (`2dba6a57`): el comentario de `controls.jsonc` y esta ficha citan la regla 15.
- Verde final (2026-12-21, tras `2dba6a57`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2186, Simulation 9015, 0 con error. `dotnet build src/Game/TheGrass.Game.csproj`: 0 advertencias. SimCli Release `--seed 1 --days 1`: `total=b8dd4e089ab7259d`. El cambio de `data/` es solo un comentario: no se repiten las lentas.

## Revisión de código
Autorrevisión de la propia sesión (`/revisar-codigo` en dos pasos: filtro sin modelo arriba, luego lectura del diff `main...sesion/r579-045`). La revisión independiente previa a integrar la reparte la principal.
- Arquitectura: la lógica (cuándo pedir el punto, estado del imán, anillo, conversión a metros, red publicada) está en `Presentation` con tests; `Game` solo proyecta con la cámara y pinta. `Game` no nombra `TheGrass.Simulation.Geometry` (test de arquitectura en verde). Sin valores de diseño en el código: los del imán salen de `drawing.jsonc` y `limits.jsonc` por `ValleyView`; los del dibujo son técnicos del greybox, comentados.
- Textos: solo claves `tools.snap.*` y `tools.reason.*` de la 044; `NoLiteralsInCodeTests` en verde.
- Entrada: las dos acciones se resuelven con el perfil activo y `ActionResolver`; Alt es una entrada, no un modificador (regla 15); el validador de asignaciones de la base sigue limpio.
- **menor m1 (pendiente, fuera del alcance)**: `RoadMagnet.Resolve` (043) y `MagnetAnnouncement.Of` (044) reservan memoria (LINQ, listas) en cada llamada. La 045 solo los llama en los fotogramas en que algo cambió (con todo quieto no reserva nada, test), pero mientras el cursor o la cámara se mueven se reserva en cada fotograma. Propuesta: historia de la 043/044 sin reservas (`src/Presentation/Tools/RoadMagnet.cs`, `src/Presentation/Tools/MagnetAnnouncement.cs`), con un test de memoria como `Frame_NothingMoved_ReservesNoMemory`.
- **menor m2 (arreglado, `56531135`)**: la pose de la cámara que compara `Frame` es posición y dirección; un cambio de tamaño de la ventana o del campo de visión sin mover la cámara no vuelve a pedir el punto hasta que se mueve el cursor (el anillo queda con el radio anterior un instante). Arreglo propuesto: añadir el alto de la vista y el campo de visión a `MagnetCameraPose`.
- Sin defectos serios ni medios encontrados. Veredicto propio: APROBADA con dos menores anotados.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
