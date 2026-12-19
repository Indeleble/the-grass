# Historia 026: Pausa y velocidades con el teclado

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-herramientas-026
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17 (/story-readiness contra el código, `main` en 92144009)

## Contexto
**Origen**: D129 (primer hito visible). La herramientas 007 pasó la tecla de pausa a «herramientas 018», y ninguna de las partes de la 018 la recogió.
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobado), reglas 7, 9 y 11, «Estados y transiciones» y CA-19 de sus pruebas; `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (aprobado), regla 15 (contexto global y campo de texto) y regla 9
**Requisitos TR**: N/A: cablea piezas que ya existen, sin requisito técnico nuevo
**ADR**: ADR-0002 (aprobado) D7 y D8; ADR-0011 (aprobado); ADR-0024 (aprobado) D5 (la partida nace en pausa)
**Ensamblado**: Presentation (decisión) y Game (cableado)
**APIs de Godot**: ninguna nueva: se usa `GodotInputAdapter` (render 018), incluido su `TextFieldHasFocus`
**Rendimiento**: sin impacto esperado: solo se actúa al pulsar una tecla.

**Comprobado en el código (2026-12-17, rama desde `b9dada1c`)**:
- `GameClock` tiene `Resume`, `Pause` y `ChooseSpeed(int)`, pero **no `Toggle`**: `TimeAction.Toggle` existe en `TimeControlState` y nadie lo encola. Se añade aquí.
- `GameClock` solo encola; `StepClock.Frame` toma las órdenes en orden. Una reanudación surte efecto en ese fotograma; una pausa con un paso corto en curso, al terminar ese paso (regla 11; los tramos largos se paran en el acto).
- `StepPlanner.Request` **lanza** con un índice de velocidad fuera de rango: `TimeActions` tiene que filtrar antes. `TimeSettingsValidator` exige exactamente 5 velocidades, así que el caso «sin velocidad» solo se da en test.
- `HostedGame` crea el `StepClock` **sin `AutoPause` ni `ResumeGuard`**: en la partida montada no hay hoy pausa automática ni guarda. CA-H026-2 se prueba con xUnit.
- `SessionHost.Resume()` y `Pause()` existen y nadie los llama; no hacen falta (se usa `Game.Clock`) y esta historia no los toca.
- `pause_toggle` (Espacio) y `speed_1` a `speed_5` (1 a 5) están en `data/game/controls/controls.jsonc`, contexto `global`, y ningún código de `src/` los lee. No hay datos nuevos.
- `ValleyView.cs` no existe todavía (lo crea render 019a) y el cableado `GodotInputAdapter` → `ActionResolver` lo hace render 019b-3, en `ValleyView.cs` o en `CameraNode.cs`.
- De montaje no falta nada: reloj, ejecutor en su hilo y `SessionHost._Process` llamando a `Clock.Frame()` ya están. De render hacen falta 019a (escena, y quien toma y devuelve las publicaciones) y 019b-3 (entrada cableada; el controlador de acciones `CameraActions` sale de la 019b-2).

## Criterios de aceptación
- [x] CA-H026-1 (`PauseToggle_*`): GIVEN una partida en pausa WHEN se dispara `pause_toggle` THEN el fotograma siguiente la deja corriendo a la velocidad elegida. GIVEN una partida corriendo WHEN se dispara THEN queda en pausa en ese fotograma si no hay paso corto en curso y, si lo hay, al terminar ese paso. Dos pulsaciones entre dos fotogramas la dejan como estaba (se encola `TimeAction.Toggle`, no se decide pausa o reanudación al pulsar). Test xUnit.
- [x] CA-H026-2 (`PauseToggle_WhenAutoPaused_LeavesItRunning`): GIVEN un `StepClock` con `AutoPause`, sin guarda, en pausa automática WHEN se dispara `pause_toggle` THEN queda corriendo. Test xUnit.
- [x] CA-H026-3 (`SpeedKey_*`): GIVEN las 5 velocidades de `game/time/presentation.jsonc` WHEN se dispara `speed_n` (n de 1 a 5) THEN queda elegida la de índice n−1 y la partida corre, también si estaba en pausa. GIVEN menos de n velocidades WHEN se dispara `speed_n` THEN no se encola nada ni se lanza excepción. Test xUnit.
- [x] CA-H026-4 (`WithATextFieldFocused_NothingIsAsked`): GIVEN un campo de texto enfocado WHEN llegan `pause_toggle` o `speed_n` THEN no se encola nada (test xUnit con el foco como dato de entrada; `Game` le pasa `GodotInputAdapter.TextFieldHasFocus`).
- [x] CA-H026-5 (lecturas en Evidencias; pendiente de que el usuario lo vea): en el valle, con entrada simulada (godot-mcp-runtime): Espacio hace avanzar el número de paso y Espacio otra vez lo detiene (tres lecturas anotadas), revisado por el usuario.
- [ ] CA-H026-6 (determinismo; diff vacío, hash sin remedir): no se toca `src/Simulation` ni `data/`; el hash de la partida montada del día 1 a las 12:00 sigue siendo `b8dd4e089ab7259d` (vigente tras generación 021b; el `f0111ffd7b28c296` está obsoleto).

## Notas de implementación
- **Recuento (2026-12-17)**: 3 de producción sin Godot (`TimeActions.cs` nuevo, `GameClock.cs` con `Toggle`) más `ValleyView.cs`; 4 con `CameraNode.cs`. Confirmado: `GameClock` no tiene `Toggle`, `TimeAction.Toggle` existe (`TimeControlState.cs`) y `pause_toggle`/`speed_1..5` están en `data/game/controls/controls.jsonc`. Tests en `tests/Presentation.Tests/Time/`.
- **Parte partible** `[PREGUNTA: aplicada la recomendada — si se quiere adelantar trabajo, una sesión puede hacer ya `TimeActions`, `GameClock.Toggle` y los CA-H026-1 a 4 (sin Godot ni render), dejando CA-H026-5 y el cableado en `ValleyView` para cuando exista la 019b-3; comparte `GameClock.cs` con 027a (Implementada, ya en `main`)]`. Si el usuario no quiere partirla, se queda entera tras render 019b.
- La traducción de acción a orden de reloj va en `Presentation` (`TimeActions`, con `GameClock` y el número de velocidades) y es lo que se prueba con xUnit; `Game` solo le pasa la acción resuelta.
- Antes de `SessionHost.Game` no nulo, las pulsaciones se ignoran.
- Si el `IActionConditions` o el `ActionResolver` de la 019b-2 o la 019b-3 no dejan llegar las acciones globales sin abrir un quinto archivo, se recuenta antes de empezar.

## Archivos (3 de producción)
- src/Presentation/Time/TimeActions.cs (nuevo)
- src/Presentation/Time/GameClock.cs (`Toggle`; compartido con 027a)
- src/Game/Valley/CameraNode.cs (resuelve la tecla y llama a `TimeActions`)
- tests/Presentation.Tests/Time/TimeActionsTests.cs (nuevo)
- `ValleyView.cs` no se ha tocado.

## Fuera de alcance
- Reloj y velocidad en pantalla (027a y 027b). Pausa automática por avisos y guarda de reanudación en la partida montada. Botones.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación (CA-H026-1 a 4); comprobación en el valle para CA-H026-5; hash del día 1 para CA-H026-6. Sin soak: no cambia la simulación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TimeActionsTests"` con firmas vacías (`TimeActions.Handle` devuelve falso, `GameClock.Toggle` no encola): 6 fallan, 5 pasan (los negativos, esperados). `PauseToggle_WhenRunning_PausesInTheNextFrame`: `Assert.Equal() Failure: Expected: Paused / Actual: Running`; `SpeedKey_ChoosesTheSpeedAndRuns` (speed_1, speed_3, speed_5): `Assert.True() Failure: Expected: True / Actual: False`; y los de reanudar desde pausa y desde pausa automática, por la misma razón.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation.Tests 1635 pasan, Simulation.Tests 8573 pasan, 0 fallan; build sin warnings y `dotnet format --verify-no-changes` sin cambios; `tools/comprobar-premisas.ps1`: sin hallazgos. Sin pruebas lentas (no hay `data/`).
**CA-H026-5 (valle, Godot 4.7.2 con MCP en modo attach, semilla de desarrollo)**: lectura del paso del mundo con una propiedad exportada temporal en `CameraNode` (no está en el commit): paso **0** con la partida en pausa → Espacio → pasos **4** y **5** (corriendo) → Espacio otra vez → **5**, **5** y **5** tras 3,5 s más (detenida). `simulate_input` envió Espacio como tecla `key`. No se hizo captura: nada visible cambia (el reloj en pantalla es la 027b).
**CA-H026-6**: `git diff main...HEAD -- src/Simulation data` vacío, así que el hash no puede cambiar. El SimCli (semilla 1, 1 día) no terminó en 10 min con la máquina cargada por otras sesiones y se paró; el valor `b8dd4e089ab7259d` queda **sin remedir** `[PREGUNTA: aplicada la recomendada — la principal lo comprueba al integrar]`.
**Decisiones propias**: (1) el cableado va en `CameraNode.cs` y no en `ValleyView.cs` (es quien recibe `GodotInputAdapter.KeyPressed` y ya tiene los controles); (2) `speed_n` se reconoce por el prefijo `speed_` y el número, sin lista de ids, y el número de velocidades sale de `TimeSettingsBootstrap.Settings(game.Content).Speeds.Count`; (3) se resuelve solo el gesto `Press`.

