# Historia 039: Limpieza de la cámara: foco del ratón, línea de visión y «no_tool»

> **Épica**: render-del-terreno-y-camara · **Estado**: Hecha (2026-12-26) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores 3, 4 y 8 de `2026-12-19-render-hecho-revision-independiente.md` (r363), agrupados por su recomendación.
> **Especificación**: `interfaz/camara-y-controles` (aprobada), caso límite de la línea 413 · **ADR**: ADR-0017

## Criterios de aceptación
- [x] CA-H039-1 (3): `LoseFocus` y un evento nuevo de «ratón fuera de la ventana» ponen `_cursor = null` (`CameraController.cs:129-142`; `GodotInputAdapter.cs:78-92` atiende `NotificationWMMouseExit`); con `edge_scroll` activado la cámara deja de moverse al perder el foco. Test en `CameraControllerTests`, antes.
- [ ] ~~CA-H039-2 (4): `LineOfSight` (`:20`, `:45-54`) corta el recorrido en el borde del mapa (como `TerrainPicker.ClipToSide`) y deriva el paso de `CellSideMetres / 2` en vez de 1 m fijo; el resultado dentro del mapa es el mismo (test de equivalencia en varios ángulos) y el número de muestras baja fuera del borde.~~ **Movido a la 039b** (recuento de la r423: 7 archivos).
- [x] CA-H039-3 (8): el identificador `"no_tool"` vive en un solo sitio (`CameraNode.cs:20` y `CameraController.cs:18`), con un test o una constante compartida que los obligue a coincidir.

## Archivos
Producción (4): `CameraController.cs`, `GodotInputAdapter.cs`, `CameraNode.cs` y `ToolSelector.cs` (dueño de la constante `NoToolProfileId`); tests no cuentan.
Nota del reparto: el recuento de la r423 dio 7 archivos con CA-H039-2; la principal lo parte y `LineOfSight.cs` pasa a `historia-039b-linea-de-vision-en-el-borde-del-mapa.md`. Esta historia queda con CA-H039-1 y CA-H039-3.

## Fuera de alcance (ver r363)
5 (sombreador: medir antes de decidir); 6 y 10 → criterios de la 036; 7 → deuda; 9 descartado hasta que exista la carga en sesión.

## Dependencias
Depende de: 011, 012, 013, 018 (hechas). Después de la 038 si comparten `CameraNode.cs`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (pendiente del usuario: ver **Capturas** en Evidencias)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
- **Fallo inicial** (commits `d9c054fe` y `18f2ec31`, firmas que compilan: `PointerLeft` vacío y `ToolSelector.NoToolProfileId` público): `LoseFocus_WithTheCursorAtTheEdge_StopsTheEdgeScroll` y `PointerLeft_WithTheCursorAtTheEdge_StopsTheEdgeScroll` fallan con `Assert.Equal() Failure: Values differ · Expected: 2000 · Actual: 1925`; `TheNoToolProfileId_IsDeclaredOnlyOnce` con `Collections differ at index 0 · Expected: "ToolSelector.NoToolProfileId" · Actual: "CameraController.ProfileId"`.
- **Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"` tras el arreglo de revisión (`9bda09f7`): Simulation.Tests 8752/8752 y Presentation.Tests 1880/1881. El único fallo es `StepClockTests.Frame_RunningClock_AllocatesNothingOverSixHundredFrames(stepsPerFrame: 5)` (asignaciones medidas, ajeno a esta historia: tiempo, no cámara), que pasa en solitario (13/13) y se trata como intermitente bajo carga; `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos.
- **Capturas**: PENDIENTES de revisión del usuario (con `edge_scroll` activado: sacar el ratón de la ventana y cambiar de ventana con el cursor en el borde; la cámara no debe seguir desplazándose). Caso añadido: con la ventana sin foco, pasar el ratón por su borde (Windows entrega movimiento a ventanas sin foco; `PointerMoved` volvería a activar el borde, comportamiento que el CA no fija): anotar qué ocurre.
- Limitación: `CameraNode` no se compila en `Presentation.Tests` (usa Godot), así que su ausencia de literal se comprobó con `grep` sobre `src`; el test cubre `CameraController`, `ToolSelector` y los dobles.
- Arreglo en el commit funcional del CA-3: el test contaba su propia constante y `ValleyFixtures.Profile` como literales; pasaron a `static readonly`. Corregido tras la revisión previa (`9bda09f7`): el barrido ignora los tipos de `TheGrass.Presentation.Tests` y ambas constantes vuelven a `const`; mutación comprobada (un `const "no_tool"` en `CameraController` hace caer el test).

## Revisión de código
Autorrevisión (sin subagentes): 4 archivos de producción, sin números de diseño, sin asignaciones nuevas por fotograma; `LoseFocus` reutiliza `PointerLeft`. Hallazgos: ninguno. Falta la revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
