# Historia 083: Unir de lado justo donde empieza una curva cerrada

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (medir primero el umbral por ancho; contar archivos)
> **Capa**: Simulación (geometría de uniones)
> **Tipo**: Lógica
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: CA-H078-5 (a+1°) y previa r612. `JunctionBuilder` rechaza con `overlap` una unión de 30° a 50° por el lado exterior de un arco de 90° de r = 3 m (a 1,5 m y 4 m de ancho); ya pasaba antes de la 078. Decisión del usuario (2026-12-22): **se permite**, alargando la esquina del cruce dentro de la curva.

## Criterios de aceptación
- [ ] CA-H083-1: medir y anotar el ángulo mínimo por ancho (1,5 m y 4 m) antes de tocar nada.
- [ ] CA-H083-2: con la unión a `union_angulo_min_grados + 1°` (según `data/`) por el lado exterior de un arco de 90° de radio mínimo, el plano es construible; activar el test omitido de la 078.

## Archivos
Sin contar todavía. Lo comprobado por r775 contra `main` `82291af3`:
- **CA-H083-1, en parte hecho:** con 1,5 m y con 4 m, toda unión de menos de 50° por fuera de un arco de 90° y r = 3 m sale `overlap` (medido el 2026-12-22; `CurveNodeCrossTests.Network.cs:188-191`).
- **Falta la causa:** `JunctionBuilder` da `overlap` por dos caminos distintos: la esquina no cabe en el brazo (`Cuts`, `JunctionBuilder.cs:306-321`, `:312-316`) o las piezas se pisan (`IsPartition`, `:351`). El brazo es la mitad del arco, unos 4,7 m.
- **Candidatos:** `JunctionBuilder.cs` (el corte), `RoadPlanJunctions.cs` (cómo se da el brazo, más allá del nodo de curva) y `RoadPlanPieces.cs` (la tira del tramo siguiente, si la plataforma lo invade). Si la esquina tiene que pasar al tramo siguiente, es diseño de ADR-0016 D4 antes que código.

**Por qué no pasa a `Lista`:** sin saber cuál de las dos comprobaciones falla no se pueden contar los archivos ni decir si basta con alargar el brazo. Se resuelve con una medida (un test temporal) después de la tanda T6 (079b-3, 079b, 079).

**Primer paso de esa medida (r789):** la 079b-3 deja que un brazo continúe más allá de su primera recta o arco y la 079b lo usa a través de los nodos de curva. Puede que la causa sea la misma (el brazo de 4,7 m no basta): con la T6 integrada, quitar primero el `Skip` de `CurveNodeCrossTests.Network.cs:188`. Si pasa, esta historia se cierra como cubierta, sin código de producción. Si no, el plano de ese test tiene la curva en un solo tramo (no partido), así que se mide también partido por sus nodos, como lo mandará la 079.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: punto del día 1 sin cambios.
