# Historia 019b-3: La cámara en pantalla

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: sesion/r273-render-019b-3
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18 (implementada)

## Contexto
Parte 3 de 4 de la [019b](historia-019b-camara-en-el-valle.md): la cámara fija de la 019a pasa a ser la de órbita de `Presentation`, movida con los controles. Solo nodos y escena: la lógica es de la [019b-2](historia-019b-2-conversion-de-datos-y-controlador-de-camara.md).

**Condición previa: permiso P-S para `src/Game/Valley/`, concedido el 2026-12-17 (D128)**; es el de la 019a. Con esta hecha quedan libres de la 019b la 019c, la 020, la 026 de render y la 026 de herramientas (cada una con sus demás dependencias).

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 1–7 y requisitos visuales
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): el recorrido a mano de los controles (CA-46b es de la 020)
**Requisitos**: TR-render-001, TR-render-002
**ADR**: ADR-0011 (aprobado); ADR-0017 (aprobado), D6; ADR-0029 (aprobado), D1
**Resumen del ADR**: la lógica de cámara está en `Presentation`; `Game` copia la cámara efectiva y su recorte a `Camera3D`.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: `Camera3D` (`near`, `far`), `Control.MouseFilter`, `GodotInputAdapter` (eventos)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la cámara de Godot copia la de `Presentation`.
- Prohibido: lógica de cámara en `Game`; reservar memoria por fotograma en `_Process`; nombrar tipos de Terrain3D fuera del adaptador.
- Límite: 60 fps a 1080p en el equipo de desarrollo (se mide en la 019c).

## Criterios de aceptación
(copiados de la 019b original, menos CA-H019b-5, que pasa a la 019b-4)
- [x] CA-H019b-1: al aparecer el terreno, la vista es la del punto de inicio de `data/game/camera/` (captura: `2026-12-18-render-019b-3-01-vista-inicial.png`).
- [x] CA-H019b-2: con entrada simulada (godot-mcp-runtime): W, arrastre derecho, Q, R, arrastre central y rueda cambian cada uno el valor de cámara que le toca (lectura antes y después, anotada en el informe). Cubre la comprobación visual que la 018 dejó aplazada a la 019.
- [x] CA-H019b-3: mientras se orbita se ve la marca del pivote (captura), y al soltar deja de verse.
- [x] CA-H019b-4: ningún nodo de la escena se queda los clics ni la rueda: los controles de CA-H019b-2 actúan con el puntero sobre el terreno en el centro y en las cuatro esquinas de la ventana (punto 4 de la revisión de la 018, `MouseFilter.Ignore`).
- [x] CA-H019b-6: la altura bajo la cámara y el pivote salen de `TerrainHeightSampler` sobre la réplica de la 019a: acercándose a una ladera, la cámara no atraviesa el terreno dibujado (captura).
- [x] CA-H019b-7: capturas en `production/informes/capturas/` revisadas por el usuario.

## Notas de implementación
- `CameraNode` (hijo de la escena) crea el `CameraController` de la 019b-2 cuando `ValleyView` le da el `TerrainHeightSampler`, el `TerrainHeightLayout` y el contenido de `HostedGame`; se suscribe a los eventos de `GodotInputAdapter` (nodo de la escena); en `_Process` llama a `Tick` y copia `Effective`, el recorte y `Fov` a `Camera3D` sin asignar memoria. `PivotMarker` dibuja la marca en `OrbitPoint`.
- El agua es `WaterCeilingMirror` sin publicar hasta la render 026. `[PREGUNTA: aplicada la recomendada: sin agua la cámara solo respeta el suelo; la 026 de render conecta la publicación]`
- El encuadre inicial de la 019a (`FrameTheValley`, `PlaceCameraSettings`) se sustituye por el estado inicial de `CameraRig.NewGame` / el punto de inicio de `data/game/camera/`; observación 1 de la revisión de la 019a (`_ground!`, `_game!`): se ordena aquí.
- Todos los nodos de la escena que no sean interfaz llevan `MouseFilter.Ignore`.

## Fuera de alcance
- Recorte vertical del relieve (019b-4), medidas de p99 y fps (019c), colores, faldón, niebla, agua, caminos, plantas, interfaz, acciones globales (herramientas 026).

