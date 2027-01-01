# Historia 017: El terreno sale de ValleyView

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H3)
> **Estado**: Bloqueada (016)
> **Capa**: Presentación
> **Tipo**: UI (refactor)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: la primera mitad de `ValleyView.Start` monta relieve, colores, caminos, excavaciones, acequias, hierba y el borde del mapa. `ValleyView` elige además el modo de sombra del sol (`:292`).
**Qué hace**: `ValleyGround` reúne ese montaje, el subidor de trozos y el borde del mapa.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0010, ADR-0011, ADR-0017 y ADR-0019 (aprobados) · **Ensamblado**: Game · **APIs de Godot**: las que ya usa

## Criterios de aceptación
- [ ] CA-H017-1: `ValleyView` no crea `TerrainUploader`, `TerrainBuildSource`, `ValleyDug`, `GreeneryFeed`, `ValleyDitches` ni `MapSkirt`.
- [ ] CA-H017-2: `ValleyGround` suelta lo que crea al salir del árbol, en el mismo orden que hoy.
- [ ] CA-H017-3: `Start` queda en 30 líneas o menos, o la revisión justifica lo que pase; su entrada de `size-baseline.txt` se borra o baja.
- [ ] CA-H017-4: ninguna regla nueva en Game (medida 5).
- [ ] CA-H017-5: sin cambio de comportamiento: batería rápida en verde sin tocar tests; dos capturas del mismo sitio, antes y después, con hierba, camino, excavación, acequia y borde del mapa; el tiempo por fotograma de la sonda no empeora más que el ruido.

## Archivos
Contados sobre el código (2027-01-01), 2 de producción:
- src/Game/Valley/ValleyGround.cs (nuevo)
- src/Game/Valley/ValleyView.cs

## Fuera de alcance
Llevar el cielo a datos (051).

## Dependencias
Depende de: 016 (mismo archivo).

## Evidencias
**Exigido**: los tests existentes en verde, las capturas y la medida.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia; capturas de CA-H017-5.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
