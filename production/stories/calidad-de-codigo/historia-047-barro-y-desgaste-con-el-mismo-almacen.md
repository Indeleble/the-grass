# Historia 047: Barro y desgaste guardan sus celdas igual

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H6)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `MudState` y `WearLayer` llevan el mismo almacén (lista ordenada por celda más un índice) y el mismo `ImportState` (`:88` y `:123`).
**Qué hace**: `CellSites<TSite>` guarda la lista y el índice; cada clase conserva sus reglas, sus campos y su formato.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0002 y ADR-0012 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H047-1: tests propios, escritos antes: añadir, buscar, quitar en medio, recorrer en orden de celda y sustituirlo todo al cargar.
- [ ] CA-H047-2: una carga que falla no cambia nada, como hoy, en las dos clases.
- [ ] CA-H047-3: los bytes guardados son iguales: se compara el hash de un guardado con barro y desgaste hecho con `main` y con la rama.
- [ ] CA-H047-4: sin cambio de comportamiento: batería rápida y lentas de `Roads` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción (`src/Simulation/Roads/`):
- CellSites.cs (nuevo)
- MudState.cs
- WearLayer.cs

## Fuera de alcance
Unir los formatos o sus errores, que son distintos.

## Dependencias
Espera a `r1330-escalon` (reclama `Roads`).

## Evidencias
**Exigido**: test de `CellSites`, los existentes en verde y los hashes.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
