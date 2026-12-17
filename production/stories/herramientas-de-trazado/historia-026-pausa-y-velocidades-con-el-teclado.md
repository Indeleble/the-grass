# Historia 026: Pausa y velocidades con el teclado

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a render 019b)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-herramientas-026
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: D129 (primer hito visible). La herramientas 007 pasó la tecla de pausa a «herramientas 018», y ninguna de las partes de la 018 la recogió.
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobado), reglas de pausa y velocidades; `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (aprobado), acciones globales
**ADR**: ADR-0002 (aprobado) D7 y D8; ADR-0011 (aprobado); ADR-0024 (aprobado) D3
**Ensamblado**: Presentation (decisión) y Game (cableado)
**APIs de Godot**: ninguna nueva: se usa `GodotInputAdapter` (render 018)
**Comprobado en el código (2026-12-17, `main`)**: `GameClock` ya tiene `Resume`, `Pause` y `ChooseSpeed`; `SessionHost.Resume()` y `Pause()` existen y nadie los llama; `pause_toggle` (Espacio) y `speed_1` a `speed_5` (1 a 5) están en `data/game/controls/controls.jsonc` y ningún código los lee.

## Criterios de aceptación
- [ ] CA-H026-1: GIVEN una partida en pausa WHEN se dispara `pause_toggle` THEN el fotograma siguiente la reanuda a la velocidad elegida; otra pulsación la pausa. Dos pulsaciones entre dos fotogramas la dejan como estaba.
- [ ] CA-H026-2: GIVEN una partida en pausa automática WHEN se dispara `pause_toggle` THEN se reanuda.
- [ ] CA-H026-3: `speed_n` elige la velocidad n de `game/time/presentation.jsonc` y reanuda; un `speed_n` sin velocidad en los datos no hace nada.
- [ ] CA-H026-4: con un campo de texto enfocado, ni Espacio ni las cifras cambian el tiempo.
- [ ] CA-H026-5: en el valle, con entrada simulada (godot-mcp-runtime): Espacio hace avanzar el número de paso, Espacio otra vez lo detiene (lecturas anotadas), revisado por el usuario.

## Notas de implementación
- La traducción de acción a orden de reloj va en `Presentation` y es lo que se prueba con xUnit; `Game` solo la conecta a la entrada que deja cableada la render 019b.
- Si la 019b no expone el `ActionResolver`, se recuentan los archivos antes de empezar.

## Archivos (4 de producción como máximo)
- src/Presentation/Time/TimeActions.cs (nuevo)
- src/Presentation/Time/GameClock.cs
- src/Game/Valley/ValleyView.cs (de 019a)
- src/Game/SessionHost.cs (solo quitar o usar `Resume` y `Pause`)

## Fuera de alcance
- Reloj y velocidad en pantalla (027). Pausa automática por avisos. Botones.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; comprobación en el valle para CA-H026-5.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [render 019b](../render-del-terreno-y-camara/historia-019b-camara-en-el-valle.md).
- Comparte `ValleyView.cs` con render 019c, 020, 026 y herramientas 017a, 018a-1, 018b-1, 020 y 027: en serie.
- Desbloquea: [027](historia-027-reloj-y-velocidad-en-pantalla.md), 018b-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
