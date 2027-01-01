# Historia 040: Partir GpuChannelRecords

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H4)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `GpuChannelRecords.cs` tiene 573 líneas: el reparto de huecos, el formato de cada registro (`ChannelRecordFormat`, `:396`) y las máscaras y bloques (`ChannelMask`, `:478`, y `ChannelBlocks`, `:529`).
**Qué hace**: formato y bloques, a su archivo, sin cambiar ni una línea de código ni de firma.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0001 y ADR-0020 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H040-1: `ChannelRecord` y `ChannelRecordFormat` están en `ChannelRecordFormat.cs`; `ChannelMask` y `ChannelBlocks`, en `ChannelBlocks.cs`.
- [ ] CA-H040-2: sin cambio de comportamiento: batería rápida y lentas de `Water` en verde antes y después, sin tocar ningún test; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H040-3: commits solo `refactor(...)`; build sin warnings y `dotnet format --verify-no-changes`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción (`src/Simulation/Water/`):
- GpuChannelRecords.cs
- ChannelRecordFormat.cs (nuevo)
- ChannelBlocks.cs (nuevo)

## Fuera de alcance
El formato que lee el sombreador; acortar métodos.

## Dependencias
Ninguna. En serie con 057 y con acequias 011 y 022, que tocan el archivo: conviene antes.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
