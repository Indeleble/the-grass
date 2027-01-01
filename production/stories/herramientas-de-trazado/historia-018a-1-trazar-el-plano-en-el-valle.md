# Historia 018a-1: Trazar el plano de un camino en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-018a-1
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: parte 1 de 2 de la [018a](historia-018a-dibujar-el-plano-de-un-camino.md) (D114).
**Permiso**: `src/Game/Tools/` concedido (D115); `src/Game/Valley/` (P-S) concedido el 2026-12-17 (D128).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 1 y 11 (punto resuelto; colocar punto); Requisitos visuales («plano»)
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0017 (aprobado): la vista previa se dibuja sobre el terreno; el punto bajo el cursor sale de `TerrainPicker` (render 010).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0017 2026-12-07
**Ensamblado**: Game · **APIs de Godot**: `Node3D`, `ImmediateMesh` o `MeshInstance3D`

## Criterios de aceptación
- [ ] CA-H018a-1: con la herramienta de caminos en Trazar, el clic coloca un punto en el punto resuelto del terreno (`TerrainPicker`); sin punto bajo el cursor no coloca nada. Doble clic o Intro termina el trazo. Sin herramienta de caminos activa, nada de esto actúa.
- [ ] CA-H018a-2: el plano se dibuja sobre el terreno como franja greybox del ancho del camino, apoyada en la cota del suelo.
- [ ] CA-H018a1-3: captura revisada por el usuario: un trazo de tres puntos sobre una ladera, con la semilla anotada.

## Notas de implementación
- El nodo recibe el modelo (`ToolPlan`) y lo dibuja; no monta capturas, no pinta validez (018a-2) ni envía órdenes (018b-2).
- `ToolSelectorBar` instancia el nodo; `ValleyView` le pasa el nodo 3D, la cámara y la réplica. Ninguna regla en `ValleyView`.

## Archivos
Producción: 4, recontados contra `main` el 2026-12-17 con `ValleyView`.
- src/Game/Tools/RoadToolNode.cs (nuevo: entrada → herramienta y plano)
- src/Game/Tools/PlanDrawing.cs (nuevo: franja del plano)
- src/Game/Valley/ValleyView.cs (de render 019a: crea el nodo y le pasa cámara, selector, plan y relieve)
- src/Presentation/Tools/RoadToolInput.cs (nuevo, con test xUnit: qué hace el clic, el doble clic e Intro)

**Desviación al implementar**: `ToolSelectorBar` no se toca. El nodo es un `Node3D` y la barra vive en un `CanvasLayer`; lo instancia `ValleyView`, que ya crea la barra. La lógica comprobable sin Godot salió a `RoadToolInput` (Presentation), que cambia un archivo por otro: 4 de producción.

## Fuera de alcance
Validez a la vista (018a-2); consulta real (018b-1); confirmar (018b-2); fantasma con imán; dibujar los caminos construidos (render 022 y 023).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md).

**Fallo inicial** (lo comprobable sin Godot, CA-H018a-1; commit `test(herramientas-018a-1)` `cf6059ef` antes del `feat`): con `RoadToolInput` sin cuerpo, `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadToolInputTests"`: 3 de 5 en rojo por `Assert.True() Failure` (clic e Intro) y `Assert.Equal() Failure: Expected: Planned, Actual: Empty` (doble clic). Un test propio estaba mal (un trazo necesita 2 puntos): se corrigió el test, no el código.

**Verde final**: `RoadToolInputTests` 5/5; batería rápida `Category!=Slow`: Presentation 1805/1805; Simulation 8614 con 1 fallo (`ArchitectureTests.Game_NamesNoWorkingStateOfTheSimulation`: `PlanDrawing` nombraba `Simulation.Geometry`), corregido en `fix(herramientas-018a-1)` y `ArchitectureTests` 42/42. Build sin warnings, `dotnet format --verify-no-changes` limpio, `tools/comprobar-premisas.ps1` sin hallazgos. Sin claves de idioma nuevas: no hay texto visible nuevo (no se pasaron las lentas de `Content`/`Session`). El juego arrancó con Godot sin errores en la consola (semilla `development`).

**Captura CA-H018a1-3 PENDIENTE** (no se da por hecha): el puente del MCP no enlazó desde el worktree en 3 intentos de `run_project attach:true` (Godot lanzado en paralelo y con 1 y 4 s de retraso; «Bridge did not respond», como en r317). Sin él no se pueden simular clics. Para tomarla: desde la raíz de un worktree con el MCP funcionando, elegir caminos (tecla C), tres clics en una ladera (semilla `development`), captura a 1280×720 en `production/informes/capturas/2026-12-19-018a-1-*`.

**Qué debe mirar el usuario en la captura**: que la franja se apoya en la ladera sin atravesarla ni flotar (sube 8 cm sobre el suelo), que el ancho es el del camino de tierra, que los clics sobre la barra no colocan puntos y que doble clic o Intro terminan el trazo (el siguiente clic empieza otro).

## Revisión de código
Una pasada (2026-12-19, misma sesión, sin subagentes, tras el filtro sin modelo: premisas sin hallazgos y batería rápida verde). **Aprobada con menores; la historia sigue `Implementada` hasta la captura.**
- Arquitectura: `RoadToolInput` (Presentation, probado con xUnit) decide qué hace cada entrada; `RoadToolNode` solo reenvía clic y Intro y proyecta el rayo con la cámara del motor hacia `TerrainPicker`; `PlanDrawing` solo dibuja. Ninguna regla en `ValleyView`. El test de arquitectura cazó que `PlanDrawing` nombraba `Simulation.Geometry`; corregido.
- Rendimiento: el plano se reconstruye solo cuando cambia `ToolPlan.Version`, no por fotograma; los buffers de puntos se reutilizan. `_UnhandledInput`: el clic sobre la barra no llega al nodo.
- Datos: el ancho sale de `data/` (primer tipo de camino, como `RoadPlanController`). Valores técnicos justificados con comentario: 8 cm de elevación sobre el suelo y color de la franja (greybox).
- Menor 1: el plano se redibuja por la versión del plano, no por cambios del relieve; si se terraforma bajo un plano pendiente, la franja no sigue el suelo hasta el siguiente cambio del plano.
- Menor 2: la franja se ve con cualquier herramienta mientras el plano tenga contenido (un plano pendiente se queda a la vista); es lo esperado de «pendiente», a confirmar con el usuario en la captura.
- Menor 3: `TerrainPicker` no ve el agua (la cámara sí): un clic sobre un lago pone el punto en el fondo.
- Menor 4: Intro con un botón con el foco puede activarlo además de terminar el trazo; no se ha podido probar sin el MCP.
- Menor 5: el nodo gráfico no tiene tests (necesita Godot); la verificación es la captura, pendiente.

## Dependencias
- Depende de: 017b y [render 019b-3](../render-del-terreno-y-camara/historia-019b-3-camara-en-pantalla.md); 011 (hecha); render 010, 016 y 018; **A1/A2 hechas** (arreglos de la réplica de región: [028](historia-028-region-de-la-replica-no-pierde-trozos-de-version-vieja.md), [029](historia-029-la-replica-olvida-lo-que-el-publicador-olvido.md), [030](historia-030-tope-de-la-columna-y-margen-de-la-region-en-datos.md) y [031](historia-031-topes-de-la-captura-y-build-sin-excepciones.md); revisión r294).
- En serie por `ValleyView.cs` con 017a, 018b-1 y render 019c, 020, 023b, 023c, 026 y 028b-2.
- Desbloquea: 018a-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
