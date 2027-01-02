# Historia 030: Medir el coste de las uniones (comprobación de solape)

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Lista (2026-12-25)
> **Capa**: Base
> **Tipo**: Integración (medición; sin cambio de comportamiento)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r804: solo TD-244, de la previa r805 de herramientas 098; TD-214 va en 028 y 029)

## Contexto
**Deuda**: TD-244 (la comprobación de solape de `JunctionOverlap` compara todas las aristas entre sí en cada unión, sin medir en el fantasma). Su disparador, la herramienta de caminos, ya se cumple. TD-214 (muestreo de arcos) no es de esta historia: la pagan las historias 028 y 029, en `sesion/r691-079b`.
**Requisitos**: presupuesto del fantasma (2 ms) de la especificación `interfaz/herramientas-de-trazado`.
**ADR**: ADR-0016 (aprobado), D4.
**Ensamblados**: tests de Simulation; si la medida pide arreglo, otra historia.

## Criterios de aceptación
- [ ] Un test lento (`[Trait("Category", "Slow")]`) o `/perf-profile` mide, con semilla fija, el tiempo de `JunctionOverlap.IsPartition` al construir las uniones que evalúa un fantasma: casos de 2, 4 y el máximo de ramas, rectas y curvas.
- [ ] La medida se toma con la máquina en reposo y queda en `## Evidencias` (media y peor caso), comparada con los 2 ms del fantasma.
- [ ] Veredicto escrito para TD-244: se cierra con el motivo o se escribe la historia de arreglo (≤ 5 archivos).
- [ ] (TD-183) En la misma sesión de medida, `GridResolve.ShapeCells`: las piezas de un camino recto y uno curvo de 1 km, una a una, y el contorno de un área de terraformación (`TerraformingPlanEvaluator`) con pocos y con muchos vértices sobre muchas filas. Tiempos en `## Evidencias`, comparados con los 2 ms del fantasma, y veredicto: TD-183 se cierra con la cifra o se escribe la historia de arreglo (≤ 5 archivos). Su disparador (la herramienta de caminos) ya se cumple.

## Archivos
Producción: 0. Tests: `tests/Simulation.Tests/Geometry/JunctionCostTests.cs`.

## Fuera de alcance
- Cambiar el algoritmo de solape.
- TD-214: historias 028 y 029.
- Las tablas de la épica y del registro de deuda: las actualiza la principal.

## Dependencias
Depende de las historias 028 y 029 (`sesion/r691-079b`), que cambian la construcción de uniones que se mide: va después de integrarlas. Tampoco se reparte antes de la [056b de herramientas](../herramientas-de-trazado/historia-056b-el-coste-de-las-piezas-de-un-arco.md) (previa r1019, 2026-12-27): la 056b toca `JunctionOverlap.cs`, que esta mide.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
