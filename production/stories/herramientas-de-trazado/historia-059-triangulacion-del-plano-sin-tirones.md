# Historia 059: La triangulación del plano no produce tirones en trazos largos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Lógica (medida con test) + UI
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: hallazgo m5 de la previa de la 040 (`production/informes/revisiones/previa-r464-caminos-040.md`) y medida de la sesión r464: en un plano de 600 m (1858 vértices) el corte de las piezas tarda 2,5 ms por clic, pero la triangulación tarda **160 ms y se hace dos veces por clic**, unos 320 ms de tirón. La causa es que `EarCutting.ShortestEar` recorre todo el contorno de la pieza por cada triángulo que saca (coste cuadrático en los vértices de la pieza).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), requisitos de rendimiento del plano; ADR-0016 (aprobado) D6 (presupuesto por clic) y ADR-0017 D9.
**Ensamblado**: Presentation (y Game para el uso).

## Criterios de aceptación
- [ ] CA-H059-1: buscar la «oreja» más corta no recorre todo el contorno por cada triángulo (por ejemplo, con una lista de candidatas que se actualiza solo en los vecinos del triángulo cortado). Test de equivalencia: sobre los trazos del test de propiedad de la 040 (semilla fija), la malla resultante cubre la misma área, sin solapes, con los mismos triángulos (o el mismo conjunto, si el desempate lo exige explícito y determinista).
- [ ] CA-H059-2: la malla de una pieza se guarda mientras su geometría no cambie: un clic que cambia una pieza no vuelve a triangular las demás, y el plano no se triangula dos veces por clic. Test: contador de triangulaciones por pieza en un trazo de varias piezas.
- [ ] CA-H059-3: medida (en `Slow` si pasa de 10 s): el mismo plano de 600 m (1858 vértices) tarda por clic menos del presupuesto de ADR-0016 D6 (2 ms). Decisión de la principal (2026-12-20, recomendada por la previa de la 059): mientras `data/` no tenga presupuesto del plano, ese valor vive como constante del test citando ADR-0016 D6; pasarlo a `data/` es una tarea posterior. Mide el peor clic (un tramo recto nuevo de 600 m), no solo el favorable. La medida inicial de 160 ms por triangulación queda en la ficha como línea base.
- [ ] CA-H059-4: sin reservar memoria por fotograma al dibujar; la reconstrucción solo ocurre al cambiar la versión del plano (se conserva CA-H040-4).

## Archivos
Producción: 3 (a recontar contra `main`).
- src/Presentation/Tools/PlanPieceMesh.cs (búsqueda de orejas y caché por pieza)
- src/Presentation/Tools/PlanMarkModel.cs (no triangular dos veces)
- src/Game/Tools/PlanDrawing.cs (usar la malla guardada)

## Fuera de alcance
Hilos: si hace falta mover la triangulación fuera del hilo principal, es otra historia (propuesta en el informe de la 059).

## Dependencias
- Depende de: 040 integrada. En serie con la 058 por `PlanMarkModel.cs`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
