# Historia 032: Limpieza de la red de caminos: carga validada, método sin uso y separación al dividir

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores m5, m6 y m8 de `2026-12-19-caminos-revision-independiente.md` (r357), agrupados por su recomendación.
> **Especificación**: `caminos` (aprobada), regla 1 (separación mínima de nodos) · **ADR**: ADR-0001

## Criterios de aceptación
- [ ] CA-H032-1 (m5): la carga de la red (`RoadNetwork.Saving.cs:111-128`) comprueba que `replacement` exista, que solo lo tenga un tramo En reemplazo y que `IsCut` vaya solo con En reemplazo o Desmantelando; un guardado corrupto da «guardado dañado» al cargar, no `InvalidOperationException` tardía en `End` o `Cancel`. Test con guardado corrupto, antes.
- [ ] CA-H032-2 (m6): `RoadNetwork.RemoveSection` (`:254-265`), sin llamadas en producción, se quita; si hay una llamada prevista, se arregla para no dejar `_replacements` de otros tramos apuntando a un id borrado. `[PREGUNTA: aplicada la recomendada: quitar el método]`.
- [ ] CA-H032-3 (m8): `SplitSectionHandler.CanCutAt` (`EditRoadHandlers.cs:296-305`) mide también la separación con los nodos de otros caminos cercanos; dividir a menos de `separacion_nodos_min_m` de un nodo ajeno se rechaza. Test con el nodo ajeno a 1,6 m del eje, antes.

## Archivos
Producción: 3 (`RoadNetwork.Saving.cs`, `RoadNetwork.cs`, `EditRoadHandlers.cs`); tests no cuentan. Recontar contra `main`. Después de la 031 (mismo `EditRoadHandlers.cs`).

## Fuera de alcance (ver el informe r357)
m4 → criterio de la 029e; m7 y m9 → criterio de la 010d; m2 y m3 se miden antes de tocar (disparador TD-463 y TD-469); m10 es decisión (¿la herramienta reajusta la curva al mover un nodo?); m11 descartado con motivo; m1 es contabilidad del registro de deuda.

## Dependencias
Depende de: 003, 011 (hechas). Registro: `hallazgos-abiertos.md` (r357).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
