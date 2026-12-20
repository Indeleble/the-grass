# Revisión previa: sesion/r491-caminos-058 (historia herramientas 058)

> **Revisor**: r500-previa-r491 (solo lectura, Opus) · **Fecha**: 2026-12-20
> **Diff**: `main...sesion/r491-caminos-058`, 4 commits (`da3961bf`..`84117ecd`), 4 archivos de producción

## Filtro sin modelo
- `comprobar-premisas.ps1 -Ruta src/Presentation/Tools`: sin hallazgos. `-Ruta src/Simulation/Roads`: sin hallazgos.
- `validar-docs.ps1`: 1074 archivos, 0 errores, 0 avisos.
- Sin compilar (por encargo): se toma el verde de la ficha (Simulation 8860, Presentation 1947; hash día 1 `b8dd4e089ab7259d`).

## Lo comprobado y correcto
- **Único sitio en `src/`**: Grep de `StraightStrokeLimits` y de `CurveLimits(` en `src/`: la única construcción es `src/Simulation/Roads/RoadPlan.cs:67-68`. Ningún implementador sobrescribe `StrokeLimitsOf`.
- **Implementación por defecto**: lee `Types`, `JunctionShape` y `JunctionLimits` del propio lector, es decir, `data/` en `RoadPlanRules` y los valores del doble en los tests; no hay valores en el código. Los dobles (`PieceRules`, `TestRules`, `CountingPieceRules`...) heredan la misma fórmula que antes aplicaba el controlador sobre ellos, así que no cambia nada. Para llamarla con una variable de tipo `RoadPlanRules` hace falta convertirla a la interfaz (el test lo hace); no es un defecto.
- **Copias retiradas**: `RoadPlanLimits.cs:55`, `RoadPlanController.cs:124` y `PlanMarkModel.cs:253` usan `rules.StrokeLimitsOf(...)` y ya no queda ninguna copia privada. Por la parte de producción, TD-527 se puede cerrar.
- **Movimiento de `ArchitectureTests.cs`** (`0ca557bb`, `refactor` aparte, similitud del 98 %): solo cambian el espacio de nombres (ahora `...Tests.Architecture`, igual que sus vecinos) y un comentario. Ninguna aserción cambia. No hay otra parte `partial` en el espacio de nombres antiguo. Ni el código, ni los scripts de `tools/`, ni `.claude/` citan la ruta antigua (solo los documentos históricos y el registro de deuda, ver m2).
- **TDD**: `da3961bf` deja la firma con `default` y el test falla en una aserción (`Assert.Equal`, los dos casos anotados en la ficha). La implementación viene después (`0014d832`). Métodos y clases pequeños.

## Hallazgos

### M1 (medio): el test de búsqueda da por buenas formas de construir que se usan en el propio repo
`tests/Simulation.Tests/Roads/StraightStrokeLimitsSourceTests.cs:22-24`. La expresión solo reconoce tres formas: `new StraightStrokeLimits(`, `StraightStrokeLimits x = new(` y un **método** con `=> new(` o `{ return new(`. No reconoce:
- una **propiedad** con cuerpo de expresión: `StraightStrokeLimits Limits => new(...)`;
- una propiedad automática con inicializador: `StraightStrokeLimits Dirt { get; } = new(...)`;
- un `new(...)` sin tipo pasado como argumento: `new RoadPlanAssembler(w, 0, new(new CurveLimits(...), ...))`.

Lo he comprobado aplicando la misma expresión: de las cuatro construcciones que hay hoy en `tests/`, solo detecta una (`RoadPlanLimitsTests.cs:359`). No ve `StraightStrokeTests.cs:21`, `RoadPlanLimitsTests.cs:419` ni `TestStrokeLimits.cs:19`, y tampoco el tercer caso.

**Escenario**: la 051 (modo curva) añade en `RoadPlanController` `private StraightStrokeLimits Limits => new(new CurveLimits(...), ...)`, la forma más habitual en este código. El test sigue en verde y vuelve la copia de TD-527, es decir, se colorea una geometría distinta de la evaluada (ADR-0017 D9). CA-H058-2 queda cumplido en apariencia, no de verdad.

