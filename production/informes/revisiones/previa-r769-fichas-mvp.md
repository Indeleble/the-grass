# Revisión previa: sesion/r769-fichas-mvp (bfb79eb3, solo texto)

Sesión r771, solo lectura, sin `dotnet` ni subagentes. Repaso de `c067ffe1..bfb79eb3`. Filtro sin modelo: `validar-docs.ps1` 0 errores (pasado en el worktree del revisor, sin los cambios de la rama).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 0

## Cerrados
1. **Medio (sin `qa-tester`).** Las fichas 075 y 054 anotan la pasada (r769) y traen los criterios reescritos.
2. **Menor (TD-488 y TD-489).** Prioridad `Lista (historia 054 de hidrología)`; TD-489 reescrita y sin `CpuWaterSolver.cs`.
3. **Menor (TD-467).** Estado y «Dependencias» de la 075 citan 079b, 079 y 074.
4. **Menor (texto).** P1 a P3 y la cabecera de la 097, corregidos.

## Abierto (nuevo, de los criterios reescritos)
5. **Medio.** `historia-075-…md`, CA-H075-1 (y CA-H075-5, «2 tramos»): no dice **dónde empieza el trazo** respecto del camino de 80 m, y exige que «el inicio no parte el camino ni deje un nodo suelto».
   - Si empieza a media longitud a 1,0 m, la regla de hoy «Unión de extremos» lo une al camino (`SectionEnds.cs:142-147`; toca si la distancia es ≤ semisuma de anchos, 1,5 m, `RoadPlanEndJoins.cs:69-74`): parte el camino y salen 3 tramos, no 2.
   - A 1,99 m no toca y queda un `NewNode` a menos de `s` del camino (`SectionEnds.cs:157`), es decir, el nodo suelto que el criterio prohíbe.
   - Cumplirlo así pide cambiar la regla de extremos en `SectionEnds.cs`, que no está en «Archivos» ni en las notas. Empezando en el nodo inicial del camino, el caso de 1,0 m encaja, pero el de 1,99 m sigue sin unirse al nodo.
   - Escenario: la sesión de desarrollo elige el montaje que le pase o cambia la unión de extremos sin decisión.
   - Arreglo: fijar en el criterio las coordenadas de inicio. Si se quiere el inicio a media longitud o el caso de 1,99 m, decidir qué pasa con ese extremo (marcado `[PREGUNTA]`), ajustar los tramos de CA-H075-5 y añadir `SectionEnds.cs` a «Archivos» (4, dentro del límite).

Comprobado solo leyendo el código, sin ejecutar.

## Comprobado y correcto
- **054:** el defecto y el orden pedido concuerdan con `GpuWaterSolver.cs:156-161`; las celdas de las fuentes se validan hoy en `GpuWaterSources.cs:154-156`; `InternalsVisibleTo("WaterGpu.Harness")` existe; CA-H054-1 a 4 son comprobables con el enganche.
- **075:** los motivos `reused_road`, `overlap`, `junction_angle` y `node_spacing` existen en `RoadPlanReasons.cs`.
- **Deuda:** TD-467, 488 y 489 tienen historia con criterios; esperan a historias sin ejecutar (052; 079b, 079 y 074).

## Para la principal (índices, no es de la rama)
`epics/herramientas-de-trazado.md`: la fila 075 no dice `Lista`.