## Archivos
- src/Game/Valley/CameraNode.cs (nuevo; script de la `Camera3D` de la escena)
- src/Game/Valley/PivotMarker.cs (nuevo)
- src/Game/Valley/ValleyView.cs (de 019a: sin `FrameTheValley`, `PlaceCameraSettings`, `_ground!` ni `_game!`; llama a `CameraNode.Attach`)
- src/Game/Valley/Valley.tscn (de 019a: script en `Camera`, nodos `PivotMarker` e `Input`)
- src/Game/Valley/CameraController.cs (de 019b-2: `overInterface` opcional en `ButtonChanged`, `Projection`, `FieldOfViewDeg`, `ViewHeightPx`)

5 archivos de producción (el quinto, `CameraController.cs`, lo pedía la sugerencia 1 de la revisión de la 019b-2) y 1 de test (`CameraControllerTests`).
**Hash**: no toca simulación; el del día 1 12:00 no cambia. Sin soak.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: presentación pura: capturas con godot-mcp-runtime y revisión del usuario (excepción TDD de CLAUDE.md).
**Fallo inicial** (solo lo que se puede probar sin Godot; commit `test(render-019b-3)`, firmas que compilan): `dotnet test tests/Presentation.Tests --filter FullyQualifiedName~CameraControllerTests`, `RightDrag_StartedOverTheInterface_IsNotOfTheCamera`: `Assert.Equal() Failure: Values differ. Expected: CameraState { PivotX = 2000, PivotZ = 2000, … } Actual: { PivotX = 2016,229…, PivotZ = 2011,59… }`. El resto es presentación pura (capturas).
**Verde final**: `Presentation.Tests` rápidas 1615/1615; `ArchitectureTests` en verde; `dotnet build` 0 warnings; `dotnet format TheGrass.sln --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos.

**Verificación en Godot** (proyecto `src/Game` de este worktree, 1280×720, semilla `development`, Godot lanzado con `--path` y enganchado al MCP en modo `attach`; `run_project` y `run_script` del MCP piden una confirmación que este cliente no muestra). Valor leído = `Camera:position` / `rotation_degrees`, antes → después:
- CA-1, vista inicial: posición (2000; 114,28; 2106,07), rotación X −45,0°, FOV 50: pivote en el centro del mapa a 150 m, cabeceo 45°, guiñada 0 (los valores de `data/game/camera/`).
- W (0,7 s): Z 2106,07 → 2078,24 (hacia el norte).
- Arrastre derecho (−140, −40 px): X 2000 → 2028,69; Z 2078,24 → 2089,83 (el suelo sigue al puntero).
- Q (0,5 s): guiñada 0° → 46,09°. R (0,5 s): cabeceo −44,99° → −69,50°.
- Arrastre central (+120 px en X): guiñada 46,07° → 16,09°; `PivotMarker.Visible` false → true (posición (2028,7; 3,7; 1983,8), escala 4,66); al soltar vuelve a false.
- Rueda: no hay acción de rueda en `simulate_input`; se probó con una sonda temporal (F9/F10 → `Godot.Input.ParseInputEvent` de un `InputEventMouseButton` de rueda, que recorre el camino real viewport → `GodotInputAdapter` → `CameraNode`), no commiteada: rueda arriba (2000; 114,28; 2106,07) → (1962,06; 93,26; 2084,33) → (1931,71; 76,45; 2066,95); rueda abajo → (1962,06; 93,26; 2084,33). Acerca hacia el cursor y vuelve.
- CA-4: arrastre derecho desde (4,4), (1275,4), (4,715), (1275,715) y desde el centro: cada uno movió el pivote (Z/X cambian en cada arrastre).
- Teclas `=` (zoom) ×9 con toques sueltos: un paso por toque (la altura de la cámara baja en pasos regulares: 58,1 → 47,2 → 38,5 → 31,6 → 26,0 → 21,5 → 18,0 → 15,1 → 12,9 → 11,0 m); sin repetición.
- CA-6: cabeceo bajo (F) y zoom cercano, avanzando 11 s con W hacia la ladera norte: Y 11,03 → 15,67 mientras Z 1983 → 1880; la cámara sube con el suelo y la captura no muestra el terreno cortado.
- Cierre: cada ejecución terminó con la ventana cerrada (`CloseMainWindow`), `session: released` en el log y 0 procesos Godot vivos.

**Capturas** (`production/informes/capturas/`, abiertas y descritas; revisión del usuario pendiente):
1. `2026-12-18-render-019b-3-01-vista-inicial.png`: el terreno gris del valle llena la imagen, con la franja clara de un cauce y una arista de ribera; es la vista de 150 m a 45°, desde el centro.
2. `…-02-orbita-con-marca.png`: mismo suelo tras Q/R y con el botón central apretado; un anillo amarillo pequeño (~24 px de radio) marca el pivote de la órbita.
3. `…-03-orbita-soltada-sin-marca.png`: al soltar, el anillo ha desaparecido; solo el suelo.
4. `…-04-ladera-cerca-inicio.png` y `…-05-ladera-cerca-tras-subir.png`: vista casi a ras (cabeceo ~21°, cielo azul arriba y horizonte) de una ribera que sube; en la segunda la cámara está más arriba y la ribera dibuja una curva, sin recortes del terreno.

**Decisiones**: el punto de inicio de `data/game/camera/` no trae X/Z (solo distancia, cabeceo y guiñada): la cámara nace en el centro del mapa (`NewGame`) y `Attach` llama a `Rig.FlyTo(centro, reduceMotion: true)`; `PivotMarker` es un toro de radio constante en píxeles (24 px) con color y grosor técnicos en el propio archivo (los colores de interfaz tienen historia aparte); `CameraNode` es el script de la `Camera3D` existente; `overInterface` = `GuiGetHoveredControl() is not null` en `OnButtonPressed`; la repetición de tecla ya la descarta `GodotInputAdapter` (`!key.Echo`), así que no se reenvía. Sin agua: `WaterCeilingMirror` sin publicar (la render 026 lo conecta).
**Nota de entorno**: en un worktree nuevo hay que importar una vez (`Godot --headless --path src/Game --import --quit`) o `Terrain3D` no existe como clase y el valle no se dibuja.

## Revisión de código
Fecha: 2026-12-18 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: src/Game/Valley/{CameraNode,PivotMarker,ValleyView,CameraController}.cs, Valley.tscn
1. `CameraNode._Process` calcula `controller.Projection` dos veces por fotograma (copia y marca) — Consecuencia: unas cuantas operaciones de matriz de más, sin asignaciones — Propuesta: sin acción; si la 019c lo mide como coste, guardar la proyección una vez.
2. `CameraController.Projection`, `FieldOfViewDeg` y `ViewHeightPx` no tienen test propio — Consecuencia: el cálculo de la matriz solo se ve en pantalla — Propuesta: un test de `Projection.Position` sobre suelo plano en la próxima historia que toque el controlador.
3. `CameraNode.Attach` no es idempotente (una segunda llamada duplicaría las suscripciones) — Consecuencia: ninguna hoy (`ValleyView` la llama una vez) — Propuesta: sin acción.
Premisas limpias, `ArchitectureTests` en verde, TDD donde cabía (test `RightDrag_StartedOverTheInterface…` antes que el `feat`), sin lógica de cámara en `Game` (solo copia de `Effective`, recorte y FOV), sin asignaciones por fotograma en `_Process` (`TimeSpan`, `CameraProjection` y `Transform3D` son valores), sin números de diseño (los 24 px y el color del anillo son técnicos y llevan comentario), `_ground!`/`_game!` eliminados, todos los nodos de la escena son `Node`/`Node3D` (ninguno es `Control`: no hay clics que retener).

## Dependencias
- Depende de: [019b-2](historia-019b-2-conversion-de-datos-y-controlador-de-camara.md) (y por ella, de la 019b-1); [019a](historia-019a-valle-en-pantalla.md) Implementada e integrada.
- Ya disponibles: 006a, 006b, 011, 013, 014, 015a y 018.
- Comparte `ValleyView.cs` en serie con 019c, 028b-2, 020, 023b, 023c y 026.
- Desbloquea: [019c](historia-019c-presupuesto-de-fotograma-del-valle.md), 020, render 026, 028b-2, herramientas-de-trazado 018a-1 y 026 (cableado), y la [019b-4](historia-019b-4-recorte-vertical-del-relieve.md).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Capturas hechas; falta la revisión del usuario.)
- [x] /revisar-codigo aprobado (con sugerencias).

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo): capturas pendientes (016, 017, 027, 019a, 019b-3, 019b-4) aceptadas por el usuario; bateria 2026-12-18 PASS
