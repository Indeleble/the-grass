# Historia 089b0: Un área que se cruza a sí misma se parte en piezas simples

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-27)
> **Capa**: Base (función pura de geometría)
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r954-089b0
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r952: recupera la 102, retirada el 2026-12-24, contra `5ef472044`)

## Contexto
**Origen**: M5 y M6 de `production/informes/revisiones/previa-r743-fichas-rejilla.md`. El área de Rellenar se dibuja como la forma trazada (D37) y un área cruzada se admite: hay que saber qué trozos cubre y cuánto mide. La usan la [089b1](historia-089b1-cada-trazo-de-terreno-sabe-con-que-se-dibujo.md) (superficie mínima) y la [089b3](historia-089b3-el-area-a-rellenar-se-dibuja.md) (dibujo).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 18 y «La rejilla nunca se ve» (D37). Sin CA propio en `pruebas.md`.
**Requisitos**: TR-trazado-007. **ADR**: ADR-0016 (aprobado), D2 y D5.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (`5ef472044`)
- `GridResolve.ShapeCells` (`src/Simulation/Geometry/GridResolve.cs:26`) rellena con la regla par-impar, «also for a polygon that crosses itself» (`:20-21`). `Predicates.Locate` (`src/Simulation/Geometry/Predicates.cs:38`) usa la misma regla: es la referencia de «dentro».
- `EarCutting` solo corta anillos simples (`src/Presentation/Tools/PlanPieceMesh.cs:320-325`); si no lo son, `PlanMesh.Failure` lo dice.
- `PieceSetBuilder.BorderOf` (`src/Presentation/Tools/TrenchMarks.cs:134-139`) quita del borde el lado que dos piezas recorren en sentidos opuestos.
- No hay ninguna función que parta un polígono por sus cruces.

## Criterios de aceptación
`SimplePieces.Of(polígono)` (nombre orientativo) devuelve anillos de `Mm2` que cubren exactamente lo que da la regla par-impar. Cada anillo es simple y gira como los de `StrokeBand.Outline` (producto vectorial positivo, `StrokeBand.cs:36`). Dos piezas no se solapan: se tocan en un punto o comparten lados enteros, con los mismos dos vértices y en sentidos opuestos. Los cortes van entre vértices del trazo o cruces.
- [x] CA-H089b0-1: un cuadrado y una L, en los dos sentidos, dan un anillo con los mismos vértices y el giro pedido. Test antes (la firma compila y devuelve vacío; falla `Assert.Single(pieces)`).
- [x] CA-H089b0-2 (pajarita): (0, 0), (20 m, 0), (0, 20 m), (20 m, 20 m) da dos triángulos que solo comparten (10 m, 10 m); suman 200 m².
- [x] CA-H089b0-3 (estrella de cinco puntas de un tirón): cinco triángulos; el pentágono central no está en ninguna pieza.
- [x] CA-H089b0-4 (hueco): (0, 0), (30 m, 0), (15 m, 40 m), (10 m, 5 m), (20 m, 5 m), (20 m, 15 m). Un solo cruce, en (10,4 m, 7,8 m). (16 m, 8 m) no está en ninguna pieza; (16 m, 3 m) está en exactamente una; las áreas suman 388,5 m² (450,5 − 62); todo lado que no está sobre el trazo lo tiene también otra pieza, en sentido opuesto.
- [x] CA-H089b0-5 (propiedad, sobre los casos 1 a 4): en una malla de puntos cada 500 mm, un punto a más de 2 mm de todo lado está en exactamente una pieza si `Predicates.Locate` lo da dentro, y en ninguna si fuera (los cruces se redondean al milímetro).
- [x] CA-H089b0-6 (degenerados): menos de tres vértices, todos en línea, vértices repetidos o un lado que vuelve sobre el anterior no lanzan excepción ni dan piezas de área cero.
- [x] CA-H089b0-7 (superficie): una segunda función da la superficie par-impar en mm² (`long`), suma de las piezas: 200 m² en la pajarita, donde la fórmula del polígono daría 0, y 388,5 m² en el caso del hueco.
- [x] CA-H089b0-8 (determinismo): la misma entrada da las mismas piezas en el mismo orden; ningún orden sale de recorrer un `Dictionary` o un `HashSet`.
- [x] El coste puede ser cuadrático en los lados (son clics del jugador); un comentario lo dice.

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/Geometry/SimplePieces.cs (nuevo)
- src/Simulation/Geometry/PlatformOutline.cs (refactor: `CutWhereTheyMeet`, el corte único, reutilizable y con los trozos repetidos)
- src/Simulation/Geometry/JunctionOverlap.cs (refactor: `Meet` reutilizable)
- src/Simulation/Geometry/StrokeBand.cs (refactor: `DoubleArea` reutilizable)

Tests: `tests/Simulation.Tests/Geometry/SimplePiecesTests.cs` (nuevo).

