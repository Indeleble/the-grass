# Historia 017: Índice por trozo de la red y candidatos para el punto del eje

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-geometria-017
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), pilares y uniones junto a un camino
**Pruebas**: criterios de validación 1 y 2 de ADR-0015
**Requisitos**: TR-cam-008 (búsqueda de pilares junto a un camino)
**ADR**: ADR-0015 (estado: aprobado), D1; ADR-0016 (estado: aprobado), D10; ADR-0008 (estado: aprobado), D6
**Resumen del ADR**: los tramos de la red usan la lista por trozo de ADR-0008 D6, sin otra estructura; el índice acota candidatos y `ClosestPointOnAxis` decide en milímetros; el índice es derivado y reconstruido = incremental.
**Versión del ADR**: ADR-0015 2026-12-07 · ADR-0016 2026-12-02 · ADR-0008 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: índice derivado con «reconstruido = incremental»; clave total que acaba en id.
- Prohibido: recorrer toda la red para una consulta con índice.
- Límite: sin presupuesto propio; el del imán y los pilares se mide en la herramienta de caminos.

## Criterios de aceptación
- [x] CA-GEO017-1: GIVEN polilíneas muestreadas al azar (semilla fija) WHEN se dan de alta THEN cada tramo está en todos los trozos que toca su eje y en ningún otro, incluido un eje sobre el borde entre dos trozos y uno que cruza una esquina. — `RandomSampledAxes_AreInEveryChunkTheyTouchAndInNoOther`, `AxisAlongTheBorderOfTwoChunks_IsInBoth`, `AxisThroughACorner_IsInTheFourChunksThatShareIt`
- [x] CA-GEO017-2: tras altas, cambios y bajas aleatorias, el índice es igual al construido desde cero. — `RandomChanges_LeaveTheSameIndexAsBuildingItFromScratch`
- [x] CA-GEO017-3: GIVEN un punto y un radio en mm THEN el tramo más cercano hallado con el índice es el mismo que recorriendo toda la red (empate: menor id), y sin ninguno dentro del radio no hay resultado. — `NearestWithTheIndex_IsTheNearestOfTheWholeNetwork`, `EquallyCloseStretches_TheLowerIdWins`, `StretchInAnotherChunk_IsFoundUpToTheRadiusIncluded`
- [x] Determinismo: independiente del orden de alta. — `OrderOfAddition_DoesNotChangeTheIndex`

## Notas de implementación
- Reutiliza `ChunkIndex<TId>` de entidades 011; no crea otra estructura.
- Decidido (2026-12-08): se indexa por el eje, no por el ancho; quien consulta suma el medio ancho al radio.

## Fuera de alcance
- La red de caminos como estado y su evaluador (épica de caminos); el imán (Presentación); canales (obras hidráulicas).

## Archivos
- src/Simulation/Geometry/NetworkChunkIndex.cs
- tests/Simulation.Tests/Geometry/NetworkChunkIndexTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
```
dotnet test TheGrass.sln --filter "FullyQualifiedName~NetworkChunkIndexTests"
Con error ...NetworkChunkIndexTests.RandomSampledAxes_AreInEveryChunkTheyTouchAndInNoOther
Con error ...NetworkChunkIndexTests.NearestWithTheIndex_IsTheNearestOfTheWholeNetwork
   System.NotImplementedException : The method or operation is not implemented.
Con error! - Con error: 27, Superado: 0, Omitido: 0, Total: 27
```
**Verde final** (lo rellena /dev-story):
```
dotnet test TheGrass.sln
Simulation.Tests: 3318 superados, 0 con error · Presentation.Tests: 491 superados, 0 con error
dotnet build: 0 advertencias · dotnet format --verify-no-changes: sin cambios
```

## Decisiones propias
- Decidido (2026-12-08): el trozo incluye sus bordes; un eje sobre un borde o por una esquina está en todos los trozos que lo comparten.
- Decidido (2026-12-08): un vértice fuera del mapa se rechaza (`ArgumentOutOfRangeException`) y el índice no cambia.
- Decidido (2026-12-08): `ChunkIndex<TId>` admite cada id en un solo trozo, así que la clave es el par privado (tramo `long`, trozo), sin `IEntityId<T>` ni tocar `ChunkIndex`.
- El índice da candidatos (`CandidatesNear`) y quien consulta llama a `AxisQueries.ClosestPointOnAxis`; no hay otro método de «más cercano».
- El índice guarda una copia del eje de cada tramo, para entregar los candidatos y no depender del búfer del que lo dio de alta.
- Alta repetida, o cambio o baja de un tramo que no está: `InvalidOperationException`, como `ChunkIndex`.

## Desviaciones
- Soak aplazado: no existe SimCli (decisión del usuario).
- Ruta de test corregida de `Geometria/` a `Geometry/`.
- Sin subagentes (ahorro de tokens): implementó y revisó la misma sesión.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: NetworkChunkIndex.cs, NetworkChunkIndexTests.cs
1. `CandidatesNear` reserva memoria en cada consulta (conjunto, iterador y arreglo) — Consecuencia: el imán, si consulta en cada fotograma, genera basura — Propuesta: deuda (disparador: primera historia de la herramienta de caminos, que mide imán y pilares).
2. Una cuerda recta larga en diagonal comprueba todos los trozos de su rectángulo envolvente (hasta el mapa entero); sin medir — Consecuencia: posible pico al cargar o editar tramos muy largos — Propuesta: deuda (disparador: la red de caminos como estado).
3. El índice copia la polilínea que el dueño de la red probablemente también guarde — Consecuencia: memoria doble de los ejes — Propuesta: deuda (disparador: la red de caminos como estado).
4. Un arco junto al borde cuya flecha salga del mapa hace que `Add` lance — Consecuencia: si el evaluador no lo rechaza antes, el comando falla al aplicarse — Propuesta: deuda (disparador: evaluador de caminos).

Las cuatro sugerencias pasan a deuda (2026-12-08): TD-165 a TD-168.

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-005-muestreo-de-arcos.md; production/stories/geometria-compartida/historia-009-punto-del-eje-mas-cercano.md; production/stories/entidades/historia-011-indices-espaciales-y-reservas.md
- Desbloquea: evaluador de caminos y pilares (épica de caminos, sin crear)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 4 de 4 (ninguno aplazado) · **Desviaciones**: soak aplazado porque no existe SimCli (decisión del usuario) · **Evidencias**: `NetworkChunkIndexTests`; tras traer `main`, 3318 tests de Simulation y 491 de Presentation en verde, build sin advertencias y formato sin cambios
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
Todas se quedan (2026-12-08).
- Se indexa el eje, no el ancho (`NetworkChunkIndex`).
- El trozo incluye sus bordes (`NetworkChunkIndex.Along`, `LineCrosses`).
- Un vértice fuera del mapa se rechaza y el índice no cambia (`NetworkChunkIndex.StretchOf`).
- Clave privada (tramo, trozo), sin `IEntityId<T>` (`NetworkChunkIndex.Entry`).
