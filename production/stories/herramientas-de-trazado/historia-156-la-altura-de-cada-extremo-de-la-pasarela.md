# Historia 156: Elegir la altura de cada extremo de la pasarela

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Bloqueada (espera a la 111)
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Origen**: decisión del usuario, 2026-12-28.
> **Especificación**: `logistica/caminos` regla 9; `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)

## Criterios de aceptación
- [ ] Los dos extremos tienen altura configurable; por defecto, 0,5 m sobre el punto elegido (valor en `data/`).
- [ ] El segundo extremo admite tres modos: la altura del primero (tablero horizontal), sobre el terreno (por defecto) y a mano.
- [ ] A mano se sube y se baja con AvPág y RePág, con el paso en `data/`; la altura se muestra junto al extremo.
- [ ] El primer extremo también se ajusta con esas teclas.
- [ ] Deshacer y rehacer conservan alturas y modo. Test antes.
- [ ] Textos en inglés y español.
- [ ] La pipeta de alturas queda fuera: se añadirá cuando exista.

## Archivos
Se cuentan contra el código al desbloquearla; si pasan de 5, se parte.

## Dependencias
110 y 111.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
