# Historia 027a: Modelo del reloj y sus textos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r258-herramientas-027a
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
Parte 1 de 2 de la [027](historia-027-reloj-y-velocidad-en-pantalla.md). No usa Godot ni `ValleyView`: se puede hacer antes que render 019a.
**Origen**: D129 (primer hito visible). Sin reloj no se distingue «va lento» de «está parada».
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobado), reglas 1, 2 y 7 (calendario y velocidades) y «Estados y transiciones»
**Requisitos TR**: N/A: modelo de vista sobre piezas que ya existen
**ADR**: ADR-0002 (aprobado) D1 y D8; ADR-0010 (aprobado); ADR-0011 (aprobado); ADR-0027 (aprobado) D4 y D7
**Ensamblado**: Presentation
**APIs de Godot**: ninguna
**Rendimiento**: el modelo se pedirá una vez por fotograma (027b): leerlo no reserva memoria; los textos solo se componen cuando cambia.

**Comprobado en el código (2026-12-17, rama desde `b9dada1c`)**:
- `GameClock` no expone nada del reloj, y `SessionHost` descarta lo que devuelve `Frame()`. `StepClock` guarda el `StepPlanner` en privado (`Requested`, `Speeds`). Hay que exponer estado, velocidades y último paso publicado.
- `GameSession.Calendar.DateAt(pasos)` da estación, día, hora y minuto (`Simulation.Time.WorldDate`).
- Ya existe `Presentation/Text/WorldDateFormatter`, con las claves `ui.calendar.date_time` y `ui.calendar.time` y la tabla `seasons`: se reutiliza, no se escribe otro formateador. Hace falta pasar de `Simulation.Time.WorldDate` a `Presentation.Text.WorldDate`.
- `data/locale/en/` y `es/` solo tienen `language.po`, `lifecycle.po` y `needs.po`: no hay ni `ui.calendar.*`, ni nombres de estación, ni textos de pausa o velocidad.

## Criterios de aceptación
- [ ] CA-H027a-1: GIVEN un calendario y un último paso publicado n WHEN se lee `ClockReadout` THEN da año, estación, día, hora y minuto de `Calendar.DateAt(n)`; antes de publicar ningún paso, los de `DateAt(0)`. Casos: 23:59 → 00:00 con cambio de día, último día de una estación → día 1 de la siguiente.
- [ ] CA-H027a-2: el paso es el **publicado**, no el autorizado: con un paso autorizado cuyo tramo no ha terminado, la fecha no cambia.
- [ ] CA-H027a-3: GIVEN en pausa o en pausa automática THEN el modelo dice «en pausa»; GIVEN corriendo THEN da la velocidad elegida. Se lee el estado **pedido**: tras pulsar pausa con un paso en curso dice «en pausa» en ese fotograma. `[PREGUNTA: aplicada la recomendada: se muestra el estado pedido y no el efectivo, para que la etiqueta responda a la tecla aunque la pausa espere al final del paso]`
- [ ] CA-H027a-4: el modelo compone el texto en inglés y en español desde `data/locale/{en,es}/time.po` (fecha con hora, nombres de las cuatro estaciones, «en pausa» y velocidad con el separador decimal del idioma: `0.25x` / `0,25x`). Test que carga los PO reales y falla con cualquier clave ausente. Ningún texto visible está en el código.
- [ ] CA-H027a-5: dos lecturas sin cambio de minuto, estado ni velocidad devuelven un valor igual, para que la 027b no recomponga el texto.
- [ ] CA-H027a-6 (determinismo): no se toca `src/Simulation`; el hash de la partida montada del día 1 a las 12:00 sigue siendo `f0111ffd7b28c296`.

## Notas de implementación
- `GameClock` y `StepClock` solo ganan lectura; no cambia cómo avanza el reloj.
- Como toca `data/`, se pasan también las pruebas lentas de `Content`, `Session` y `SimCli` (`sesiones.md`).
- Las claves de texto nuevas que sean literales en el código pueden pedir entrada en `NoLiteralsInCodeTests` (archivo de test).

## Archivos (5 de producción)
- src/Presentation/Time/ClockReadout.cs (nuevo)
- src/Presentation/Time/GameClock.cs (compartido con 026)
- src/Presentation/Time/StepClock.cs
- data/locale/en/time.po (nuevo)
- data/locale/es/time.po (nuevo)

## Fuera de alcance
- Dibujar nada (027b). Teclas (026). Velocidad real medida, avisos, botones.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests xUnit antes que la implementación. Sin soak: no cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ClockReadoutTests"`, con solo firmas (`NotImplementedException`) y sin `time.po`:
- `TheOtherKeysOfTheCalendarFormatter_AreInThePoFiles(en)`: `Assert.Equal() Failure: Strings differ` — `Expected: "Day 12, Spring"` / `Actual: "[[ui.calendar.date]]"` (y lo mismo en `es`: `Expected: "Día 12, Primavera"`).
- `TheStateText_*`, `TheDateText_*` y los de `Readout`: `System.NotImplementedException` en `ClockReadout.StateText`, `ClockReadout.DateText` y `StepClock.get_Readout`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna pendiente (herramientas 007 aporta `GameClock`).
- Comparte `GameClock.cs` con [026](historia-026-pausa-y-velocidades-con-el-teclado.md): en serie, en cualquier orden.
- Desbloquea: [027b](historia-027b-reloj-y-velocidad-en-el-valle.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se ve en la 027b)
- [ ] /revisar-codigo aprobado.
