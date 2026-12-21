# Historia 070: Una rama en arco sale de su nodo por la tangente

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Rama**: sesion/r531-070
> **Capa**: Simulación (uniones del plano)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: deuda TD-478 y hallazgo de la sesión r527 (historia 061, previa `previa-r527-061.md`). Una rama en arco sale del nodo por su **primera cuerda**, no por la tangente. Consecuencia comprobada con el evaluador: una T con rama en arco de 2 m de flecha sobre 10 m de cuerda (y también sobre 40 m) deja el plano entero `NotBuildable: overlap`, porque la primera cuerda mide unos 0,69 m (2,5 m sobre 40 m) y el núcleo de la unión no cabe. Con la rama recta la misma T se construye. La premisa original de TD-478 (el ángulo cerca del límite se decide distinto que en la malla) era falsa; el defecto real es éste.
**Qué hace**: la rama en arco sale de su nodo por la tangente del arco (o con un criterio equivalente que no dependa de lo corta que sea la primera cuerda), de modo que una T con rama en arco que se puede construir recta también se puede construir en arco.
**Premisa a verificar (lección de la 060)**: antes de escribir nada, un test con el caso mínimo (T con rama en arco, 2 m de flecha sobre 10 m) debe reproducir `overlap` en `main`. Si ya no falla, la ficha se descarta con el motivo escrito.

## Criterios de aceptación
- [ ] CA-H070-1: la T con rama en arco (2 m sobre 10 m y 2,5 m sobre 40 m) sale construible, con `Pieces` y sin `overlap` (fallo inicial: `overlap`).
- [ ] CA-H070-2: la misma T con la rama recta no cambia.
- [ ] CA-H070-3: el test de la 061 que fija el `overlap` de 2 m sobre 10 m (`ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_Overlaps`) se actualiza al comportamiento nuevo, y el de la T en arco construible sigue en verde.
- [ ] CA-H070-4: el ángulo de la rama con las otras se decide igual en el evaluador y en la malla de la unión (la parte válida de TD-478).
- [ ] CA-H070-5: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00). El evaluador decide qué órdenes `BuildRoad` se aceptan; la partida base no emite esas órdenes.

## Archivos
Producción (a recontar contra `main`, ≤ 5): lo más probable `src/Simulation/Roads/RoadPlanJunctions.cs` y los archivos donde se calcula la dirección de salida de la rama. Si sale más de 5, se parte antes de empezar.

## Fuera de alcance
El imán y la unión de extremos (069); fusionar el solape como unión (otra épica).

## Dependencias
- Depende de: 061 integrada. En serie con la 069 si comparten `RoadPlanTopology.cs`.

## Evidencias
**Premisa comprobada (2026-12-21, r531)**: en `main`, `ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_Overlaps` (061) pasa: la T con rama en arco de 2 m sobre 10 m da `overlap`; y con 2,5 m sobre 40 m también (fallo inicial de abajo). La historia sigue.

**Fallo inicial** (commit `test(herramientas-de-trazado-070)`):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanJunctionsTests" -m:1`
- CA-H070-1 `ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_IsBuildable(10000, 2000)` y `(40000, 2500)`: `Assert.Null() Failure … Actual: JunctionCause { Reason = overlap, First = 0, Second = 0 }`.
- CA-H070-1 `ArcBranchAtATee_HasAStripThatStartsWhereThePlatformEnds`: `Assert.Single() Failure: The collection did not contain any matching items` (sin plataforma: la T no se dibuja).
- CA-H070-3/4 `ArcBranchAtATee_IsCheckedAndDrawnAlongItsArc` (sustituye a `…AlongItsFirstChord` de la 061): `Assert.Equal() Failure … Expected: 34 Actual: 28` (la plataforma es la de la primera cuerda, no la del arco).
- Pasa desde el primer momento: `StraightBranchAtATee_IsCheckedAndDrawnTowardsItsEnd` (CA-H070-2, no regresión).
- Resumen: `Con error: 4, Superado: 24, Total: 28`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
