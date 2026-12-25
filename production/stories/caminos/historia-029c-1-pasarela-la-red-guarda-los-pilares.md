# Historia 029c-1: Pasarela: la red guarda, guarda en disco y suma al hash los pilares

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: [029c](historia-029c-pasarela-pilares-en-el-tramo.md), partida el 2026-12-25 (`RoadNetwork.Saving.cs` ya existe: eran más de 5 archivos).
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 D10, ADR-0012, ADR-0006 (aprobados)
> **Permiso**: el de `src/Simulation/Roads/`.

## Criterios de aceptación
- [ ] La red admite anotar en un tramo sus pilares (distancia, punto y celda) y los devuelve en el mismo orden; un tramo sin anotar no tiene ninguno.
- [ ] Dos redes que solo difieren en un pilar dan hash distinto.
- [ ] Guardar y cargar conserva los pilares; la versión de la sección `roads.network` sube a 2 y una de versión 1 carga sin pilares.
- [ ] Un guardado con un pilar fuera del mapa se rechaza sin cambiar la red.

## Archivos (3)
`src/Simulation/Roads/RoadSection.cs`, `RoadNetwork.cs`, `RoadNetwork.Saving.cs`.

## Dependencias
Ninguna sin hacer.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
