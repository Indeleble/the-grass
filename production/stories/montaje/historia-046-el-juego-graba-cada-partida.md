# Historia 046: El juego graba cada partida

> **Épica**: montaje (`production/epics/montaje.md`) · **Estado**: Lista · **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Rama**: sesion/r1068-grabacion · **Origen**: petición del usuario, 2026-12-28, parte 1 de 2
> **Especificación**: [partida/tiempo](../../../docs/10-sistemas/partida/tiempo/especificacion.md), regla 10 (aprobada)
> **ADR**: ADR-0025 D1 (la ruta la resuelve `Game` una vez), ADR-0007 D11 (datos de presentación fuera del hash), ADR-0029 D1 (aprobados)
> **Hash**: no cambia.

## Criterios de aceptación
- [ ] CA-H046M-1: al crear una partida, el juego empieza una grabación en `user://recordings/` con la semilla, el hash de `data/` y la compilación, antes de que se pueda dar ninguna orden.
- [ ] CA-H046M-2: una orden dada en el juego está en el archivo sin cerrar el juego.
- [ ] CA-H046M-3: `data/game/recording/recording.jsonc` dice cuántas grabaciones se conservan (`recordings_kept`) y cada cuántos pasos se escribe el agua (`water_report_interval_steps`, que lee la 047); valores fuera de rango se rechazan nombrándolos.
- [ ] CA-H046M-4: los dos valores son de presentación: cambiarlos no cambia el hash de `data/`.
- [ ] CA-H046M-5: si la carpeta no se puede usar, la partida se crea igual y el juego lo avisa en su registro.

## Archivos (6)
`data/game/recording/recording.jsonc` y su esquema (nuevos), `src/Content/RecordingBinding.cs` (nuevo), `src/Content/BaseGameContent.cs`, `src/Game/HostedGame.cs`, `src/Game/SessionHost.cs`.

## Dependencias
044.

## Evidencias
**Fallo inicial**:
**Verde final**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
