# Revisión previa: sesion/r769-fichas-mvp (b8cf7094, solo texto)

Sesión r771, solo lectura, sin `dotnet` ni subagentes. Repaso de `bfb79eb3..b8cf7094` (solo la ficha 075).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

## Cerrados
1. **Medio (sin `qa-tester`).** Las fichas 075 y 054 anotan la pasada (r769) y traen los criterios reescritos.
2. **Menor (TD-488 y TD-489).** Prioridad `Lista (historia 054 de hidrología)`; TD-489 reescrita y sin `CpuWaterSolver.cs`.
3. **Menor (TD-467).** Estado y «Dependencias» de la 075 citan 079b, 079 y 074.
4. **Menor (texto).** P1 a P3 y la cabecera de la 097, corregidos.
5. **Medio (inicio del trazo en CA-H075-1 y 5).** Coordenadas fijadas, P4 marcada como `[PREGUNTA]` y `SectionEnds.cs` en «Archivos» (4).

## Abiertos (nuevos, de los criterios reescritos)
6. **Medio.** `historia-075-…md`, CA-H075-1: pide que el inicio quede en el nodo A y que el **único** motivo sea `reused_road`. Las dos cosas no caben a la vez.
   - Todo extremo llevado a un nodo por contacto pasa por `OnSectionOrNode`, que pone `isJoinedNearby: true` (`SectionEnds.cs:58-60`), y el evaluador añade `joined_node` por cada parada así (`RoadPlanEvaluator.cs:188-189`). Lo fija ya `RoadPlanTopologyTests.cs:80-83`.
   - Escenario: T1(1,0) y T1(1,99) salen `Adjusted` con `joined_node` y `reused_road`. El test del criterio no puede ponerse en verde sin cambiar la regla de motivos, que no está decidida ni en «Archivos».
   - Arreglo: pedir `joined_node` (nodo A) y `reused_road`, y ningún otro.
7. **Medio.** CA-H075-8: pide «un solo nodo en `(20; 0)`» al construir, pero `(20; 0)` queda entre dos trozos reutilizados y ahí no se crea ninguno.
   - `BuiltStops` descarta las paradas `OnSection` que no son extremo de un trozo nuevo (`RoadPlanJunctions.cs:172-177`), y la construcción solo crea nodos y parte caminos en los extremos de los trozos que construye (`BuildRoadHandler.cs:112-141`).
   - Escenario: tras construir, el camino queda partido en `(8,001; 0)` y `(31,999; 0)`, sin nodo en `(20; 0)`; el test falla o la sesión de desarrollo parte el camino sin decisión.
   - Arreglo: pedir una sola parada en `(20; 0)`, común a las dos secciones, ningún nodo nuevo allí al construir y ningún tramo nuevo sobre el camino.

Comprobado solo leyendo el código, sin ejecutar.

## Comprobado y correcto
- **075:** las coordenadas de las paradas de CA-H075-1, 3 y 7, los tramos de CA-H075-5 y los límites de 3 m de CA-H075-4 cuadran con la geometría y las reglas de hoy.
- **054 y deuda** (repaso anterior): sin cambios.

## Para la principal (índices, no es de la rama)
`epics/herramientas-de-trazado.md`: la fila 075 no decía `Lista` en el repaso anterior.
