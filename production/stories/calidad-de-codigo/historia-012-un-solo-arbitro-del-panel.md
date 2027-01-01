# Historia 012: Un solo árbitro decide quién escribe el panel

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H2)
> **Estado**: Bloqueada (011)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `ActivePanelSource.Of` tiene dos usos y los dos pasan una fuente nula (`RoadToolSession.cs`, `TerrainToolNode.cs`). Las acequias escriben por su cuenta (`DitchToolNode.cs`). Quién escribe depende del orden de los fotogramas, y los tres llevan un `_ruledPanel`.
**Qué hace**: el árbitro recibe el estado de las tres herramientas y da, una vez por fotograma, lo que muestra el panel y a quién van los botones.
**Especificación**: `interfaz/herramientas-de-trazado`, regla 7 (sin cambio) · **ADR**: ADR-0011 (aprobado) · **Ensamblado**: Presentation y Game · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [ ] CA-H012-1: tests del árbitro, escritos antes: cada herramienta activa da su estado; ninguna activa, panel vacío; al cambiar de herramienta el estado nuevo sale en el mismo fotograma y no queda nada de la anterior, **en cualquier orden** de llegada de los estados.
- [ ] CA-H012-2: el resultado dice si ha cambiado: sin cambios, el panel no se vuelve a escribir.
- [ ] CA-H012-3: ningún nodo ni sesión decide si le toca escribir; desaparecen los tres `_ruledPanel`.
- [ ] CA-H012-4: el diálogo de descartar se cierra solo cuando cambia lo que descartaría la herramienta activa, igual que hoy.
- [ ] CA-H012-5: comprobado en el juego: pasar por las tres herramientas con un plan a medias en cada una.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Presentation/Tools/ActivePanelSource.cs
- src/Game/Tools/RoadToolSession.cs
- src/Game/Tools/TerrainToolNode.cs
- src/Game/Tools/DitchToolNode.cs
- src/Game/Valley/ValleyTools.cs

## Fuera de alcance
La forma del panel y PJ-9 (los botones se mueven).

## Dependencias
Depende de: 011. Comparte archivos con herramientas 162, 162-2, 160 y 154 y acequias 040 a 042: en serie.

## Evidencias
**Exigido**: test del árbitro y prueba en el juego.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No debe cambiar; CA-H012-5.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
