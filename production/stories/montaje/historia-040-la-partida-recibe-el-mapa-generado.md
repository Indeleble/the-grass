# Historia 040: La partida recibe lo que la generación produce además del terreno

> **Épica**: montaje · **Estado**: Bloqueada (ningún sistema lee todavía el punto de inicio, las plantas ni las formas) · **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Origen**: tanda A20 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-517
> **Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobada) · **ADR**: ADR-0029 (aprobado), ADR-0009 (aprobado)
> **Cambia la simulación**: según qué se entregue.

## Comprobado en el código
La creación solo pasa a la partida el terreno de la generación; punto de inicio, formas, plantas y polilíneas se descartan. No es observable sin un consumidor.

## Criterios de aceptación
- [ ] CA-H040M-1: el primer sistema que necesite uno de esos datos lo recibe por la raíz al crear y lo conserva al cargar. Fallo inicial a comprobar al desbloquear.

## Archivos (por recontar)
`Session/SessionCreationSteps.cs`, `World/Terrain/InitialTerrain.cs` y el consumidor.

## Dependencias
El primer consumidor de esos datos (colonos en el punto de inicio, vegetación); puede absorber este criterio.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
