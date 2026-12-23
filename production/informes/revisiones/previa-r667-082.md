# Previa r667-082: historia 082 (self_overlap y nodo X al cruzar por un vértice)

Revisor: r675-previa-082 (solo lectura, sin dotnet) · 2026-12-22 · diff `main...sesion/r667-082` (4 commits, `650cc76e..030a98e8`)

Filtro sin modelo: `comprobar-premisas.ps1 -Rama sesion/r667-082` → sin hallazgos. `comprobar-deuda.ps1 -Rama sesion/r667-082` → ninguna EXACTA; las CARPETA de `Roads/` y `Geometry/` son de otros archivos y esta historia no cumple sus disparadores.

## Lo comprobado
- **TDD**: el commit `test` va antes que `feat`. El fallo inicial anota aserciones reales para CA-1, CA-2 y CA-3. CA-4 pasa desde el principio y está declarado como guarda de no regresión.
- **Enteros**: `Predicates.Crosses` decide con `CompareAngularOrder` (aritmética entera `checked`). `IsBetween` cubre bien el sector que da la vuelta por el este. `AxisSelfOverlap` sigue con dobles y `RoundingMm`, como antes.
- **Límites**: `AroundOnChord` solo lee `chord-1` y `chord+2` cuando el punto es un vértice interior, porque los extremos se descartan antes. Eso cubre también el eje cerrado.
- **Contacto a ≤ 1 mm**: el `return true` temprano arregla el caso que ya fallaba antes. Con `nearer ≤ 0`, `nearer²` se volvía positivo e `IsNearer` daba un «más cerca» falso.
- **Lazo cerrado**: `IsAtAnEnd` lo excluye (CA-4), y r434 n1/n2 siguen verdes en `RoadPlanPiecesTests`.
- **Cruces rasantes**: las filas de `RowScan` solo se unen por nodos de curva (`RoadPlanEvaluator.cs:410`), nunca por un nodo X, así que un cruce rasante cerca de un vértice no da un `self_overlap` falso entre tramos distintos. Si la línea corta la esquina a menos de 1 mm de B, los dos cruces se redondean a B. `Crosses` da entonces false, pero el vértice queda sobre la cuerda y `AxisSelfOverlap` lo rechaza: se avisa, no se dibuja roto.
- **3.er archivo** (`Predicates.cs`): está justificado, porque `SectionResolver` ya pasaba de 300 líneas. Son 3 de producción, por debajo de 5. El predicado es general y está bien situado en `Geometry`.
- **CA-3 con `OfAnotherCause = [149]`**: no debilita el criterio. `SequenceEqual` exige exactamente esa lista: un fallo nuevo, o arreglar el 149, hace fallar el test, y el criterio lo prevé («lo anota con su semilla»). Parece un defecto previo: la secuencia de `Random(82)` no depende del código, el 149 es un cruce entre los interiores de dos cuerdas (eso ya hacía nodo X en `main`) y la causa, la escuadra de la unión en X, está en código que esta rama no toca. No lo he ejecutado (sin dotnet), así que «ya fallaba en `main`» queda como dato de la sesión.
- **Propuesta para el trazo 149**: de acuerdo con hacer una historia `Lista` aparte. Sugerencias:
  - El caso mínimo es el trazo 149, reducido si se puede a 4 puntos.
  - El criterio es que `OfAnotherCause` quede vacío.
  - Hace falta una `[PREGUNTA]` previa sobre la conducta esperada: rechazarlo (la huella de la unión en X invade la franja del mismo tramo, un motivo nuevo o `self_overlap` extendido) o recortar la escuadra. Recomendado: rechazarlo, como «no hay sitio» en las uniones. Es la causa «corte de unión» que la ficha ya preveía. No es TD-442 (una calzada que atraviesa otra unión).

## Hallazgos
- **M1 (medio): el arreglo `387894ec` no tiene test.** Está en `src/Simulation/Roads/SectionResolver.cs:192-194`, en `PassesAcross`.
  - El defecto que arregla: con `Crosses` aplicado a todo cruce, un cruce rasante entre los interiores de dos cuerdas, cuyo punto se redondea fuera de ambas, podía quedarse sin nodo. Es justo el falso negativo de «cruces rasantes» que pide la historia.
  - El commit solo toca `src/` y ningún test lo reproduce. Si un refactor vuelve a aplicar la prueba angular a todos los cruces, toda la batería sigue verde y el nodo X se pierde sin aviso.
  - Arreglo: un test que falle con la versión de `bb12a75c`, por ejemplo dos cuerdas a pocos grados cuyo cruce redondeado cae a 1 mm de una de ellas, que compruebe que sale el nodo X.
