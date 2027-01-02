# Historia 032: Guardar como…

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (025 y 031; archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), reglas 7 y 8; F1
**Pruebas**: `pruebas.md` de la misma carpeta: CA-03, CA-04, CA-06, CA-07, CA-08 y CA-42
**ADR**: ADR-0025 (aprobado), ADR-0027 (aprobado) · **Ensamblado**: Game · **APIs de Godot**: escena de interfaz
Las decisiones ya están en `SaveFlow` (027); aquí solo se muestran.

## Criterios de aceptación
- [ ] CA-H032g-1: sin guardado actual, Ctrl+S y «Guardar» abren el diálogo y no se escribe nada hasta aceptar; se retira el atajo temporal de la 030.
- [ ] CA-H032g-2: el nombre propuesto sale escrito y seleccionado; el campo no pasa del máximo de `data/`.
- [ ] CA-H032g-3: la lista muestra los guardados manuales y pulsar uno copia su nombre.
- [ ] CA-H032g-4: un nombre de otro guardado pide «Sustituir» una vez, con el foco en «Cancelar».
- [ ] CA-H032g-5: Intro guarda y Esc cancela; ninguno llega al menú de debajo ni a la cámara.

## Archivos
Contados sobre el código (2027-01-02), 4 de producción (`src/Game/`):
- Saves/SaveAsDialog.tscn (nuevo)
- Saves/SaveAsDialog.cs (nuevo)
- Saves/GameSaves.cs
- Valley/ValleyView.cs

Tests: `tests/Presentation.Tests/Hosting/GameSavesTests.cs`.

## Dependencias
- Depende de: 025 y 031.
- Desbloquea: 034.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
