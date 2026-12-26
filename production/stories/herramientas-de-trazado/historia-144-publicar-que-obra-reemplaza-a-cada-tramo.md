# Historia 144: La red publicada dice qué obra reemplaza a cada tramo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Integración · **Estimación**: S
> **Origen**: previa r865, N2: un tramo en reemplazo y su obra nueva llegan los dos al mismo nodo y la vista no puede saber que son una sola rama
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15; `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 11 · **ADR**: ADR-0010 (aprobado: la vista solo lee publicaciones)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **Cambia la simulación**: no (solo la publicación; ni hash ni guardado).

## Criterios de aceptación
- [ ] CA-H144-1: `PublishedRoadSection` da el id de la obra que lo reemplaza (`RoadNetwork.ReplacementOf`), o nada.
- [ ] CA-H144-2: tras mover un nodo, cada tramo viejo publica su obra nueva; al terminar o cancelarse esa obra, la publicación siguiente ya no la da en ningún tramo vivo.

## Archivos (2)
`src/Simulation/Publication/PublishedRoadNetwork.cs` (propiedad `init`, para no tocar a quien construye la fila), `src/Simulation/Roads/RoadNetworkPublisher.cs`.
Tests: los del publicador de la red en `tests/Simulation.Tests/Roads/`.

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
