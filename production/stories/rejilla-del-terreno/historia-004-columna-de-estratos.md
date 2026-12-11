# Historia 004: Columna de estratos

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-rejilla-2
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D3 y D9
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-terra-010 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado)
**Resumen del ADR**: base densa inmutable más una pila dispersa de rellenos; el techo del material original se deriva de la superficie y la pila.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: capas dispersas como tablas de clave natural ordenadas.
- Prohibido: `Dictionary` o `GetHashCode` en caminos que afecten al resultado; modificar la base de la columna.
- Límite: sin impacto.

## Criterios de aceptación
- [x] GIVEN una celda con referencia 100 000 u, techo del fondo 97 000 u y superficie 98 000 u sin pila WHEN se lee la columna THEN la capa restante es 1000 u y el techo del fondo 97 000 u. — `Column_WithoutFills_ShowsWhatIsLeftOfTheOriginalMaterial`
- [x] GIVEN esa celda con superficie 103 000 u y un estrato X de 5000 u en la pila WHEN se lee THEN de arriba abajo hay X 5000, capa 1000 y fondo: rellenar no resucita lo excavado. — `Column_WithAFillOverADugCell_DoesNotBringBackWhatWasDug`, `Column_ListsTheFillsFromTopToBottom`
- [x] GIVEN estratos iniciales de afloramiento (roca apoyada en su base) WHEN se lee THEN aparecen en la pila de sus celdas y la capa bajo ellos es 0 si el techo del fondo es igual a la referencia. — `Column_OfAnOutcrop_HasItsRockInThePileAndNoTopLayerUnderIt`
- [x] GIVEN las mismas filas dadas de alta en otro orden WHEN se recorren THEN salen en el mismo orden (celda, de abajo arriba). — `FillStrata_OfRowsGivenInAnyCellOrder_ComeByCellAndFromBottomToTop` (ver decisión 1)
- [x] Rendimiento: sin impacto esperado — búsqueda binaria por celda y 16 por trozo. — por construcción (`FillStrata.Of`, `ChunkRows`); sin medición

## Notas de implementación
- `T = superficie − Σ espesores de la pila`; capa restante `= max(0, min(T, referencia F3) − techo del fondo)`; techo actual del fondo `= min(T, techo del fondo)`. Todo en enteros.
- `StrataColumnView` es un `readonly ref struct`, de arriba abajo.
- El alta inserta en su sitio y la baja compacta en orden. Usar las tablas de `src/Simulation/Entities` si encajan.
- `mo_pct` y `ph` de los estratos enterrados los añade `mundo/suelo`; aquí la fila solo lleva la marca de suelo.
- La rejilla no conserva la lista de IDs de sustrato (TD-328, disparador: historia 010). Si la columna necesita dar IDs de texto, se guarda aquí y se cierra la deuda.

## Fuera de alcance
- Historia 005: excavar y rellenar.

