# Historia 029e: Solver de GPU: montaje en `Game` y hilo de render

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada (depende de la 029c)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-029e-solver-de-gpu-en-game
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisión D69 del usuario (2026-12-14): CA-HID029b-12 (antes CA-HID029-6) sale de la 029b a una historia propia posterior a la 029c. Análisis en «Bloqueos» de `historia-029b-solver-de-gpu-nucleo.md`.
**Condición previa: permiso del usuario** (`src/WaterGpu/`, el mismo de la 029; y `src/Game/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: criterios de validación de ADR-0001 (necesitan Godot con ventana); revisión previa `production/informes/revisiones/gpu-equivalencia-2026-12-13.md` (M1)
**Requisitos**: TR-agua-022
**ADR**: ADR-0001 — Método del agua (aprobado), D2, D13 y salvedad M1 (llamadas al `RenderingDevice` desde el hilo de render); ADR-0012 — Guardado y carga (aprobado), criterio 7
**Resumen del ADR**: el solver de GPU vive en el dispositivo principal de Godot; la simulación no lo llama desde su hilo; la partida lo recibe por el mismo puerto que la gemela.
**Versión del ADR**: ADR-0001 2026-11-29 (con sus notas); ADR-0012 2026-12-02
**Decisiones**: D69 y D71 del 2026-12-14 (D71: sin GPU capaz de calcular el agua, el juego arranca y avisa; en principio, pendiente del requisito mínimo); D42 (solver inválido hasta `Load`)
**Ensamblado**: Game, WaterGpu
**APIs de Godot**: `RenderingServer.CallOnRenderThread`, `RenderingDevice` (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Prohibido: llamar al solver de GPU desde el hilo de simulación.
- Límite: 4 ms de GPU por fotograma a 60 fps.

## Criterios de aceptación
- [ ] CA-HID029e-1 (antes CA-HID029b-12): `Game` inyecta el solver de GPU por `SessionPorts.WaterSolver`, sin otro montaje; la simulación no sabe qué solver tiene.
- [ ] CA-HID029e-2 (M1): todas las llamadas al `RenderingDevice` del solver se hacen desde el hilo de render, por un despachador de `WaterGpu`; ninguna desde el hilo de simulación. Un caso del arnés lo comprueba con el identificador del hilo en cada llamada.
- [ ] CA-HID029e-3 (D42): ante el solver inválido (029c, CA-HID029c-6), la partida hace lo que decida esta historia. `[PREGUNTA: recomendada: parar la simulación con un aviso y ofrecer recargar el último guardado]`
- [ ] CA-HID029e-4 (sin GPU de cómputo, D71): sin una GPU capaz de calcular el agua (por ejemplo, con el renderizador `gl_compatibility`), el juego arranca y avisa al jugador con el mensaje de `GpuWaterSolver`. `[PREGUNTA: pendiente del usuario: el requisito mínimo de GPU, y con qué solver sigue la partida tras el aviso (la gemela, o ninguna partida nueva). D71 dice «en principio»; ADR-0001 D2 decía negarse, y puede hacer falta una nota en el ADR]`
- [ ] CA-HID029e-5 (medida, sugerencia 4 de la revisión de la 029b): ms de GPU por fotograma con la partida en marcha a 1x y a la velocidad máxima, frente a los 4 ms.

## Notas de implementación
- Lo que anota la 029b: el despachador al hilo de render toca otra vez `WaterGpu`; los archivos de `Game` son `HostedGame.cs`, `SessionHost.cs` y el csproj (referencia a `WaterGpu`).
- Si se hace `Game` sin ventana (headless), no hay dispositivo de render: la gemela.

## Fuera de alcance
- Render del agua y núcleo de humedad (039).

## Archivos
- src/Game/HostedGame.cs
- src/Game/SessionHost.cs
- src/Game/TheGrass.Game.csproj
- src/WaterGpu/GpuRenderThread.cs (nuevo: despachador al hilo de render)
- src/WaterGpu/GpuWaterSolver.cs
- Test: tests/WaterGpu.Harness/GpuHarness.cs (casos nuevos)

## Casos de prueba
Casos del arnés: `render-thread`, `game-ports`, `invalid-in-game`, `no-compute-game`, `measure-frame`.

## Evidencias
**Tipo**: Integración · **Exigido**: el arnés con ventana, con su salida anotada, y captura de la partida con el agua de GPU.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia-029c-solver-de-gpu-lecturas.md (y por ella 029b, 029d, 029); montaje 018
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