## Dependencias
- Depende de: [render 019b-3](../render-del-terreno-y-camara/historia-019b-3-camara-en-pantalla.md) (y por ella, de [render 019a](../render-del-terreno-y-camara/historia-019a-valle-en-pantalla.md)).
- Comparte `GameClock.cs` con [027a](historia-027a-modelo-del-reloj-y-textos.md): en serie, en cualquier orden.
- Comparte `ValleyView.cs` con render 019c, 020 y herramientas 017a, 018a-1, 018b-1, 020 y 027b: en serie.
- Desbloquea: [027b](historia-027b-reloj-y-velocidad-en-el-valle.md), 018b-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Una pasada (2026-12-18, la propia sesión, tras `comprobar-premisas.ps1` sin hallazgos y la batería rápida en verde). Veredicto: **aprobada**, sin defectos que arreglar.
- Arquitectura: la decisión (`TimeActions`, `GameClock.Toggle`) está en `Presentation` sin Godot; `CameraNode` solo reenvía la tecla resuelta y el foco. `Toggle` se encola, no se decide al pulsar.
- Sugerencia 1 (menor): `CameraNode` repite del camino de la cámara el id de perfil `no_tool`, un `ActionResolver` propio y un `IActionConditions` que siempre cumple (`CameraController`/`CameraActions` los tienen privados). Evitarlo pedía un 5.º archivo (`CameraController.cs` o `CameraActions.cs`). Propuesta: cuando llegue la 018 (herramientas), una sola resolución de acciones globales y de cámara que comparta el perfil.
- Sugerencia 2 (menor, preexistente): con un campo de texto enfocado, las teclas de movimiento de la cámara siguen actuando; esta historia solo lo evita para el reloj.
- Sin pausa automática ni guarda en la partida montada (fuera de alcance): CA-H026-2 queda probado solo con xUnit.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).
