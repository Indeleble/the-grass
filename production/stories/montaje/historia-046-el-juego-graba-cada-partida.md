# Historia 046: El juego graba cada partida

> **Épica**: montaje (`production/epics/montaje.md`) · **Estado**: Hecha (2026-12-30) · **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Rama**: sesion/r1068-grabacion · **Origen**: petición del usuario, 2026-12-28, parte 1 de 2
> **Especificación**: [partida/tiempo](../../../docs/10-sistemas/partida/tiempo/especificacion.md), regla 10 (aprobada)
> **ADR**: ADR-0025 D1 (la ruta la resuelve `Game` una vez), ADR-0007 D11 (datos de presentación fuera del hash), ADR-0029 D1 (aprobados)
> **Hash**: no cambia.

## Criterios de aceptación
- [x] CA-H046M-1: al crear una partida, el juego empieza una grabación en `user://recordings/` con la semilla, el hash de `data/` y la compilación, antes de que se pueda dar ninguna orden. — `HostedRecordingTests`
- [x] CA-H046M-2: una orden dada en el juego está en el archivo sin cerrar el juego. — `HostedRecordingTests`
- [x] CA-H046M-3: `data/game/recording/recording.jsonc` dice cuántas grabaciones se conservan (`recordings_kept`) y cada cuántos pasos se escribe el agua (`water_report_interval_steps`, que lee la 047); valores fuera de rango se rechazan nombrándolos. — `RecordingDataTests`
- [x] CA-H046M-4: los dos valores son de presentación: cambiarlos no cambia el hash de `data/`. — `RecordingDataTests`
- [x] CA-H046M-5: si la carpeta no se puede usar, la partida se crea igual y el juego lo avisa en su registro. — `HostedRecordingTests`

## Archivos (6)
`data/game/recording/recording.jsonc` y su esquema (nuevos), `src/Content/RecordingBinding.cs` (nuevo), `src/Content/BaseGameContent.cs`, `src/Game/HostedGame.cs`, `src/Game/SessionHost.cs`.

## Dependencias
044.

## Evidencias
**Fallo inicial** `HostedRecordingTests`, 2 de 2: `RecordingPath`, Strings differ, Actual null; `RecordingFailure`, Assert.NotNull, Value is null. `RecordingDataTests` no tuvo fallo previo: los datos y su lectura llegaron en el mismo commit que el test.

**Arreglo de la revisión previa (hallazgo 3), fallo inicial**: `Create_WhereOnlyTheWaterCannotBeWritten_RecordsTheGameAndTellsOfTheWaterOnce`, Assert.Null, Value is not null; `Create_WhereNothingCanBeWritten_GivesTheGameAndSaysWhy`, Strings differ, Actual null. El aviso sale en el fotograma en que aparece el fallo; un disco lleno a mitad de partida no se ha probado en el juego.

**Verde final** `HostedRecordingTests` 2/2, `RecordingDataTests` 4/4, `HostedGameTests` y arquitectura. Juego real con Godot headless: `recording: …\The Grass\recordings\2026-12-28T10-35-21.tgrec`, con el commit en su cabecera.

## Revisión de código
Autorrevisión de la sesión, 2026-12-28 (falta la independiente, `previa-r1068-grabacion.md`). El archivo se cierra después del hilo de la simulación, que es quien lo escribe. Sin probar: el juego con ventana y agua en la GPU (el arranque del MCP pide una confirmación que una sesión sin ventana no puede dar).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: el hash no cambia; día 1 con río y semilla 1 igual a la línea base (12:00 `d0dd847bbbbb5eac`, 24:00 `52eada2e84f6e527`).
- [x] Si cambia lo visible: no cambia nada visible.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: decisiones menores sin recopilar
