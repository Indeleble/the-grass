# Historia 027b: Reloj y velocidad en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso (2026-12-18)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: sesion/r289-herramientas-027b-tdd
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
Parte 2 de 2 de la [027](historia-027-reloj-y-velocidad-en-pantalla.md): dibuja el modelo de la 027a.
**Origen**: D129 (primer hito visible).
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobado), regla 7 y «Estados y transiciones»
**Requisitos TR**: N/A: presentación sobre piezas de la 027a
**ADR**: ADR-0010, ADR-0011, ADR-0027 (aprobados)
**Ensamblado**: Game
**APIs de Godot**: `CanvasLayer`, `Label`, `Control.MouseFilter`
**Comprobado en el código (2026-12-17, rama desde `b9dada1c`)**: no existen `src/Game/Valley/` ni `ValleyView.cs` (los crea render 019a). El catálogo de textos en uso lo da el autoload `GameTexts` (`Catalogue`); la partida, `SessionHost.Game`.

## Criterios de aceptación
- [ ] CA-H027b-1: en el valle se ve en una esquina el día, la estación, la hora y «en pausa» o la velocidad, y cambia al pulsar Espacio y 1 a 5 (capturas revisadas por el usuario, en español). Antes de que exista la partida no se muestra.
- [ ] CA-H027b-2: la etiqueta y sus contenedores no se quedan los clics ni la rueda (`MouseFilter.Ignore`): con el puntero encima, la rueda sigue haciendo zoom (entrada simulada, anotada).
- [ ] CA-H027b-3: la etiqueta no reserva memoria por fotograma: `Label.Text` solo se asigna cuando el valor de `ClockReadout` es distinto del anterior (comprobado en la revisión de código).

## Notas de implementación
- La etiqueta se crea desde `ValleyView`, sin tocar `Valley.tscn`.
- Sin diseño de interfaz definitivo: es lo mínimo legible para el hito. `[PREGUNTA: aplicada la recomendada: esquina superior izquierda, con la tipografía y el tema por defecto]`

## Archivos (2 de producción)
- src/Game/Valley/ClockLabel.cs (nuevo)
- src/Game/Valley/ValleyView.cs (compartido; lo crea render 019a)

## Fuera de alcance
- Botones de velocidad. Indicador de velocidad real. Avisos.

## Evidencias
**Tipo**: UI · **Exigido**: presentación pura (la lógica y sus tests son de la 027a): capturas con godot-mcp-runtime y revisión del usuario. Sin soak: no cambia la simulación; el hash montado no cambia.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ClockTextGateTests"`: 6 fallan, 1 pasa (`BeforeAttaching_ThereIsNoText`, que es una guarda y ya vale con la firma). Aserciones: `Assert.Equal() Failure: Strings differ · Expected: "Día 1, Primavera · 06:00\nEn pausa" · Actual: ""`; `Assert.EndsWith() Failure · Expected end: "\n5x"`; `Assert.Null() Failure: Value is not null · Actual: ""`.
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8582 pasan, 0 fallan · build sin warnings · `dotnet format --verify-no-changes` OK · `tools/comprobar-premisas.ps1`: sin hallazgos. Hash de estado sin cambio (no se toca Simulation ni `data/`).
**Capturas** (español, 1280x720, Godot a mano con `--path` al worktree + `run_project attach`): `production/informes/capturas/2026-12-18-herramientas-027b-pausa.png` (Día 1, Primavera · 06:00 / En pausa), `-velocidad-3.png` (Día 1, Primavera · 08:00 / 1x tras pulsar 3) y `-puntero-encima.png` (puntero sobre la etiqueta).
**Qué debe mirar el usuario**: esquina superior izquierda con dos líneas, día y estación y hora, y debajo «En pausa» o la velocidad; cambia con Espacio y 1 a 5 (1→…, 3→1x, 5→50x); antes de que exista la partida no se ve nada (primera captura en blanco, luego aparece).
**Avance de la partida en el valle**: sí avanza. Con la velocidad 3 pasó de 07:57 a 08:00 en 1,5 s y a 50x de 06:01 a 07:50 en 5 s (minutos, no pasos).
**Desviaciones**: CA-H027b-2 no probado con rueda: `simulate_input` no tiene rueda y no se montó la sonda. Solo se comprobó el puntero encima (captura) y que el código pone `MouseFilter.Ignore` en `Label` y `MarginContainer`.
**Decisiones propias**: nombre del autoload `Texts` y esquina superior izquierda con margen de 8 px (valor técnico en una constante). `[PREGUNTA: aplicada la recomendada: esquina superior izquierda, tipografía y tema por defecto]`. La etiqueta es un `CanvasLayer` hijo de `ValleyView`, sin tocar `Valley.tscn`.

## Revisión de código
Una pasada (2026-12-18), tras `comprobar-premisas` (sin hallazgos) y la batería rápida en verde. Veredicto: **aprobado con sugerencias**.
- CA-H027b-3 cumplido: `ClockLabel._Process` sale si `ClockReadout` es igual al anterior (comparación de `record struct`, sin reserva); la cadena se compone solo al cambiar. `ClockReadout.Of` reutiliza la tabla de estaciones.
- CA-H027b-2: `Label` y `MarginContainer` con `MouseFilter.Ignore`; `CanvasLayer` no es `Control`. Rueda sin probar (ver Desviaciones).
- Arquitectura: solo lee `GameClock.Readout`, sin reglas ni comandos; sin Godot en Simulation; margen como constante técnica comentada.
- Sugerencia 1: si cambia el idioma en marcha, el texto no se recompone hasta que cambie el reloj (el catálogo se captura en `Attach`); cuando exista el cambio de idioma en el valle, suscribir `ClockLabel`.
- Sugerencia 2: `ValleyView` busca el autoload por ruta `/root/Texts`, como ya hace con `/root/SessionHost`; coherente.

## Dependencias
- Depende de: [027a](historia-027a-modelo-del-reloj-y-textos.md) y [026](historia-026-pausa-y-velocidades-con-el-teclado.md) (por ella, de render 019a y 019b-3).
- Comparte `ValleyView.cs` con 026: en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
