# Revisión previa: sesion/r999-088d4 (historia herramientas 088d4, los muros levantados leídos de la publicación)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1000-previa-r999 (solo lectura, Opus) · **Diff**: `main...sesion/r999-088d4` (`18071f2c5` test → `a41b89e99` feat → `5656079d0` test → `c14b0698c` docs)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-27, commit `a8dd87733`): el hallazgo 1 queda arreglado; el diff solo toca `BuiltWalls.Take` y la ficha, sin cambio observable, con los 18 tests de `BuiltWalls` en verde.

El único hallazgo es menor, de una línea, y cabe en la vía corta. Es el mismo punto que cuenta como deuda solucionable.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre los dos archivos de producción: sin hallazgos. `comprobar-historia.ps1`: sin problemas. `git diff --check`: limpio.
- `comprobar-deuda.ps1 -Rama`: solo TD-479, por carpeta. Su disparador (un lector de la simulación con `Span<T>`) no se cumple.
- La batería no se ha repetido: la cita la ficha.

## Hallazgos
1. **[MENOR] Tras una publicación nueva con los mismos muros, el atajo por referencia deja de servir.**
   - **Dónde**: `src/Presentation/Tools/BuiltWalls.cs:43-46`.
   - **Qué pasa**: cuando el contenido es igual pero el array es otro, `Take` sale sin guardar el array nuevo en `_walls`. `walls == _walls` ya no vuelve a cumplirse.
   - **Escenario**: hay una presa terminada y cambia un acopio. `EarthworksPublisher` publica otro `PublishedEarthworks` con otro array `Walls`. Desde ahí, cada publicación compara todas las secciones, hasta que cambie un muro. Además se retiene el array antiguo.
   - **Medida** (Release, 5.000 secciones): unos 14 µs por llamada, frente a 0,005 µs con el mismo array. No reserva memoria en ninguno de los dos casos y el resultado es correcto; solo se pierde el atajo.
   - **Arreglo**: si el contenido es igual, asignar `_walls = walls` y salir sin tocar `_runs`. No cambia el comportamiento observable: basta con los tests de `BuiltWalls`.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| 1. Recorridos sobre `Line`, lista vacía | Cumple. El test usa una línea que no pasa por el centro de la celda y comprueba la coronación (12,5 m). |
| 2. Unión, quiebro, hueco, 30° | Cumple. Hay tests con trozos desordenados, otro encargo, otra coronación, hueco, muro cerrado y bifurcación. |
| 3. Sección sin `Line` | Cumple. Cuatro orientaciones, en una celda con fila y columna distintas de 0. |
| 4. Demolida, sin `PublishedEarthworks`, mismo objeto | Cumple. El test de memoria mide el camino de la comparación por contenido, que es el caro. |
| 5. Entrega antes de devolver | Cumple. El test mira los recorridos en el momento de `Release`. |

**Prueba añadida por el revisor** (programa desechable contra la DLL de Release de la rama): 20.000 redes al azar en una malla de 3 × 3, con orden y sentido de los trozos al azar. 11.350 tenían bifurcaciones y salieron 2.467 recorridos cerrados. En todas:
- cada trozo sale exactamente una vez;
- ningún recorrido atraviesa una bifurcación;
- ningún recorrido abierto se corta donde solo se juntan dos trozos.

## Lo comprobado sin hallazgo
- **Extremos exactos**: comparar `Mm2` por igualdad es válido. `WallStretch.Share` calcula el punto común de dos trozos vecinos con la misma fórmula, y el primero y el último caen en `From` y `To`.
- **Trozos sin longitud**: romperían la cuenta de extremos, pero no llegan. `HasAPieceForEach` los rechaza al confirmar y al cargar (050c).
- **Orden**: sale del de las secciones publicadas (`GroupBy` conserva el de aparición); el diccionario nunca se recorre.
- **Memoria por fotograma en `ValleyTerrainFeed`**: `Shared<T>()` devuelve un `ReadOnlySpan` sobre lo ya guardado y `Apply` no reserva si los muros no cambian. Sin publicación no se llama. Al cambiar los muros se reserva una vez.
- **Vida de los datos**: `BuiltWalls` guarda un `ImmutableArray` de valores, no la publicación ni un búfer reutilizable. Puede leerse después de `Release`.
- **Publicaciones fusionadas**: `earthworks[^1]` es el mismo criterio que usa `TakeRoads`.
- **Arquitectura**: los tres tipos nuevos de `ArchitectureTests` son valores publicados y se admiten uno a uno. Sin Godot.

## Constructor de 6 parámetros
Excepción aceptada. El umbral de 4 es orientativo y admite justificación; el constructor ya tenía 5. El nuevo es opcional, los tests lo pasan por nombre y `ValleyView.cs:185` no cambia. Si llega un séptimo consumidor, conviene agruparlos.

## Las tres [PREGUNTA] aplicadas
1. **Un recorrido termina en una bifurcación**: correcta. Una polilínea no puede seguir dos ramas, y las tres acaban en el mismo punto, sin hueco.
2. **Un muro cerrado acaba en su punto inicial**: correcta. Sin repetir el punto faltaría el último paño.
3. **La sección sin `Line` mide `StepGeometry.LengthMm`**: correcta. El criterio pide un recorrido de una celda, y es el largo que `Walls.ReadRows` da a las secciones guardadas sin él. `StandingWall` no publica `LengthMm`, así que una sección oblicua sin línea sale con el largo de su orientación; solo afecta a guardados anteriores a la 050c.

Las tres son decisiones técnicas razonables; el usuario puede confirmarlas al cerrar la historia.

## Observaciones descartadas
- **`View` pasa a depender de `Tools`** (`ValleyTerrainFeed.cs:2`, primer caso): la ficha fija la ruta de `BuiltWalls.cs`, es el mismo ensamblado y ninguna regla lo prohíbe.
- **17 de los 18 fallos iniciales son `NotImplementedException`** y no una aserción: las firmas compilaban y el fallo de la entrega sí es por aserción. `comprobar-historia.ps1` lo da por bueno.

## Queda para otras historias (no es solucionable aquí)
- Crear `BuiltWalls` en el valle y dibujarlo: 088d4b, que lo recoge en sus criterios. Hasta entonces el muro sigue sin verse en el juego.
