# Historia 027b: Reloj y velocidad en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (027a Hecha; 026 Implementada e integrada el 2026-12-18; render 019a y 019b-3 Hechas)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: sesion/dev-herramientas-027b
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
**Fallo inicial**: N/A (presentación pura)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [027a](historia-027a-modelo-del-reloj-y-textos.md) y [026](historia-026-pausa-y-velocidades-con-el-teclado.md) (por ella, de render 019a y 019b-3).
- Comparte `ValleyView.cs` con 026: en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
