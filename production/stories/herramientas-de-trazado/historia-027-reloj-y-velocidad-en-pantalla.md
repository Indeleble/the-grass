# Historia 027: Reloj y velocidad en pantalla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a 026)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: sesion/dev-herramientas-027
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: D129 (primer hito visible). Sin reloj no se distingue «va lento» de «está parada».
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobado)
**ADR**: ADR-0010, ADR-0011, ADR-0027 (aprobados)
**Ensamblado**: Presentation (modelo) y Game (etiqueta)
**APIs de Godot**: `CanvasLayer`, `Label`, `Control.MouseFilter`
**Comprobado en el código (2026-12-17, `main`)**: `GameSession` ofrece su `Calendar` (herramientas 007); la velocidad elegida y el estado de pausa están en `TimeControlState`. No hay ningún texto de tiempo en `data/locale/`.

## Criterios de aceptación
- [ ] CA-H027-1: un modelo en `Presentation` da día, hora, estado (en pausa o en marcha) y velocidad elegida a partir del calendario y del estado del reloj (test xUnit con valores de frontera: medianoche y cambio de día).
- [ ] CA-H027-2: todos los textos salen de `data/locale/en/` y `data/locale/es/`; ninguno está en el código.
- [ ] CA-H027-3: en el valle se ve en una esquina el día, la hora y «en pausa» o la velocidad, y cambia al pulsar Espacio y 1 a 5 (capturas revisadas por el usuario).
- [ ] CA-H027-4: la etiqueta no se queda los clics ni la rueda (`MouseFilter.Ignore`) y no reserva memoria por fotograma: el texto solo se rehace cuando cambia el modelo.

## Notas de implementación
- La etiqueta se crea desde `ValleyView`, sin tocar `Valley.tscn`.
- Sin diseño de interfaz definitivo: es lo mínimo legible para el hito.

## Archivos (5 de producción)
- src/Presentation/Time/ClockReadout.cs (nuevo)
- src/Game/Valley/ClockLabel.cs (nuevo)
- src/Game/Valley/ValleyView.cs
- data/locale/en/time.po (nuevo)
- data/locale/es/time.po (nuevo)

## Fuera de alcance
- Botones de velocidad. Indicador de velocidad real. Avisos.

## Evidencias
**Tipo**: UI · **Exigido**: test xUnit antes que la implementación para el modelo; capturas para lo visible.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [026](historia-026-pausa-y-velocidades-con-el-teclado.md).
- Comparte `ValleyView.cs` con 026: en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