## Fuera de alcance
Usarla; cambiar `ShapeCells`; unir áreas que se solapan (101).

## Deuda
`comprobar-deuda.ps1` (r952): ninguna EXACTA. CARPETA `src/Simulation/Geometry/`: varias en «Espera», ninguna de partir polígonos; se repasa al empezar.

## Qué cambia en el hash, la huella y el soak
Nada: ningún proceso de la simulación la usa. Sin soak. Al tocar `src/Simulation`, el punto del día 1 12:00.

## Dependencias
Ninguna; puede ir en paralelo con todas. Desbloquea: 089b1 y 089b3.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SimplePiecesTests"` con la firma devolviendo vacío:
```
A_simple_area_is_one_ring_with_the_same_vertices_turned_as_the_drawing(name: "square", reversed: False) [FAIL]
   Assert.Single() Failure: The collection was empty
A_bow_tie_is_two_triangles_that_share_only_the_crossing [FAIL]
   Assert.Equal() Failure: Values differ  Expected: 2  Actual: 0
```
**Fallo inicial de los arreglos** de `previa-r954-089b0.md` (con tope de 30 s por trazo):
```
A_long_and_narrow_trace_is_cut_in_time (los dos trazos del informe) [FAIL]
   Still cutting after 00:00:30
Random_zigzags_along_a_narrow_strip_are_covered_by_well_formed_pieces (widthMm: 12 y 100) [FAIL]
   Still cutting after 00:00:30
A_crossing_half_way_between_two_millimetres_is_the_same_drawn_either_way [FAIL]
   Assert.Equal() Failure: Values differ  Expected: Mm2 { X = 3, Z = 3 }  Actual: Mm2 { X = 3, Z = 2 }
```
**Verde final** (2026-12-27, tras los arreglos, `d9cc08936`): rápidas (`Category!=Slow`): `Simulation.Tests` 10 771 en verde y 1 omitida; `Presentation.Tests` 2986 en verde. Lentas de `Geometry` en Release: 44 en verde. `dotnet format --verify-no-changes` sobre `Geometry`, limpio. SimCli `--seed 1 --days 1`: 12:00 `1622e6deff71784a` (el de referencia), 24:00 `1ba03d3a9faf04ae`.

**Arreglos de la revisión previa**:
- Serio: los lados se cortan una sola vez con `PlatformOutline.CutWhereTheyMeet`, que conserva los trozos repetidos para la regla par-impar. Los dos trazos del informe y 300 franjas al azar de 20 m × 12 mm, 100 mm y 1 m acaban a tiempo.
- Menor: el cruce es el de `PlatformOutline.CrossingOf`, igual en los dos sentidos del trazo; `Crossing` e `IsInside` vuelven a ser internos de `JunctionOverlap`.
- Menor: el test del hueco afirma que (10400, 7800) es el único vértice nuevo y que la superficie es exacta.

**Deuda**: `comprobar-deuda.ps1` sin ninguna EXACTA; de las CARPETA, ningún disparador cumplido.

**Decisiones propias**:
- Nombres `SimplePieces.Of` y `SimplePieces.AreaSquareMm` (no `AreaMm2`, que se confunde con el tipo `Mm2`).
- Un trazo que no cubre nada, también con menos de tres vértices, da una lista vacía.
- La superficie en mm² se redondea hacia abajo (puede haber medio milímetro cuadrado).
- Un anillo conserva los vértices en línea recta: son los de los lados compartidos.
- El corte de una cara con hueco es la primera diagonal válida en el orden de sus vértices, no la más corta: la forma de las piezas no la fija la ficha.
- El primer trazo del informe, más fino que un milímetro, da una lista vacía: redondeados, sus lados se recorren dos veces.
- Coste: cuadrático; cúbico si se cruzan casi todos los lados o, en el peor caso, al atar una parte suelta (solo con lados recorridos de ida y vuelta). Lo dice el comentario de la clase.

## Revisión de código
Repaso propio de la sesión que la escribió (2026-12-27), **no independiente**. La revisión previa independiente (r956, `previa-r954-089b0.md`) encontró un defecto serio y dos menores, arreglados en la rama; falta su repaso. Comprobado además con 300 trazos al azar, 2000 de pocos milímetros (redondeo) y 3 de 30 lados en el mapa de 4 km.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

**Decidido por el usuario el 2026-12-27:** las siete recomendadas del relleno (confirmar desde cualquier subherramienta; el plano rechazado avisa al momento y vuelve al terminar o descartar el relleno; no cambia de subherramienta; cada área conserva su altura; la siguiente empieza a la de la anterior; línea fina hasta el cursor tras el primer clic; escribir la cota, cuentagotas, rectángulo y muro, para después). Las `[PREGUNTA: aplicada la recomendada]` sobre ellas quedan resueltas.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
