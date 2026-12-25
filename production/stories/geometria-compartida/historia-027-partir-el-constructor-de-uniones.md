# Historia 027: Partir el constructor de uniones

> **Épica**: geometria-compartida
> **Estado**: Lista
> **Capa**: Base (geometría)
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Origen**: tanda B29 del triaje, previa de r691-079b. Paga lo que queda de TD-213 y parte de TD-247: `JunctionOverlap` vive en `JunctionLimits.cs`, `FromRing` y `Prepare` tienen 5 parámetros y `JunctionBuilder.cs` tiene 438 líneas.
**ADR**: ADR-0016 (aprobado), D4. **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-G027-1: `JunctionOverlap` está en su archivo.
- [ ] CA-G027-2: `FromRing` y `Prepare` tienen 4 parámetros como mucho.
- [ ] CA-G027-3: el cálculo de esquinas (de `Between` a `WithFillet`, `Corner` y `Opening`) sale a su archivo; `JunctionBuilder.cs` baja de 300 líneas.
- [ ] CA-G027-4 (guarda): los tests de `Junction*`, `CompoundJunction*` y `Roads` pasan sin cambiarlos.

## Archivos (contados sobre `sesion/r691-079b`, 2026-12-25)
5 de producción en `src/Simulation/Geometry`: `JunctionBuilder.cs`, `JunctionLimits.cs`, `CompoundJunction.cs` (llama a `Prepare`), `JunctionOverlap.cs` (nuevo), `JunctionCorners.cs` (nuevo).

## Fuera de alcance
`BranchAxis.cs` y TD-214 (028); `CompoundJunction.cs` y `JunctionElevation.cs` por tamaño (029); medir `JunctionOverlap` (TD-244, tanda B30).

## Dependencias
La rama `sesion/r691-079b` integrada. Antes que la 028 y la 029 (comparten archivos).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Los refactors, en commits aparte.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00 sin cambios.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
