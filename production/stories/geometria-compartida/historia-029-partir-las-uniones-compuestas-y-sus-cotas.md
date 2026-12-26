# Historia 029: Partir las uniones compuestas y sus cotas

> **Épica**: geometria-compartida
> **Estado**: Lista
> **Capa**: Base (geometría)
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Origen**: tanda B29 del triaje, previa de r691-079b. Cierra TD-214 y TD-247: `CompoundJunction.cs` tiene 435 líneas, `JunctionElevation.cs` 308, y `Merge` construye los ejes de cada nodo tres veces (`CoreRadius`, `PlanOf` y `CheckAngles`; la última la quita la 028).
**ADR**: ADR-0016 (aprobado), D4. **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-G029-1: `Merge` construye los ejes de cada nodo una sola vez y los comparten el radio del núcleo y el plano.
- [ ] CA-G029-2: el agrupamiento de nodos y el anillo exterior salen de `CompoundJunction.cs`, y los tramos compartidos de `JunctionElevation.cs`; ambos bajan de 300 líneas.
- [ ] CA-G029-4: `LooseEnds.cs` (unas 360 líneas tras la 079b-6) queda partido por responsabilidad, por debajo de 300 (revisión de la 079b, m10). Si no cabe en 5 archivos, se separa en otra historia antes de repartir esta.
- [ ] CA-G029-3 (guarda): los tests de `Junction*`, `CompoundJunction*` y `Roads` pasan sin cambiarlos.

## Archivos (contados sobre `sesion/r691-079b`, 2026-12-25)
5 de producción en `src/Simulation/Geometry`: `CompoundJunction.cs`, `JunctionElevation.cs`, `JunctionBuilder.cs` (`CoreRadius`), `JunctionGroups.cs` (nuevo), `SharedStretches.cs` (nuevo).

## Fuera de alcance
TD-242 y TD-246 (tanda B30), TD-244 (historia 030, que va después de esta) y las cotas para la malla (026).

## Dependencias
027 y 028.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Los refactors, en commits aparte.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00 sin cambios.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
