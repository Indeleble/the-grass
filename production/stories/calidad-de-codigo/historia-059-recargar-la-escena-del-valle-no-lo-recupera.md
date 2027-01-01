# Historia 059: Al recargar la escena del valle, el valle vuelve a dibujarse

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: CA-H015-2 (capturas del 2027-01-01, `production/informes/evidencias/calidad-de-codigo-015/03-*`)
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S

## Problema
Con la partida viva, al recargar la escena solo quedan cielo, reloj y botones. Sin errores en la salida.
Causa probable, leída en el código y sin probar: `FullSnapshotRequest` (`src/Simulation/Publication/FullSnapshot.cs`) entrega la foto completa una sola vez mientras se siga pidiendo, y `ValleyView` no retira la petición al salir.

El juego todavía no deja salir de la partida y volver; lo hará al cargar partidas.

## Archivos (máximo 5)
- `src/Game/Valley/ValleyView.cs`
- `src/Simulation/Publication/FullSnapshot.cs` (solo si la causa lo exige)

## Criterios de aceptación
- [ ] CA-H059-1: test que pide la foto completa, suelta la petición y la vuelve a pedir, y la recibe otra vez.
- [ ] CA-H059-2: en el juego, al recargar la escena se ven terreno, agua, muros, pasarelas y excavaciones (captura).
- [ ] CA-H059-3: sin cambio de hash.

## Definición de hecho
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
