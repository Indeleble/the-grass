# Revisión previa: sesion/r796-repaso-construccion-b (r800, 2026-12-25)

Diff `main...sesion/r796-repaso-construccion-b` (`631829e9`, `aa5c84b1`, 14 fichas). Solo lectura, sin `dotnet`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

## Hallazgos
1. **Medio** · `historia-088d4-el-muro-levantado-se-ve.md` («Criterios» y «Archivos»). `BuiltWalls` (Presentation) lee `PublishedEarthworks.Walls`, y por tanto nombra `StandingWall`, `Elevation` y `WallStretch`. Ninguno está en las listas de `tests/Simulation.Tests/Architecture/ArchitectureTests.cs:76-95` y hoy Presentation no usa `StandingWall`.
   - Escenario: se implementa la ficha tal cual y `Presentation_ReadsNoWorkingStateOfTheSimulation` falla. La sesión no tiene ese archivo en la ficha ni reclamado.
   - Arreglo: nombrar en la ficha `ArchitectureTests.cs` (test; son valores, sin estado de trabajo) con esos tipos en la lista, y reclamarlo.
2. **Menor** · `historia-088e2-boton-cancelar-y-costes-legibles.md:22` y `:25`. El criterio pide el coste `terraforming_wall:<recurso>` «con el nombre del recurso», pero el de textos solo pide los de sustratos, y `data/locale/en/tools.po` no tiene nombres de `stone` ni `wood`. En `:22` falta además la «y» o la coma en «total) la piedra».
   - Escenario: el panel enseña `stone` o `wood` como id, contra «sin ids internos».
   - Arreglo: añadir `stone` y `wood` en `en` y `es` al criterio de textos, y corregir la frase.

## Comprobado contra el código, sin hallazgo
- 050c: bastan los 5 archivos (`WallPlan`, `Walls.Add` y las filas en `Walls.cs`; `Finished` en `WallSupport.cs`). `EarthworksPublisher` compara `StandingWall` enteros; nada recorta `Wall.Cells` al demoler.
- 050c, versiones: comando 6 → 7 (050) → 8; sección 1 → 2 (050b) → 3, desconocida 4. El hash no incluye la versión; las filas con muro sí cambian con la línea.
- Partición 088d4/088d4b: 2 y 3 archivos, `ValleyView.cs:184` crea el feed, `WallProfile`/`WallRibbon` vienen de la 088d3; dependencias coherentes.
- 088d (`WallFace.ResourceId` es texto; `MaterialFor` existe), 029c-1, 029c-3 (`EditRoadHandlers.cs:247`), 029d-1, 029g (9 códigos), 025 (~100 km).
- Sin contradicción con documentos aprobados. No se ha pasado `validar-docs.ps1`.

## Para la principal (no son de la rama)
- Tablas de épica: faltan 050c y 088d4b; la fila 088d4 (`herramientas-de-trazado.md:139`) queda desfasada.