- **m1 (menor): `Predicates.Crosses` no tiene tests propios.** Está en `src/Simulation/Geometry/Predicates.cs:90-116`. Solo lo cubre el caso CA-2, un giro de 90° en B. Sin probar quedan:
  - el sector reflejo (`Before > After`, la rama `||` de `IsBetween`);
  - el lado colineal con un rayo (`IsAlong`);
  - el toque sin cruce;
  - la vuelta atrás (`CompareAngularOrder == 0`);
  - un lado que es el propio punto.

  Es un predicado exacto y reutilizable de `Geometry`: conviene una teoría pequeña en `tests/Simulation.Tests/Geometry/`.
- **m2 (menor): la contrapartida de `IsAtAnEnd` no está fijada.** Está en `src/Simulation/Roads/AxisSelfOverlap.cs:98` y `:116-118`.
  - Pasa cuando el extremo del trazo cae a ≤ 1 mm de un vértice propio interior (la esquina de un «P» cerrado en su codo).
  - Entonces no da `self_overlap`, y `SectionResolver` tampoco pone nodo (`at != _axis[^1]`). La ficha dice que antes pasaba lo mismo, pero ningún test fija esa conducta, y no está comprobado si la malla sale entera o da «not a simple polygon» como `cami_01`. Con el imán (042→046) el caso se vuelve alcanzable.
  - Arreglo: añadir a CA-3 una tanda «extremo sobre un vértice propio», o un test que fije la conducta actual. Si rompe la malla, se anota en la historia del 149 o en una propia.
- **m3 (menor): no consta la duración de CA-3.** Afecta a `tests/Presentation.Tests/Tools/PlanLoopsDrawnWholeTests.cs:31`. La ficha no da el tiempo de los 200 trazos, así que no se puede comprobar si debería llevar `[Trait("Category", "Slow")]` (regla de los más de 10 s). Arreglo: anotar el tiempo medido en Evidencias, o etiquetarlo.

Sin otros defectos. Lo pendiente que no es hallazgo: la captura del lazo de `cami_01` (sin ventana) y CA-5 (el plano del usuario).

## Repaso de los arreglos (r678-repaso-082, 2026-12-23, solo lectura, sin dotnet)
Commits `10fa37bb..3ddbccec` sobre `030a98e8`; solo se ha mirado lo cambiado.
- **M1 cerrado**: `StrokeCrossingItselfAtAGrazingAngleBetweenTwoChords_HasANodeXThere` fija el nodo X de un cruce rasante redondeado fuera de las dos cuerdas, con la premisa comprobada (`Orientation != 0` en ambas). La ficha anota que revertir `387894ec` da `Expected: 4 Actual: 2`.
- **m1 cerrado**: `PredicatesCrossesTests` (13 casos) cubre cruce recto, sector menor y reflejo, toque, lado a lo largo de un rayo, vuelta atrás, lado nulo y simetría.
- **m2 cerrado**: `IsThroughAnEnd` exige que el extremo cercano sea extremo del eje o vecino del vértice; junto a cualquier otro vértice es contacto. Revisado el eje cerrado (CA-4: sigue excluido por `end == 0`/`^1`) y el caso del trazo que acaba sobre su vértice (lo detecta el par con vértice = último punto y cuerda que lo contiene). Tests de fallo inicial y de premisa (`EndOnItsOwnVertex_IsWithin…`), más malla entera en `PlanLoopsDrawnWholeTests`. Sin cambios de contrato: sigue usando `RoundingMm`.
- **m3 cerrado**: duración anotada (212 ms), sin `Slow`.
- Evidencias: rápidas de la solución verdes, lentas de Roads y Geometry 28 superadas, hash del día 1 12:00 `b8dd4e089ab7259d`. No lo he ejecutado: son datos de la sesión.

Veredicto: APROBADA
Hallazgos abiertos: 0
