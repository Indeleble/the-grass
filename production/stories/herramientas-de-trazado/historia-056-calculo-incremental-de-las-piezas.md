# Historia 056: Cálculo incremental de las piezas del plano

> **Épica**: herramientas-de-trazado · **Estado**: Bloqueada (038 integrada; recontar archivos al empezar) · **Capa**: Núcleo (geometría de caminos, sin Godot) · **Tipo**: Lógica · **Estimación**: M (Opus)
> **Origen**: M4 de `production/informes/revisiones/previa-r434-caminos-038.md` y CA-H038-10. Con una calle de 1 km cruzada por 17 sendas y dos T fundidas (18 uniones) el p95 de `RoadPlanPieces.Of` es de **4,5 ms** (dos ejecuciones, máquina con otra sesión), más del doble de los 2 ms de ADR-0016 D6; con 38 quiebros y 2 uniones, 2,2 ms. El plano se recalcula entero en cada movimiento del cursor.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 («el fantasma sigue el cursor») · **ADR**: ADR-0016 D6 (aprobado)

## Criterios de aceptación
- [ ] CA-H056-1: con el plano de 18 uniones de la medida de la 038, el p95 de recalcular tras mover el último punto del trazo en curso es ≤ el presupuesto de ADR-0016 D6 (2 ms; el valor sale de `data/`, no del código). El test mide con el mismo plano y lo etiqueta `Slow` solo si tarda más de 10 s.
- [ ] CA-H056-2: el resultado incremental es idéntico al completo: mismas piezas y mismo hash I7 que `RoadPlanPieces.Of` sobre el plano entero, en una secuencia de al menos 200 movimientos y altas de trazo generada con semilla fija (test de equivalencia; incluye añadir, mover y deshacer).
- [ ] CA-H056-3: solo se recalculan los trazos tocados, sus vecinos que se funden con ellos (el cierre de M1 de la 038) y las uniones que los incluyen; un test cuenta las uniones recalculadas en un movimiento lejano y exige 0 recalculadas fuera de la vecindad.
- [ ] CA-H056-4: sin estado oculto entre llamadas que cambie el resultado: dos instancias con la misma secuencia dan el mismo hash I7, y reiniciar la caché no cambia el resultado.

## Archivos
Producción: por contar contra `main` tras integrar la 038 (previsto: `RoadPlanPieces.cs`, `RoadPlanJunctions.cs`, un archivo nuevo de caché por trazo y el lugar donde la herramienta guarda el estado, `RoadPlanController.cs`). Si salen más de 5, partir.

## Dependencias
Depende de: 038 (integrada). La 040 puede construirse antes: pinta con el cálculo completo y esta historia lo acelera sin cambiar su resultado.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no se monta en la raíz)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
