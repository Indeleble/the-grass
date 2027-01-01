# Historia 034: Las obras publicadas van con su sistema

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1h)
> **Estado**: Bloqueada (002 y 020)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `PublishedEarthworks.cs` está en `Publication` y usa tipos de terraformación. Cada sistema debe definir lo que publica en su carpeta.
**Qué hace**: `PublishedEarthworks`, `PublishedWorkOrder` y `PublishedStockpile` pasan a `World/Terraforming`. `PublishedExcavation` se queda de momento, en su propio archivo, para no tocar más de 5.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0010 (aprobado) · **Ensamblado**: Simulation y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H034-1: en el cruce `Publication → World.Terraforming` solo queda `PublishedExcavation.cs`; su cifra en `folder-cycles-baseline.txt` baja.
- [ ] CA-H034-2: la lista de `namespace` permitidos en `ArchitectureTests` se amplía solo con los tipos publicados que lo necesitan, no con todo `World.Terraforming`.
- [ ] CA-H034-3: sin cambio de comportamiento: batería rápida y lentas de `World` y `Publication` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H034-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/World/Terraforming/PublishedEarthworks.cs (viene de `Publication/`)
- src/Simulation/Publication/PublishedExcavation.cs (nuevo)
- src/Presentation/Tools/CaptureBuilder.cs
- src/Presentation/View/ValleyDug.cs
- src/Simulation/Preview/WorldCapture.cs

## Fuera de alcance
`PublishedExcavation` (035).

## Dependencias
Depende de: 002 y 020 (`EarthworksPublisher` ya ordenado). En serie con obras 017i si toca `ValleyDug`.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