**Arreglo propuesto**:
1. Ampliar la expresión a cualquier declaración de tipo `StraightStrokeLimits` seguida de `=>` o `=` y `new(`, también con `{ get; }` de por medio.
2. Añadir un segundo guardia más robusto: ninguna construcción de `CurveLimits(` en `src/` fuera de `RoadPlan.cs` y de su propia declaración (`Geometry/CurveModes.cs`). Ningún `StraightStrokeLimits` se construye sin un `CurveLimits`, y eso también cubre el `new(...)` pasado como argumento.
3. Fijar la propia expresión con un caso de prueba que tenga las cinco formas como muestras positivas, para que no pierda alcance sin que nadie lo vea.

Test antes del arreglo: las muestras fallan con la expresión actual.

### m1 (menor, descartado con motivo): los tests repiten la fórmula
`StraightStrokeTests.cs:21`, `RoadPlanLimitsTests.cs:359` y `:419` construyen los límites a mano a partir de `data/`, en vez de llamar a `StrokeLimitsOf`. Si la fórmula cambia, esos tests comprobarían la antigua.

**Motivo del descarte**: CA-H058-3 exige que los tests de 039 y 040 pasen sin tocarlos. Además, son tests de geometría que fijan el valor esperado por su cuenta, a propósito (lo dice la autorrevisión de la ficha). Queda como sugerencia para la siguiente historia que toque esos archivos.

### m2 (menor): el registro de deuda sigue apuntando a la ruta antigua
`production/informes/deuda-tecnica.md:374` (TD-368, abierta, en «Espera») tiene como archivo EXACTO `tests/Simulation.Tests/ArchitectureTests.cs`, que ya no existe. A partir de ahora, `comprobar-deuda.ps1` no la asociará a ninguna rama que toque el archivo movido, así que la deuda deja de vigilarse (contra la regla 4 de «Deuda técnica: nada se escapa»).

**Arreglo**: cambiar la ruta de TD-368 a `tests/Simulation.Tests/Architecture/ArchitectureTests.cs`. De paso, marcar TD-369 y TD-527 como pagadas por la 058. Si el registro no está entre las rutas reclamadas de la rama, lo hace la principal al integrar, en el mismo turno.

## Repaso de los arreglos (2026-12-20)
Solo lo cambiado desde la revisión: `c8f68624` (test), `80fb3939` (arreglo), `f3bc6f1a` (ficha). Sin compilar, por encargo; verde de la ficha: Simulation 8871, Presentation 1947.
- **M1: corregido.** `ConstructionOf(type)` reconoce `new X(` o una declaración `X nombre` con parámetros opcionales y `{ get; }` / `{ get; init; }` opcional, seguida de `=>`, `=`, `{ return` o `{ get =>` y de `new(`. He aplicado la expresión a mano sobre las tres formas del hallazgo y sale bien: la propiedad `=> new(` y la autopropiedad `{ get; } = new(` las ve la guardia de `StraightStrokeLimits`; el `new(...)` como argumento lo ve la de `CurveLimits` (`new CurveLimits(`). Las siete muestras positivas cubren las cuatro formas de `tests/` y las tres del hallazgo. Las tres negativas (un parámetro seguido de un `new(` en el cuerpo y las dos declaraciones `record struct`) no coinciden: tras el nombre del parámetro viene `)`. Las dos guardias comparan con `[RoadPlan.cs]` y no con una lista vacía, así que fallan también si la expresión deja de ver el único sitio (`RoadPlan.cs:68`). TDD correcto: el fallo inicial anota las aserciones (6 de 7 muestras sin detectar y «Collections differ»).
- **El límite que admite la ficha es aceptable.** Los únicos casos que ninguna de las dos guardias ve son poco probables y a contracorriente del código actual: un `new(new(a, b), j)` sin ningún tipo escrito, una asignación a un campo en el constructor con `CurveLimits` también sin tipo, y una expresión `with` sobre unos límites ya hechos. Para cerrarlos haría falta Roslyn, y como guardia de regresión no compensa. No es un hallazgo.
- **m2: corregido por la principal.** En `main`, TD-368 apunta ya a `tests/Simulation.Tests/Architecture/ArchitectureTests.cs` (`deuda-tecnica.md:374`).
- **m1:** sigue descartado con el motivo de arriba.

## Para la principal
- `hallazgos-abiertos.md:244` (M2 de r464) se cierra cuando se integre esta rama con M1 arreglado.
- TD-529 sigue en «Espera» con razón: su disparador es la 051 o un cambio en `StraightStroke.cs`, y no se ha cumplido.

Veredicto: APROBADA
Hallazgos abiertos: 0
