# Historia 055: Enter termina el trazo aunque un botón tenga el foco

> **Épica**: herramientas-de-trazado · **Estado**: Lista · **Capa**: Presentación (Game) · **Tipo**: UI · **Estimación**: S
> **Origen**: hallazgo M1 de `production/informes/revisiones/retro-interfaz-2026-12-20.md` (revisión retroactiva de la 018a-1). `GodotInputAdapter.cs:112-135` impide que un control enfocado se quede con Espacio, Tab y las flechas (`IsNavigationKey`), pero no con Enter ni con Enter del teclado numérico; `RoadToolNode.cs:97-114` lee Enter en `_UnhandledInput`. Ningún archivo de `src/Game` fija `focus_mode`, así que los botones del selector y del panel se quedan el foco al pulsarlos con el ratón y Enter los activa en vez de cerrar el trazo.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [ ] CA-H055-1: con un botón enfocado (por ejemplo «Deshacer» tras pulsarlo con el ratón), Enter y Enter del teclado numérico llegan a la herramienta y cierran el trazo; el botón no se activa. Se decide en un predicado sin Godot (la lista de teclas de navegación, en `Presentation`) con test: `Key.Enter` y `Key.KpEnter` están en ella y las teclas que ya estaban siguen estándolo.
- [ ] CA-H055-2: en un campo de texto (`LineEdit`, `TextEdit`) Enter sigue siendo del campo (no cambia).
- [ ] CA-H055-3 (captura pendiente del usuario): pulsar «Deshacer», hacer dos clics en el valle y pulsar Enter cierra el trazo y no deshace otra vez. La sesión comprueba antes en ejecución si un clic en el valle quita el foco al botón y lo anota en la ficha.

## Archivos
Producción: 2 (`src/Game/Input/GodotInputAdapter.cs`; el predicado de teclas en `src/Presentation/Input/` si ya hay un sitio, si no en el mismo adaptador y entonces solo se comprueba por captura). Recontar contra `main`.

## Dependencias
Ninguna. Cierra el hallazgo M1 de `hallazgos-abiertos.md`; la 018a-1 no pasa a `Hecha` hasta que se integre.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (CA-H055-3, pendiente del usuario)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
