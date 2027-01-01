# Historia 032: Limpieza de la red de caminos: carga validada, método sin uso y separación al dividir

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores m5, m6 y m8 de `2026-12-19-caminos-revision-independiente.md` (r357), agrupados por su recomendación.
> **Especificación**: `caminos` (aprobada), regla 1 (separación mínima de nodos) · **ADR**: ADR-0001

## Criterios de aceptación
- [ ] CA-H032-1 (m5): la carga de la red (`RoadNetwork.Saving.cs`, `ImportState`, antes de `// Last, so that a load that fails changes nothing`, `:64`, porque necesita todas las filas; `ReadSection` es `:103-129`) comprueba que `replacement` exista, no sea el propio tramo y esté sin terminar (Confirmado sin empezar, En obras o Bloqueado); que solo lo tenga un tramo En reemplazo; y que `IsCut` vaya solo con En reemplazo o Desmantelando. Un tramo En reemplazo sin `replacement` es válido. Un guardado que incumpla una condición da «guardado dañado» (`InvalidDataException`) al cargar, con el destino sin cambios, y no una `InvalidOperationException` tardía en `End` o `Cancel`. Un test con guardado corrupto y un caso por condición, antes; `RoadNetworkSavingTests` en verde. Antes de fijar las condiciones se mira en `MoveNode` si un reemplazo sin obra puede quedar terminado antes de enlazarse; si puede, se consulta.
- [ ] CA-H032-2 (m6): `RoadNetwork.RemoveSection` (`:254-265`), sin llamadas en producción, se quita; si hay una llamada prevista, se arregla para no dejar `_replacements` de otros tramos apuntando a un id borrado. `[PREGUNTA: aplicada la recomendada: quitar el método]`. Lo usan 6 llamadas en 3 archivos de test (`RoadNetworkTests`, `RoadNetworkReaderTests`, `RoadNetworkPublisherTests`): se borran, porque solo prueban el método retirado, `Axis_AfterAnEarlierSectionIsRemoved_IsStillItsOwn`, `RemoveSection_ForgetsItsWorkOrder`, `Publish_AfterASectionIsRemoved_SharesANewObjectWithoutIt` (cancelar conserva la fila y se sigue publicando; el objeto nuevo tras un cambio de estado ya lo cubre `Publish_AfterAChangeOfState_SharesANewObjectAndThePreviousDoesNotChange`) y las dos últimas líneas de `ASectionInAFinalState_LeavesTheIndexButKeepsItsRow`; los otros dos usos (`ChunkIndex_FollowsAddRemoveAndSplit` y `Scripted`) pasan a una transición a Cancelado. Si aparece otro caso que solo se pueda provocar borrando, se para y se informa. Es un commit `refactor` aparte, sin test nuevo.
- [ ] CA-H032-3 (m8): `SplitSectionHandler.CanCutAt` (`EditRoadHandlers.cs:297-306`) mide también la separación con los demás nodos de la red que tengan algún tramo vivo; dividir a menos de `min_node_spacing_m` (`data/logistics/roads/limits.jsonc`, leído de `data/` por el test) del nodo ajeno, medido desde el pie del corte, se rechaza. Test con el nodo ajeno a 1,6 m del eje, antes. A `min_node_spacing_m` exacto se acepta y 1 mm menos se rechaza (`NotBuildable`, sin cambiar el hash); un nodo ajeno cuyos tramos están todos en estado final no cuenta.

## Archivos
Producción: 3 (`RoadNetwork.Saving.cs`, `RoadNetwork.cs`, `EditRoadHandlers.cs`); tests no cuentan. Recontados contra `af97825f` (r789): 3, sin reclamos de otra sesión. La 031 (mismo `EditRoadHandlers.cs`) ya está `Implementada` en `main`.

## Fuera de alcance (ver el informe r357)
m4 → criterio de la 029e; m7 y m9 → criterio de la 010d; m2 y m3 se miden antes de tocar (disparador TD-463 y TD-469); m10 es decisión (¿la herramienta reajusta la curva al mover un nodo?); m11 descartado con motivo; m1 es contabilidad del registro de deuda.

## Dependencias
Depende de: 003, 011 (hechas). Registro: `hallazgos-abiertos.md` (r357).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
