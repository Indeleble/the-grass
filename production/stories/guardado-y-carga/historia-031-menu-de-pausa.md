# Historia 031: El menú de pausa

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (030; archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), regla 1 y caso 17; `interfaz/camara-y-controles` (aprobada), regla 15
**Pruebas**: `pruebas.md` de la misma carpeta: CA-01 y CA-23
**ADR**: ADR-0011 (aprobado), ADR-0027 (aprobado) · **Ensamblado**: Game y Presentation · **APIs de Godot**: escena de interfaz
**Comprobado en el código (2027-01-02)**: Esc llega por `DialogInputGuard.Back` a `ToolSelector.Back`, que sin herramienta abierta no hace nada. `DialogInputGuard` solo conoce un diálogo. No hay menú principal ni pantalla de opciones.

`[PREGUNTA al usuario: el menú sale primero solo con lo que funciona: Continuar, Guardar, Guardar como…, Cargar partida y Salir del juego. Opciones y las dos de «al menú» aparecen cuando exista su pantalla. Aplicada la recomendada (A)]`

## Criterios de aceptación
- [ ] CA-H031g-1: Esc sin herramienta ni selección abre el menú con el foco en «Continuar» y pone la pausa; cerrarlo no reanuda. El clic derecho no lo abre.
- [ ] CA-H031g-2: con algo que soltar, Esc lo suelta y no abre el menú; sin partida creada tampoco se abre.
- [ ] CA-H031g-3: abierto, no actúan la cámara, el reloj ni las herramientas.
- [ ] CA-H031g-4: las entradas siguen el orden de la regla 1 y una entrada sin su pantalla no se ve. «Guardar» guarda y «Salir del juego» cierra.
- [ ] CA-H031g-5: se maneja entero con teclado y sus textos cambian con el idioma.

## Archivos
Contados sobre el código (2027-01-02), 5 de producción:
- src/Game/Saves/PauseMenu.tscn (nuevo)
- src/Game/Saves/PauseMenu.cs (nuevo)
- src/Presentation/Tools/OpenDialogs.cs (nuevo: varios diálogos como uno para `DialogInputGuard`)
- src/Presentation/Tools/ToolSelector.cs (`Back` dice si no había nada que soltar)
- src/Game/Valley/ValleyView.cs

Tests: `tests/Presentation.Tests/Tools/OpenDialogsTests.cs` (nuevo) y `ToolSelectorTests.cs`.

## Fuera de alcance
Menú principal, opciones, «Guardar y salir al menú» y «Salir al menú»: fila pendiente en la épica.

## Dependencias
- Depende de: 030.
- Desbloquea: 032 y 033.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
