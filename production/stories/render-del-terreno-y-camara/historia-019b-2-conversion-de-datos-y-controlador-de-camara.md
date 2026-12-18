# Historia 019b-2: Conversión de datos y controlador de la cámara

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-019b-2-conversion-de-datos-y-controlador-de-camara
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18 (partida de la 019b)

## Contexto
Parte 2 de 4 de la [019b](historia-019b-camara-en-el-valle.md). Todo lo que la cámara necesita para moverse y que **no es Godot**: convertir los datos a los tipos de `Presentation`, pasar de acciones a movimientos y unir `ActionResolver`, `GestureRecognizer`, `CameraGestures` y `CameraRig`. Se hace con TDD en `tests/Presentation.Tests`, enlazando los archivos de `Game` sin Godot (como ya se hace con `HostedGame.cs` y `Text/*`).

Comprobado contra el código el 2026-12-18:
- `Presentation.csproj` no referencia `Content`, así que la conversión la hace `Game`. Hoy solo existe en tests: `CameraDataTests.SettingsOf` (`CameraParameters` → `CameraSettings`, 26 campos) y `ControlsDataTests.CatalogueOf/BindingsOf` (`ControlsData` → `ActionCatalogue`/`InputBinding`; base de la tecla siempre `KeyBasis.Position`).
- Ningún código pasa de acciones (`pan_forward`, `pan_back`, `pan_left`, `pan_right`, `rotate_left`, `rotate_right`, `pitch_up`, `pitch_down`, `zoom_in`, `zoom_out`; `pan_drag`, `orbit` y `zoom_wheel` son gestos) a `CameraMoves` (`CameraState.cs:13`) ni a la rueda en pasos para `CameraRig.Update(moves, zoomSteps, elapsed)`.
- `ActionResolver` exige un `IActionConditions` y un conjunto de teclas de movimiento (`movementKeys`), y `GestureRecognizer` un `IGestureContext` y un `IRealTimeSource`: ninguno existe fuera de los tests.
- `CameraGestures` y `CameraConstraints` exigen un `IWaterSurfaceView`: ya existe `WaterCeilingMirror` (sin `Apply`, devuelve `null` en todas partes: sin agua hasta la render 026) y un `TerrainPicker(ground, layout, minGrazingAngleDeg)`.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 1–7 y 15
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador)
**Requisitos**: TR-render-001, TR-render-002
**ADR**: ADR-0011 (aprobado); ADR-0017 (aprobado), D6; ADR-0029 (aprobado), D1
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game (solo clases sin Godot)
**APIs de Godot**: ninguna (las clases se compilan también en `Presentation.Tests`)
**Reglas del manifiesto (esta capa)**: lógica de cámara en `Presentation`, no en `Game`; `Game` solo une y convierte. Sin memoria por fotograma en `Update`.

## Criterios de aceptación
- [ ] CA-H019b-9a: `CameraDataConversion` convierte `CameraParameters` en `CameraSettings` campo a campo (mismo resultado que `CameraDataTests.SettingsOf`; el test reflexiona sobre las propiedades para que un campo nuevo sin convertir falle).
- [ ] CA-H019b-9b: `ControlsDataConversion` convierte `ControlsData` en `ActionCatalogue`, `InputBinding[]` y `GestureSettings` (los umbrales de la 019b-1), y deduce las `movementKeys` de los enlaces del contexto de cámara con gesto `hold`. El catálogo convertido pasa `BindingValidator.Validate` sin fallos.
- [ ] CA-H019b-10a: con las teclas W/ArrowUp, S, A, D, Q, E, R y la pareja de inclinación mantenidas, `CameraActions` da los `CameraMoves` que tocan; dos teclas de la misma acción no suman (regla de `CameraMoves`); al soltar o perder el foco, `None`.
- [ ] CA-H019b-10b: `zoom_in`/`zoom_out` (pulsación) y `zoom_wheel` dan pasos de zoom con su signo; la rueda conserva la fracción.
- [ ] CA-H019b-10c: `CameraController` recibe pulsaciones, botones, movimiento del puntero, rueda y pérdida de foco, y en `Tick(elapsed)` actualiza el `CameraRig`: arrastre derecho (`pan_drag`) y central (`orbit`) llegan a `CameraGestures`; el botón izquierdo no es suyo. Con el puntero sobre el terreno, el centro y las cuatro esquinas dan el mismo resultado (lógica; el filtro del ratón de los nodos es de la 019b-3).
- [ ] CA-H019b-10d: `CameraController.OrbitPoint` es el de `CameraGestures` (`null` al soltar) y `Effective`/`Clip` salen del rig y de `CameraClipping.For` (lo que la 019b-3 copia a `Camera3D`).
- [ ] CA-H019b-10e: `CameraController` se crea con el `TerrainHeightSampler`, el `TerrainHeightLayout`, un `IWaterSurfaceView` y el tamaño del mapa (la 019b-3 le pasa los de la 019a; el agua es `WaterCeilingMirror` sin publicar).

