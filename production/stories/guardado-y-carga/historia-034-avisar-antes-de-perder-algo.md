# Historia 034: Preguntar antes de perder cambios o borrar una partida

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (032 y 033; archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), reglas 9, 17, 18, 19 y 23; caso 8
**Pruebas**: `pruebas.md` de la misma carpeta: CA-19 a CA-21, CA-27, CA-29 y CA-33 (sin menú principal)
**ADR**: ADR-0027 (aprobado) · **Ensamblado**: Game · **APIs de Godot**: aviso de cierre de la ventana
**Comprobado en el código (2027-01-02)**: nadie intercepta el cierre de la ventana.

## Criterios de aceptación
- [ ] CA-H034g-1: cargar con cambios pregunta una vez, con «Cancelar» (foco), «Guardar y cargar» y «Cargar sin guardar»; «Guardar y cargar» no sale si se elige el guardado actual.
- [ ] CA-H034g-2: salir del juego o cerrar la ventana con cambios pregunta, con «Cancelar» (foco), «Guardar y salir» y «Salir sin guardar»; sin cambios, o sin partida creada, sale sin preguntar.
- [ ] CA-H034g-3: «Guardar y …» solo sigue si el guardado termina bien; cancelar el nombre o un fallo dejan la partida abierta.
- [ ] CA-H034g-4: borrar una partida pide confirmar con su nombre y el foco en «Cancelar»; si era la actual, la partida pasa a tener cambios y «Guardar» la vuelve a crear.
- [ ] CA-H034g-5: nunca salen dos diálogos seguidos por la misma acción.

## Archivos
Contados sobre el código (2027-01-02), 5 de producción (`src/Game/`):
- Saves/SaveConfirmDialog.tscn (nuevo)
- Saves/SaveConfirmDialog.cs (nuevo)
- Saves/GameSaves.cs
- Saves/SaveListPanel.cs
- SessionHost.cs (cierre de la ventana)

Tests: `tests/Presentation.Tests/Saves/SaveFlowTests.cs` y `Hosting/GameSavesTests.cs`.

## Dependencias
- Depende de: 032 y 033.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
