# Historia 045: Salir del juego con el agua de la GPU sin violación de acceso (TD-514, TD-515)

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Sesión**: r170-cierre (2026-12-15), rama `sesion/r170-cierre`
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-15

## Contexto
**Origen**: TD-514 y TD-515 (hallazgos de herramientas-de-trazado 007). Al salir con pasos en marcha, Godot terminaba con violación de acceso (0xC0000005) después de «session: released».
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Requisitos**: TR-agua-022
**ADR**: ADR-0001 — Método del agua (aprobado), salvedad M1 (el `RenderingDevice` solo se toca desde el hilo de render); ADR-0029 (aprobado) D1 y nota de D91 (el montaje del agua de la GPU en `Game`).
**Ensamblado**: WaterGpu y Game · **APIs de Godot**: `RenderingDevice.BufferGetDataAsync`, `RenderingServer.CallOnRenderThread`, `ForceSync`, `ForceDraw`

**Causa**: el motor debía llamadas a .NET al salir: las devoluciones de llamada de las lecturas asíncronas (`BufferGetDataAsync`) y el trabajo encolado con `CallOnRenderThread` por el hilo de la simulación. Godot apaga .NET antes de cerrar el servidor de render, y al cerrarlo hace esas llamadas: el proceso cae dentro del ejecutable de Godot (desplazamiento 0xdaa6fa en 4.7.2, igual en todos los fallos). No es un fallo del driver. En pausa no quedaba ninguna pendiente; por eso salía limpio. Comprobación previa: vaciar 10 fotogramas al salir dio 6 de 6 cierres limpios.

## Criterios de aceptación
- [x] CA-HID045-1: con lecturas en vuelo y trabajo encolado desde otro hilo, tras cerrar el hilo de render y liberar el agua, el puerto debe llamadas (`OwedCalls > 0`) y `SettleOwedCalls` las deja en 0 en como mucho 30 fotogramas; el trabajo encolado termina cancelado. Caso del arnés `owed-on-exit`.
- [x] CA-HID045-2: cerrado el hilo de render, una llamada desde otro hilo se rechaza en el acto (`OperationCanceledException`) y no deja nada en cola. Caso del arnés `closed-queues-nothing`.
- [x] CA-HID045-3 (TD-515): `HostedGame.Dispose` cierra el hilo de render con el ejecutor aún abierto. Test `HostedGameTests.Dispose_ClosesTheRenderThreadBeforeTheRunner`, sin motor.
- [x] CA-HID045-4: `SessionHost._ExitTree` vacía las llamadas debidas después de liberar el agua (también si se sale mientras se crea la partida) y, si quedan tras 30 fotogramas, lo avisa. Con ventana, a 50x, al menos 6 cierres sin violación de acceso. Evidencia con ventana, no test.

## Archivos
- src/WaterGpu/GpuRenderThread.cs (`Owed`; cerrado, no encola)
- src/WaterGpu/GpuWaterReadback.cs (`Owed`: lecturas pedidas sin devolución)
- src/WaterGpu/GpuWaterSolver.cs (`ReadsOwed`)
- src/WaterGpu/GpuWaterPort.cs (`OwedCalls`, `SettleOwedCalls`)
- src/Game/SessionHost.cs (vaciado al salir)
- tests/WaterGpu.Harness/ExitCases.cs (nuevo), tests/WaterGpu.Harness/GpuHarness.cs, tests/Presentation.Tests/Hosting/HostedGameTests.cs

5 archivos de `src`.

## Fuera de alcance
Un ejecutable sin cierre de .NET antes del servidor de render (es el orden de Godot). Avisar del cierre al jugador.

## Evidencias
**Exigido**: casos del arnés y test xUnit antes que la implementación; cierres con ventana antes y después.
- **Fallo inicial** (`60c634c0`): `--case owed-on-exit,closed-queues-nothing` → los dos FAIL por `NotImplementedException`, y el arnés salió con 139 (el mismo fallo al salir, por las lecturas pendientes). `Dispose_ClosesTheRenderThreadBeforeTheRunner` pasa desde el principio: el orden ya era correcto; TD-515 era falta de cobertura y el test queda de guarda.
- **Primer intento** (sin commit): `owed-on-exit` FAIL, «1 calls still owed, 1 on the render thread»: `ForceDraw` no ejecuta la cola de `CallOnRenderThread`; hace falta `ForceSync` en cada fotograma.
- **Verde final** (`5452be53`, `1b634cd3`): arnés `render-thread, game-ports, invalid-in-game, summary-equals-twin, summary-served, sheet, late-readback, save-gpu-load-cpu, owed-on-exit, closed-queues-nothing` en PASS, salida 0. Rápidas: Presentation 1388 y Simulation 7779 en verde (una primera pasada de Presentation dio 1 fallo intermitente bajo carga, sin identificar; tres repeticiones en verde). Lentas de `Hosting`: 5.
- **Con ventana**: Godot 4.7.2 con ventana (`Godot_v4.7.2-stable_mono_win64.exe`; el `_console.exe` devuelve 0 aunque el proceso caiga), escena temporal que reanuda a 50x al crearse la partida y sale a los 5 s (unos 140-180 pasos). Todo lo temporal está borrado.
  - Antes: 12 cierres por `SceneTree.Quit`, **4 con 0xC0000005** (8 limpios).
  - Después: 8 cierres por `SceneTree.Quit` y 6 por la petición de cierre de ventana: **14 de 14 limpios**, sin avisos en el registro.
- **Desviaciones**: ninguna sobre el alcance; la causa no es de `RenderThreadWaterSolver` ni del orden de liberación de recursos, sino de llamadas pendientes del motor.

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED (autorrevisión, tras arreglar el defecto 1) · Archivos: GpuRenderThread, GpuWaterReadback, GpuWaterSolver, GpuWaterPort, SessionHost
1. `Run` comprobaba el cierre antes de contar el trabajo: entre las dos cosas, un hilo (la creación de la partida al salir mientras se crea) podía encolar después de que el vaciado leyera 0. — Consecuencia: un cierre con violación de acceso, raro, al salir durante la creación. — Propuesta: arreglado en `1b634cd3` (se cuenta antes de comprobar).
## Dependencias
- Depende de: hidrología 029e y herramientas-de-trazado 007.
- Desbloquea: la primera prueba del usuario en el juego sin cierre con error.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia la simulación.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible; el cierre se verifica con ventana y códigos de salida.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
