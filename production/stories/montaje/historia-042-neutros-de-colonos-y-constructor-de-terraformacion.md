# Historia 042: Los neutros de los colonos y el constructor de terraformación

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r838-veg-029
> **Última actualización**: 2026-12-26

## Contexto
**Origen**: el resto de TD-521 (hallazgo H3 de la revisión previa r839). El reclamo sobre `AbsentPorts.cs` ya está libre.
**Especificación**: transversal; `partida/guardado` · **ADR**: [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) D3 y D7 (estado: aprobado)
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] `AbsentPorts.cs` queda por debajo de 300 líneas: los neutros de los puertos de los colonos pasan a `AbsentSettlerPorts.cs` sin cambios.
- [x] El constructor de `SessionTerraforming` queda en unas 30 líneas de código.
- [x] Sin cambio de comportamiento: no se toca ningún test para esto.

## Archivos
- src/Simulation/Session/AbsentPorts.cs
- src/Simulation/Session/AbsentSettlerPorts.cs (nuevo)
- src/Simulation/Session/SessionTerraforming.cs

## Evidencias
**Tipo**: Lógica (refactor sin cambio de comportamiento).
**Fallo inicial**: N/A: no hay comportamiento nuevo; lo cubren `AbsentPortsTests` y los tests de `Session`.
**Verde final** (2026-12-26): batería rápida: Presentation 2492 y Simulation 9879 pasan, 1 omitido, 0 fallan; lentas de `Session` y `Vegetation`: 34 pasan, 4 bancos omitidos. `dotnet build TheGrass.sln` sin avisos.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta el repaso de r839) · Archivos: los tres de «Archivos»
1. Sin hallazgos: los neutros se mueven tal cual y el orden de montaje de terraformación no cambia.

## Dependencias
- Depende de: montaje 041 (misma rama).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia el hash; va en el soak de la 029.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
