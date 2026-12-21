# Revisión previa: sesión r523-065b (historia 065b)

> **Revisor**: sesión r524-previa-065b (solo lectura, Opus) · **Fecha**: 2026-12-21
> **Diff**: `main...sesion/r523-065b` (1c397b37..34f834af, 4 commits) · **Historia**: `production/stories/herramientas-de-trazado/historia-065b-el-corte-incompleto-del-plano-se-avisa.md`

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Raiz <worktree r523, HEAD 34f834af, limpio>`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r523-065b`: la rama no toca deuda abierta.
- Batería: no se ejecuta (solo lectura). Último registro `production/informes/baterias/2026-12-19-bateria-b.md` (PASS, cc04f63f); la ficha anota la rápida en verde en 6d1995db.

## Comprobado sin defecto
- TDD: `test` (1c397b37, con la firma `PlanMesh.Failure` siempre nula) → `test` (b1a690d5, el ocho nuevo) → `feat` (6d1995db). El Fallo inicial anota la aserción (`Assert.NotNull() Failure`), no «no compila».
- El segundo ocho sí atasca el corte (seguido a mano con `Cross` y `IsInsideOrOn` de `PlanPieceMesh.cs:326-333`): orejas A y B; se corta A (posición 0 en el empate a 208), luego F (277); quedan B, C, D, E, las cuatro reflejas → `_left = 4`, 2 triángulos de 4, `Complete = false`. Coincide con el comentario del test.
- El aviso: `DrawMesh` solo se llama al recoger una malla (`PlanDrawing.cs:78-80`), no en cada fotograma; se repite solo si cambia el texto y vuelve a nulo con una malla entera. El texto es idéntico al de `RoadToolNode.cs:99`.
- Firma de `EarCutting.Of`/`EarCutter.Cut`/`earsOf`: todos sus llamadores están en `PlanPieceMesh.cs` (`:57`, `:121`); ningún test llama al `Of` interno de 3 argumentos. No lanza: `Failure` es un dato.
- Caché: guarda `PlanEars` (inmutable, solo depende del anillo), así que una entrada sacada de `_kept`/`_used` dice el mismo fallo (test `…_AlsoFromTheCache`). Un trabajo cancelado lanza antes de `ToMesh` y descarta el `_failure` del constructor; no queda nada incoherente.
- Presentation: sin referencias a Godot; texto de diagnóstico en inglés, no lo ve el jugador.
- CA-H065b-2 sigue `[ ]`, pendiente de captura y con «qué debe mirar»; no se da por hecha.

## Hallazgos

### M1 (medio): el último triángulo girado se tira sin aviso, en contra de la letra de CA-H065b-1
`src/Presentation/Tools/PlanPieceMesh.cs:395-403`: `complete = _left <= 3` se fija antes de mirar el último triángulo. Si `Cross(...) < 0` (girado), no se añade y la malla sale con `n − 3` triángulos y `Failure` nulo. CA-H065b-1 dice «si `EarCutter.Cut` termina con **menos de `n − 2` triángulos**»; el paréntesis `_left > 3` es la causa que se conocía, no el criterio entero. La ficha («Decisiones propias») lo justifica por el paréntesis.
- **Escenario 1, la pajarita de 4 vértices** `(0,0),(10,10),(10,0),(0,10)` (en metros): se corta la oreja A; quedan B, C, D con `Cross(B,C,D) = −100` → 1 triángulo de 2, el lóbulo B-X-C sin relleno y sin aviso. Es el anillo no simple más sencillo.
- **Escenario 2, el primer ocho del test** (1c397b37: `(0,0),(4,0),(8,4),(8,0),(4,4),(0,4)` en metros): se cortan P0, P5 y P1 y quedan P2, P3, P4 con `Cross = −16` → **3 triángulos, no 4**. La explicación de la ficha («lo terminaba con 4 triángulos solapados») y el comentario de `tests/Presentation.Tests/Tools/PlanMeshFailureTests.cs:15-16` («is cut to the end, with triangles that overlap») son falsos: ese ocho no se corta entero; pierde su lóbulo horario igual que el segundo, solo que en el último paso.
- Un polígono simple nunca acaba en un triángulo girado (lo que queda tiene área positiva); con vértices alineados, como mucho plano. Así que el arreglo no da avisos falsos.
- **Arreglo**: test antes (la pajarita o el primer ocho dan `Failure` no nulo) y luego `complete = _left < 3 || (_left == 3 && Cross(...) >= 0)`: el plano (= 0) sigue contando como completo y el girado (< 0) avisa. Corregir el comentario del test y las líneas de la ficha («Corrección del test» y la decisión del último triángulo).

### m1 (menor, descartado): un fallo por malla nueva mientras se arrastra
`PlanDrawing.cs:155-163` compara el texto, que lleva el número de vértices: al arrastrar, cada malla con otro número da otro aviso. Es «una vez por malla», como pide la CA, y la misma regla que `RoadToolNode`. **Motivo del descarte**: lo pide el criterio y no se da por fotograma.

### Límite abierto (no es hallazgo)
Un anillo no simple que se corta con `n − 2` triángulos solapados sigue sin avisarse; la ficha lo dice y cumple la letra de CA-H065b-1 (no faltan triángulos). Tras M1, ese límite queda bien descrito. Para que siga siendo verdad, la ficha no debe poner el primer ocho como ejemplo.

## Repaso tras el arreglo (2026-12-21, `git diff 34f834af..9346b3ad`, 3 commits)
- **TDD**: `test` 22d31400 → `fix` 70fc499f → `docs` 9346b3ad. El Fallo inicial anota `Assert.NotNull() Failure: Value is null` en `BowTie` y `ShortEight` (2 de 11), la razón esperada; coincide con el seguimiento a mano de M1 (pajarita: 1 de 2 triángulos; ocho corto: 3 de 4).
- **Arreglo** (`PlanPieceMesh.cs:395-406`): `complete = _left < 3`, y con `_left == 3`, `complete = cross >= 0`. `Cross` es `long` exacto sobre milímetros enteros y `EarCutter` normaliza la orientación (`DoubleArea < 0` invierte, `:364`), así que un anillo simple dibujado en sentido horario no da aviso falso; lo que queda de un polígono simple antihorario tiene área ≥ 0: plano (alineados) cuenta como completo, girado avisa.
- **No regresión**: `ASimpleRing_GivesNoFailure` con L, peine, flecha cóncava, cuadrado con puntos medios alineados y triángulo; los cinco son antihorarios y cubren los casos pedidos. `ASimpleRing_GivesAllItsTriangles` conserva el recuento de la L.
- **Comentario y ficha**: el comentario falso del test (`:14-16`) se elimina; la ficha corrige «Corrección del test» y la decisión del último triángulo, y añade el arreglo con Fallo inicial y Verde final. El límite abierto (solapes con `n − 2` triángulos) queda bien descrito y ya no pone el primer ocho como ejemplo.
- Sin hallazgos nuevos. M1 cerrado.

Veredicto: APROBADA
Hallazgos abiertos: 0
