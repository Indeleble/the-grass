# Historia 028: El límite de ángulo no muestrea arcos

> **Épica**: geometria-compartida
> **Estado**: Lista
> **Capa**: Base (geometría)
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Origen**: tanda B29 del triaje, previa de r691-079b. Paga TD-214 en `CheckAngles`, que construye un `BranchAxis` muestreado por rama y solo usa su dirección y su ancho, y parte de TD-247: `BranchAxis.cs` tiene 445 líneas. Con ramas continuadas (herramientas 079b) el coste crece con la cadena.
**ADR**: ADR-0016 (aprobado), D4. **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-G028-1: `CheckAngles` no muestrea ningún arco: la dirección de una rama es un tipo propio (nodo, dirección, longitud y ancho) que usan `CheckAngles` y `BranchAxis`.
- [ ] CA-G028-2: `CheckAngles` sigue lanzando por las mismas entradas inválidas que hoy, también un tramo de la continuación que acaba donde empieza.
- [ ] CA-G028-3: los bordes compartidos y la unión lejana (`Border`, `ShareBorder`, `Follow`, `AddBeyond`) salen de `BranchAxis.cs`, que baja de 300 líneas.
- [ ] CA-G028-4 (guarda): los tests de `Junction*`, `CompoundJunction*` y `Roads` pasan sin cambiarlos.

## Archivos (contados sobre `sesion/r691-079b`, 2026-12-25)
5 de producción en `src/Simulation/Geometry`: `BranchAxis.cs`, `JunctionLimits.cs`, `JunctionBuilder.cs` (`AxesOf`), `BranchHeading.cs` (nuevo), `BranchBorders.cs` (nuevo).

## Fuera de alcance
Que `Merge` muestree una sola vez los arcos de cada nodo (`CoreRadius` y `PlanOf`): resto de TD-214, en la 029.

## Dependencias
027.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Los refactors, en commits aparte.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00 sin cambios.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