## Archivos
- src/Simulation/World/Terrain/FillStrata.cs (nuevo; incluye `FillStratumRow`)
- src/Simulation/World/Terrain/ChunkRows.cs (nuevo)
- src/Simulation/World/Terrain/StrataColumnView.cs (nuevo)
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/ITerrainReader.cs
- src/Simulation/World/Terrain/InitialTerrain.cs
- tests/Simulation.Tests/World/Terrain/StrataColumnTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~StrataColumnTests"` con esqueletos: `Con error: 25, Superado: 0, Total: 25`.
- `Column_*`, `FillStrata_*`, `ChangingTheSourceRows_*`: `System.NotImplementedException` en `TerrainGrid.Column` y `TerrainGrid.FillStrata`.
- `FillFromTop_OutsideThePile_IsRefused` y `FillStrata_BeyondTheMap_AreRefused`: `Assert.Throws() Failure: Exception type was not an exact match` (llega `NotImplementedException`).
- `FillRowThatDoesNotFitTheTerrain_IsRefused` (4 casos): `Assert.Throws() Failure: No exception was thrown`.
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln`: Simulation 4817/4817 y Presentation 605/605. `dotnet build` con 0 avisos y `dotnet format --verify-no-changes` limpio.

## Desviaciones
- Soak aplazado: no existe SimCli.
- `FillStratumRow` va dentro de `FillStrata.cs` (no en un archivo propio) para que `ChunkRows.cs` quepa en los 6 archivos; se añade `InitialTerrain.cs`, que no estaba en la lista.
- No se usa `ChildTable` de `Entities`: su padre 0 significa «ninguno» y la celda 0 existe.
- El trozo es `TerrainChunk` (el de la historia 003), no el `ChunkIndex` que propone ADR-0008.

## Decisiones propias
1. `[PREGUNTA: aplicada la recomendada]` La fila no guarda posición: dentro de una celda, el orden de alta es de abajo arriba; «otro orden» del criterio 4 es el orden entre celdas.
2. `[PREGUNTA: aplicada la recomendada]` Los estratos iniciales entran por `InitialTerrain.FillStrata`, opcional y vacío por defecto.
3. `[PREGUNTA: aplicada la recomendada]` Se rechazan al construir las filas fuera del mapa, con espesor ≤ 0 o con un sustrato sin ID.
4. `[PREGUNTA: aplicada la recomendada]` Los estratos iniciales iguales y contiguos no se fusionan; la fusión al apilar es de la historia 005.
5. La lectura por trozo (`ITerrainReader.FillStrata`, `ChunkRows`) entra aquí: ADR-0008 la define y ninguna otra historia la recoge.
6. La rejilla sigue sin guardar los IDs de sustrato (TD-328): la columna no los necesita.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS · Autorrevisión (misma sesión que implementó, sin revisor aparte) · Archivos: los de «Archivos»
Build, formato y tests OK · ADR-0008 conforme · Arquitectura limpia · TDD: test (8900cdb7) antes que feat (e491de24), refactor aparte (2988cb59) · Cambios obligatorios: ninguno.
1. `FillStrata.Push` inserta en su sitio: filas iniciales dadas con las celdas desordenadas cuestan tiempo cuadrático — Consecuencia: carga lenta si la generación entrega muchos afloramientos desordenados; en orden de celda es lineal — Propuesta: deuda (disparador: la historia de generación que escriba los afloramientos).
2. Dos filas iniciales iguales y contiguas quedan sin fusionar, y la historia 005 fusiona al apilar — Consecuencia: dos caminos podrían dar el mismo terreno con filas y hash distintos — Propuesta: arreglar en la historia 005 (decidir si la fusión vive en `Push`).

## Dependencias
- Depende de: historia 003
- Desbloquea: historias 005, 010 y 011

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado (autorrevisión; ver «Revisión de código»).

## Notas de cierre
**Cerrada**: 2026-12-11 (sesión `cierre-rejilla`, sin usuario delante; el cierre lo pidió el usuario) · **Veredicto**: COMPLETE WITH NOTES · **Criterios**: 5 de 5 (el de rendimiento, por construcción y sin medición) · **Evidencias**: `StrataColumnTests`; `dotnet build TheGrass.sln` sin avisos, 5325 tests de Simulation y 627 de Presentation en verde, `dotnet format --verify-no-changes` limpio; test (`8900cdb7`) antes que feat (`e491de24`), refactor aparte (`2988cb59`).
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, autorrevisión (la misma sesión que implementó) · **Captura revisada por**: N/A
**Desviaciones**:
- Soak aplazado: no existe SimCli (decisión del usuario, 2026-12-04).
- Aviso: los estratos iniciales iguales y contiguos quedan en dos filas y al rellenar se fusionan, así que el mismo terreno puede tener filas distintas según el camino, contra ADR-0008 D9 («mismas filas y mismo hash»). La historia 005 fusiona solo al rellenar. Hoy nada escribe estratos iniciales ni calcula el hash de la rejilla: TD-343.
- Las dos sugerencias de la revisión quedan como deuda: TD-342 (la 1) y TD-343 (la 2).

## Decisiones fuera del diseño
Pendientes de confirmar por el usuario; conservan su marca en «Decisiones propias» y no bloquean el cierre.
- Dentro de una celda, el orden de alta de las filas es de abajo arriba (decisión 1; `FillStratumRow`).
- Los estratos iniciales entran por `InitialTerrain.FillStrata`, opcional y vacío por defecto (decisión 2).
- Se rechazan al construir las filas fuera del mapa, con espesor ≤ 0 o con un sustrato sin ID (decisión 3; `TerrainGrid`).
- Los estratos iniciales iguales y contiguos no se fusionan (decisión 4; TD-343).
