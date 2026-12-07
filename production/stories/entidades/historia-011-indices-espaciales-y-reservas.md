# Historia 011: Índice por trozo, búsqueda del más cercano, índice por clave y memoria de trabajo

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-entidades-011
> **Versión del manifiesto**: 2026-12-07e
> **Última actualización**: 2026-12-07 (/story-done)

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), consultas por posición; `docs/10-sistemas/produccion/recoleccion/especificacion.md` (estado: aprobado), regla 6
**Pruebas**: criterios de validación 1, 2 y 9 de ADR-0015
**Requisitos**: TR-veg-001 (índice espacial), TR-rec-004, TR-alm-003, TR-ltrans-001 y TR-proc-006 (solo el mecanismo; su uso se cierra en la épica de cada sistema)
**ADR**: ADR-0015 — Índices espaciales, reservas y asignación a escala (estado: aprobado), D1, D2, D8 y D9; ADR-0006 (estado: aprobado), D3 y D6
**Resumen del ADR**: índice por trozo de 16 × 16 celdas con los ids en orden ascendente; búsqueda por anillos cuyo ganador es el mínimo de (distancia² en mm², id); índices por clave que el dueño marca y refresca en un punto fijo; búferes de trabajo reutilizados por paso. Todo es derivado: fuera del hash y del guardado, con su constructor desde cero.
**Versión del ADR**: ADR-0015 2026-12-07 · ADR-0006 2026-12-01
**Ensamblado**: Simulation (`TheGrass.Simulation.Indexing`)
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo índice es derivado, con constructor desde cero y test «reconstruido = incremental»; ids ascendentes por trozo, nunca filas; clave total que acaba en id y distancias al cuadrado en `long`.
- Prohibido: recorrer `Dictionary`/`HashSet`; elegir por orden de visita o con tolerancias; copiar en un índice datos de elegibilidad de otro sistema.
- Límite: 0 bytes gestionados por paso en régimen estable.

## Criterios de aceptación
- [x] CA-E011-1: GIVEN un índice por trozo WHEN recibe secuencias aleatorias (semilla fija) de altas, bajas y cambios de trozo THEN `InChunk` devuelve en cada trozo los mismos ids, en orden ascendente, que un índice construido desde cero, y `CountIn` coincide. Dar de alta un id que ya está, o quitar o mover uno que no está en ese trozo, lanza `InvalidOperationException`; un trozo fuera del rango, `ArgumentOutOfRangeException`.
- [x] CA-E011-2: GIVEN candidatos al azar, con empates de distancia y con filtro WHEN se busca el más cercano por anillos THEN el ganador es el de la búsqueda exhaustiva (mínimo de distancia² en mm² y, en empate, menor id), también cuando está en un anillo posterior al del primer candidato hallado; sin candidatos que pasen el filtro devuelve `false` y `default`.
- [x] CA-E011-3: GIVEN un índice por clave WHEN se marcan ids (alta, cambio de clave o baja) y se refresca THEN `Keys` queda ordenado e igual al construido desde cero; solo se pide la clave de los ids marcados, en orden de id; un refresco sin marcas no llama a la fuente.
- [x] CA-E011-4: GIVEN la memoria de trabajo ya dimensionada WHEN se repiten 1.000 ciclos de `Reset`, `Rent`, búsqueda y refresco THEN el hilo no reserva memoria gestionada; `Rent` de una longitud negativa lanza `ArgumentOutOfRangeException` y `Rent(0)` devuelve un span vacío.
- [x] Determinismo: el resultado no depende del orden en que se dieron de alta o se marcaron los ids.
- [x] Rendimiento: se anota el coste de la búsqueda y del refresco; el presupuesto conjunto (0,5 ms p99) se mide cuando existan sus consumidores.

