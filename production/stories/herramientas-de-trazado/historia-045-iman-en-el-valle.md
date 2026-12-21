# Historia 045: El imán en el valle: anillo del radio real, anuncio y Alt

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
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
- [ ] CA-H045-1: `RoadToolNode` crea el `RoadMagnet` de la 043 con la red publicada y los parámetros de la 042 (copiados de `DrawingToolParameters`, de `Content`, al registro de parámetros de `Presentation`) y se lo pasa a `RoadToolInput` (`RoadToolNode.cs:64`); con Trazar activo, cada fotograma en que el cursor o la cámara se mueven pide el punto resuelto (sin reservar memoria por fotograma); sin punto bajo el cursor no hay anillo ni anuncio.
- [ ] CA-H045-2: con ancla, un anillo marca el punto de enganche con el radio real del imán en el suelo (el menor de `snap_distance_px` convertido a metros en ese punto y `max_snap_distance_m`, y nunca menos de `min_node_spacing_m`, que engancha siempre: CA-H043-2); y junto a él, el icono y el texto del anuncio de la 044. Sin ancla, ni anillo ni anuncio.
- [ ] CA-H045-3: mientras se mantiene Alt («suspender imán») no hay enganche; la acción «alternar imán» lo apaga y lo enciende (alternativa a mantener, regla 2c), y al cerrar y abrir la herramienta vuelve activado. `controls.jsonc` añade a `inputs` las teclas Alt, el contexto de Trazar (nivel 4) en el perfil `roads_draw` y las dos acciones con la asignación de `interfaz/camara-y-controles`, regla 19 (I: alternar imán; Alt mantenida: suspender; Alt es un estado, no un modificador, regla 16 de esa especificación, línea 161).
- [ ] CA-H045-4 (captura, la revisa el usuario): con un camino del plano ya puesto, el cursor cerca de su extremo (prolongar), de un nodo intermedio (unión a nodo), a mitad de tramo (T) y enganchado a un punto cuyo tramo nuevo cruza otro camino (X); y con Alt pulsado (sin anillo). Semilla anotada. Decisión del usuario (2026-12-21): el aviso solo sale con el cursor enganchado; los cruces que crea el trazo sin enganche los muestra el fantasma (046).

**Qué debe mirar el usuario en la captura**: que el anillo se ve sin tapar el camino, del tamaño en que de verdad engancha; que el icono y el texto dicen qué pasará antes de hacer clic; que con Alt el cursor deja de pegarse; y que se distingue sin color (forma del icono y texto).

## Archivos
Producción: 4, recontados contra `a79dbf7d`.
- src/Game/Tools/MagnetMarker.cs (nuevo: anillo e icono con texto)
- src/Game/Tools/RoadToolNode.cs (crea el imán y se lo pasa a `RoadToolInput`; cursor por fotograma, Alt y la acción de alternar)
- data/game/controls/controls.jsonc (teclas, contexto de Trazar y acciones)
- src/Game/Valley/ValleyView.cs (pasa la red publicada y los parámetros de la 042 a la herramienta; permiso P-S, D128)

## Dependencias
- Depende de: 040, 043 y 044 (con la 040 comparte `RoadToolNode.cs`, `ValleyView.cs` y la `RoadToolSetup` que lleva las reglas: va después). La 042 llega por la 043. En serie por `ValleyView.cs` con render 020, 023b, 023c y 026 y con 018b-1b.
- Desbloquea: 046.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura; la lógica es de la 043 y la 044.)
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