## Notas de implementación
- Archivos de `Game` sin Godot, enlazados en `tests/Presentation.Tests/Presentation.Tests.csproj` con `Compile Include` (una línea por archivo; es fichero de tests, no cuenta). Comprobar que `ArchitectureTests` no objeta nada (no se nombra ningún tipo de Terrain3D).
- Ids de acción en código: son identificadores de comportamiento, no valores de diseño. Una acción de cámara que `data/` tenga y el mapa no conozca, o al revés, falla en un test (no se ignora en silencio).
- `IGestureContext.HasActiveTool` es `false` en el MVP (sin herramientas aún); `CanAct` busca un enlace del perfil con ese botón, gesto y modificadores cuya condición se cumple.
- Perfil: `no_tool` (`data/game/controls/controls.jsonc`). `[PREGUNTA: aplicada la recomendada: el controlador usa el perfil `no_tool` fijo; el cambio de perfil lo traerá la épica de herramientas]`
- Fuente de tiempo: `IRealTimeSource` se inyecta (doble en tests; `EngineRealTime` en la 019b-3).

## Fuera de alcance
- Nodos de Godot, escena, marca del pivote y cableado a `Camera3D` (019b-3), recorte vertical (019b-4), acciones globales (`pause_toggle`, velocidades: herramientas 026), agua dibujada (render 026).

## Archivos
- src/Game/Valley/CameraDataConversion.cs (nuevo)
- src/Game/Valley/ControlsDataConversion.cs (nuevo)
- src/Game/Valley/CameraActions.cs (nuevo)
- src/Game/Valley/CameraController.cs (nuevo)

4 archivos de producción, recontados contra el código el 2026-12-18. Tests (no cuentan): `tests/Presentation.Tests/Valley/*` y la línea de enlace en su `.csproj`. Si `CameraController` pasara de ~300 líneas, partirlo antes de seguir; no se abre un sexto archivo.
**Hash**: no toca simulación; el del día 1 12:00 no cambia. Sin soak.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests xUnit antes que la implementación (firmas que compilan; el **Fallo inicial** anota la aserción que falla).
**Fallo inicial** (commit del test, firmas que compilan con valores neutros): 35 de 48 en rojo por aserción, p. ej. `Assert.Equal() Expected: Forward, Actual: None` (`CameraActionsTests.Moves_HeldKey_GivesItsMove`), `Expected: GestureSettings { DragThresholdPx = 6, DoubleClickIntervalS = 0,35 }, Actual: { 0, 0 }` (`ControlsDataConversionTests`), `Assert.NotNull() Failure: Value of type 'Nullable<Vector3>' does not have a value` (`CameraControllerTests.MiddleDrag_…`), `Expected: CameraState { 2000, 2000, 150, 0, 45 }, Actual: { 0, 0, 0, 0, 0 }` (`EffectiveAndClip_…`).
**Verde final**: `Presentation.Tests` rápidas 1614/1614 (48 nuevas en `Valley/`); `ArchitectureTests` 42/42; `dotnet build TheGrass.sln` 0 warnings; `comprobar-premisas.ps1` sin hallazgos. `dotnet format --verify-no-changes` solo objeta `tests/Presentation.Tests/Hosting/HostedGameTests.cs` (orden de usings, anterior a esta rama, no tocado).

**Decisiones**: perfil fijo `no_tool` (constante en `CameraController`); `CameraWorld` agrupa suelo, rejilla, agua, tamaño del mapa y vista para no pasar de 4 parámetros; la cámara nace en el centro del mapa (la 019b-3 la lleva al punto de inicio con `Rig.FlyTo(..., reduceMotion: true)`); `KnownActions` incluye `stop_following` y `toggle_adaptive_rate` como acciones aún sin efecto, para que el test de coherencia con `data/` cubra todo el contexto de cámara.

## Revisión de código
Fecha: 2026-12-18 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: src/Game/Valley/{CameraDataConversion,ControlsDataConversion,CameraActions,CameraController}.cs
1. `CameraController.ButtonChanged` no pasa `overInterface` a `GestureRecognizer.Press` — Consecuencia: la 019b-3 no podría ignorar un clic sobre la interfaz sin tocar este archivo — Propuesta: la 019b-3 añade el parámetro opcional con su test (cableado de nodos).
2. `KeyChanged(down: true)` suma un paso de zoom por evento; los eventos de repetición de tecla del motor lo multiplicarían — Consecuencia: zoom por tecla acelerado al mantenerla — Propuesta: documentado en el comentario del método; la 019b-3 no reenvía los eco (`Echo`).
Premisas limpias, `ArchitectureTests` en verde, TDD con test antes (commit `test(render-019b-2)` anterior al `feat`), sin Godot ni números de diseño (los ids de acción son comportamiento), `CameraController` 118 líneas.

## Dependencias
- Depende de: [019b-1](historia-019b-1-umbrales-de-los-gestos-en-datos.md). Ya disponibles: 006a, 006b, 011, 013, 014, 015a, 018 y 019a (`TerrainHeightSampler`, `HostedGame.Content`).
- Desbloquea: [019b-3](historia-019b-3-camara-en-pantalla.md) y la parte sin Godot de herramientas 026 (que puede reutilizar `CameraActions`/`IActionConditions`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 019b-3)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo): capturas pendientes (016, 017, 027, 019a, 019b-3, 019b-4) aceptadas por el usuario; bateria 2026-12-18 PASS