## Notas de implementación
- Nombres de partida, de «Interfaces» de ADR-0015: `ChunkIndex<TId>`, `NearestSearch` con `ICandidateFilter<TId>`, `KeyedIndex<TKey, TId>` con `IKeySource<TKey, TId>`, `StepScratch<T>`.
- El índice no conoce las tablas ni la rejilla: quien posee la posición llama a `Add`, `Remove` y `Move` (ADR-0015 D1); el número de trozos y su lado en mm llegan al construirlo. `[PREGUNTA: aplicada la recomendada: sin esperar a la épica de la rejilla; el lado del trozo lo pasa quien construye el índice]`
- La búsqueda recibe la posición de cada candidato por el filtro, en `Mm2`; termina solo cuando ningún trozo sin visitar puede mejorar al mejor.
- Contadores por trozo y zona, «pista de anillo vacío» y búsqueda sobre celdas: con su primer consumidor.
- Carpetas nuevas `src/Simulation/Indexing/` y `tests/Simulation.Tests/Indexing/` (el espacio de nombres lo fija ADR-0015): piden permiso del usuario.
- `[PREGUNTA: aplicada la recomendada: las reservas (D3) se separan en la historia 017; esta se queda con D1, D2 y D9 y conserva su nombre de archivo]`
- `[PREGUNTA: aplicada la recomendada: los tipos de excepción de CA-E011-1 y 4, que ADR-0015 no fija]`

## Fuera de alcance
- Tablas de reservas (historia 017).
- Reglas de asignación y cobertura (épica de trabajo, sin crear) y todo lo de ADR-0028.
- Procesos `storage.indexes` y `resources.indexes` (cada dueño).

