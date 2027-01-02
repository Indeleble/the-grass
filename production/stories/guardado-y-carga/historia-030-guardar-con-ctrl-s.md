# Historia 030: Guardar con Ctrl+S

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (024, 027 y 028; permiso del usuario para la carpeta nueva `src/Game/Saves/`; archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), reglas 7, 9, 10, 11 y 24
**Pruebas**: `pruebas.md` de la misma carpeta: CA-05, CA-12 y CA-32 (mensaje)
**ADR**: ADR-0012 (aprobado) D9, ADR-0025 (aprobado), ADR-0027 (aprobado) · **Ensamblado**: Game · **APIs de Godot**: nodos de interfaz
**Comprobado en el código (2027-01-02)**: la acción `quick_save` (Ctrl+S) ya está en `data/game/controls`, pero nadie la atiende. `SaveFolderBootstrap` ya da la carpeta y el nombre de archivo libre. El hilo principal es el de dibujo y un paso de agua espera por él: guardar desde ahí colgaría el juego (TD-484).

## Criterios de aceptación
- [ ] CA-H030g-1: Ctrl+S guarda en la carpeta de partidas, en marcha y en pausa; la segunda vez sustituye el mismo archivo.
- [ ] CA-H030g-2: la escritura va fuera del hilo principal; con el agua en GPU y la partida a la velocidad máxima el juego no se cuelga.
- [ ] CA-H030g-3: el indicador dice «Guardando…» y después «Partida guardada» los segundos de `data/`; no tapa el reloj ni la barra de herramientas.
- [ ] CA-H030g-4: si falla, se ve la causa en el idioma del jugador, con «Cerrar» y «Reintentar»; la partida sigue.
- [ ] CA-H030g-5: con un diálogo abierto o escribiendo en un campo, Ctrl+S no guarda.
- [ ] CA-H030g-6: cerrar la ventana durante un guardado espera a que termine sin bloquear el hilo principal, y el archivo queda entero.
- [ ] CA-H030g-7: se anotan el tamaño del archivo y la parada, sin tope en el MVP.

`[PREGUNTA: aplicada la recomendada: hasta la 032, la primera vez se guarda con el nombre propuesto sin preguntar]`

## Archivos
Contados sobre el código (2027-01-02), 5 de producción (`src/Game/`):
- Saves/GameSaves.cs (nuevo: lanza el guardado y recoge el resultado)
- Saves/SaveIndicator.cs (nuevo)
- Valley/CameraNode.cs (entrega la acción)
- Valley/ValleyView.cs (monta los dos)
- SessionHost.cs (cierre con un guardado en curso)

Tests: `tests/Presentation.Tests/Hosting/GameSavesTests.cs` (nuevo, con la parte sin Godot enlazada).

## Dependencias
- Depende de: 024, 027 y 028. Comparte `ValleyView.cs` y `SessionHost.cs` con la 029: en serie.
- Desbloquea: 031 y 036.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Indicador y mensaje de fallo.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
