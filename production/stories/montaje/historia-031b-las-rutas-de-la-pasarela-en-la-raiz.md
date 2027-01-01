# Historia 031b: La rejilla, el corte por agua y el rescate de la pasarela en la raíz

> **Épica**: montaje (`production/epics/montaje.md`); la lanza [pasarelas](../../epics/pasarelas.md) · **MVP**: no (rutas)
> **Estado**: Bloqueada (espera a caminos 018, 029a, 029b, 029e, 020 y a montaje 019c y 031a)
> **Capa**: Base · **Tipo**: Integración · **Estimación**: M
> **Origen**: [031](historia-031-pasarelas-en-la-raiz.md), partida el 2026-12-25: la parte de rutas.

## Criterios de aceptación
Los de la [031](historia-031-pasarelas-en-la-raiz.md): CA-MON031-2 (rejilla), 3 (corte), 4 (CA-19g), 5 (CA-53g) y la parte del estado Cortada de CA-MON031-6.

## Archivos
Los de la 031 (`SessionFootbridges.cs`, `SessionRoads.cs`, `SessionRoadPorts.cs`, `AbsentPorts.cs`, `RescueProcess.cs`), recontados al desbloquearse.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