## Archivos
- src/Simulation/Indexing/ChunkIndex.cs
- src/Simulation/Indexing/NearestSearch.cs
- src/Simulation/Indexing/KeyedIndex.cs
- src/Simulation/Indexing/StepScratch.cs
- tests/Simulation.Tests/Indexing/ChunkIndexTests.cs
- tests/Simulation.Tests/Indexing/KeyedIndexTests.cs
- tests/Simulation.Tests/Indexing/NearestSearchTests.cs
- tests/Simulation.Tests/Indexing/StepScratchTests.cs
- tests/Simulation.Tests/Indexing/IndexingFakes.cs
- tests/Simulation.Tests/Indexing/IndexingPerformanceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Indexing/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~Simulation.Tests.Indexing"`, con solo las firmas:
```
Con error TheGrass.Simulation.Tests.Indexing.StepScratchTests.Rent_Zero_ReturnsAnEmptySpan
   System.NotImplementedException : The method or operation is not implemented.
Con error TheGrass.Simulation.Tests.Indexing.KeyedIndexTests.Refresh_WithoutMarks_DoesNotCallTheSource
   System.NotImplementedException : The method or operation is not implemented.
Con error TheGrass.Simulation.Tests.Indexing.ChunkIndexTests.Constructor_NonPositiveSize_Throws(chunksX: 1, chunksZ: 1, chunkSideMm: 0)
   Expected: typeof(System.ArgumentOutOfRangeException) · Actual: typeof(System.NotImplementedException)
Con error! - Con error: 41, Superado: 0, Omitido: 0, Total: 41
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: Simulation 2953 pasan, Presentation 442 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK.
- CA-E011-1: `ChunkIndexTests` · CA-E011-2: `NearestSearchTests` · CA-E011-3: `KeyedIndexTests` · CA-E011-4: `StepScratchTests` · Determinismo: los tres primeros comparan con órdenes barajados.

**Coste** (`IndexingPerformanceTests`, explícito; Release, `DOTNET_TieredCompilation=0`, portátil; mapa de 4 km, 15.625 trozos):

| Búsqueda | mediana | p99 |
|---|---|---|
| 100 entidades, todas elegibles | 0,8 µs | 3,7 µs |
| 10⁵ entidades, todas elegibles | 0,9 µs | 1,7 µs |
| 10⁵ entidades, 1 de cada 100 elegible | 2,8 µs | 13,7 µs |
| 10⁵ entidades, ninguna elegible | 1,38 ms | 2,20 ms |

| Refresco (entradas / marcas) | mediana | p99 | antes del refactor (p99) |
|---|---|---|---|
| 300 / 10 | 1,7 µs | 2,1 µs | 2,6 µs |
| 3.000 / 10 | 8,6 µs | 11,3 µs | 78 µs |
| 3.000 / 1.000 | 140 µs | 188 µs | 5,1 ms |
| 10⁵ / 100 | 288 µs | 463 µs | 20 ms |

**Soak**: aplazado, no existe SimCli (decisión del usuario, 2026-12-04). Nada de lo nuevo es estado ni tiene consumidor todavía.

## Desviaciones
- `NearestSearch` recibe el origen en `Mm2`, no en el `CellPoint` de «Interfaces» de ADR-0015 (no existe; los nombres del ADR son provisionales).
- `ChunkIndex`, `NearestSearch` y `KeyedIndex` piden además `IEquatable<TId>`, para consultar `HashSet` y `Dictionary` sin reservar memoria.
- La sesión reclamó además este archivo de historia: no estaba en los reclamos y el hook impedía actualizarlo.

## Decisiones propias
- `[decisión del usuario, 2026-12-07: confirmada la recomendada: «dar de alta un id que ya está» (CA-E011-1) falla en cualquier trozo, no solo en el mismo]` (`ChunkIndex.Add`).
- `[decisión del usuario, 2026-12-07: confirmada la recomendada: el «constructor desde cero» es la API pública (índice nuevo y Add o MarkDirty de todo), sin fábrica aparte]`.
- `[decisión del usuario, 2026-12-07: confirmada la recomendada: Rent devuelve el span puesto a cero]` (`StepScratch.Rent`).
- Mover un id a su propio trozo no hace nada, pero exige que esté en él.
- Los trozos se numeran por filas (`z × ChunksX + x`, ADR-0008 D1); un origen fuera del mapa vale.
- El refresco fusiona los cambios en una lista de reserva y las intercambia (dos copias de las claves en memoria).

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/Indexing/*`, `tests/Simulation.Tests/Indexing/*`
Hecha por la misma sesión que implementó, sin contexto limpio ni subagentes (lo pedía el encargo). Comprobaciones OK · ADR conforme (dos desviaciones menores, arriba) · arquitectura limpia · TDD OK · Godot N/A · testable.
1. Una búsqueda sin ningún candidato elegible recorre todo el mapa (1,4 a 2,2 ms con 10⁵ entidades) — Consecuencia: un consumidor que la repita por colono rompe los 0,5 ms p99 — Propuesta: deuda (disparador: primer consumidor de `NearestSearch`, que trae los contadores por trozo y la pista de anillo vacío de ADR-0015 D1).
2. Los ids de tabla (`SettlerId`) no implementan `IComparable<TId>`, que los índices piden — Consecuencia: el primer consumidor tiene que añadirlo a su id (no compila sin él) — Propuesta: deuda (disparador: primer consumidor; decidir entonces si lo exige `IEntityId`).
3. `KeyedIndex.Refresh` perdería una marca hecha desde dentro de `IKeySource.TryGetKey` — Consecuencia: ninguna con fuentes que solo leen; una que marque dejaría el índice atrasado sin error — Propuesta: descartar, salvo que aparezca una fuente que escriba.

Resolución (usuario, 2026-12-07): 1 → TD-136 · 2 → TD-137 · 3 → descartada mientras las fuentes de claves solo lean, sin deuda.

## Dependencias
- Depende de: production/stories/entidades/historia-006-indices-derivados.md (Hecha)
- Desbloquea: historia 017 de esta épica; `production/stories/geometria-compartida/historia-017-indice-por-trozo-de-la-red.md`; `production/stories/recursos-y-materiales/historia-016-indices-de-existencias-y-reservas.md`

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 6 de 6 (el presupuesto conjunto de 0,5 ms p99 se mide con sus consumidores) · **Desviaciones**: soak aplazado porque no existe SimCli (decisión del usuario); las de «Desviaciones» · **Evidencias**: `tests/Simulation.Tests/Indexing/`; al cerrar, build sin warnings, 2953 tests de Simulation y 442 de Presentation en verde, formato OK
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las tres confirmadas en «Decisiones propias» · se quedan, 2026-12-07.
- Mover a su propio trozo no hace nada y numeración de trozos por filas (`ChunkIndex`) · anotadas en «Decisiones propias».
