# Historia 036: El guardado automático

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (033; archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), reglas 4, 13, 14, 16 y 24; F2 y F3
**Pruebas**: `pruebas.md` de la misma carpeta: CA-10, CA-15, CA-16, CA-18, CA-20, CA-34, CA-37 (primera parte) y CA-41
**ADR**: ADR-0012 (aprobado), P12 · **Ensamblado**: Presentation y Game · **APIs de Godot**: ninguna nueva
**Comprobado en el código (2027-01-02)**: el reloj del juego ya recibe de cada paso si cerró el día (`StepResult.ClosedDay`).

## Criterios de aceptación
- [ ] CA-H036g-1: se guarda solo al cambiar el día, si han pasado los días y los segundos reales de `data/` desde el último intento o desde que se creó o cargó la partida; con reloj de prueba.
- [ ] CA-H036g-2: no se guarda en pausa, al cargar, con la partida terminada ni con otro guardado en curso.
- [ ] CA-H036g-3: con las ranuras llenas se escribe el nuevo y después se borra el más antiguo de esa misma partida; no toca los manuales, los de otras partidas ni los que no tienen datos legibles.
- [ ] CA-H036g-4: si falla no hay diálogo ni pausa; el mensaje queda en el indicador hasta cerrarlo o hasta un guardado correcto.
- [ ] CA-H036g-5: con y sin guardados automáticos el hash final es el mismo.
- [ ] CA-H036g-6: se mide y se anota el tirón que produce en el juego.

## Archivos
Contados sobre el código (2027-01-02), 3 de producción:
- src/Presentation/Saves/AutosavePlan.cs (nuevo: cuándo toca y cuál se borra)
- src/Game/Saves/GameSaves.cs
- src/Game/Saves/SaveIndicator.cs

Tests: `tests/Presentation.Tests/Saves/AutosavePlanTests.cs` (nuevo).

## Fuera de alcance
Apagarlo desde el menú de opciones (regla 15, CA-17): espera a esa pantalla; fila pendiente en la épica. Hasta entonces se apaga en `data/`.

## Dependencias
- Depende de: 033 (sin ella no se pueden abrir). Comparte `GameSaves.cs` con la 034 y la 035: en serie.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Mensaje de fallo en el indicador.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
