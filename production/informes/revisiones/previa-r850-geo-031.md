# Revisión previa: r850-geo-031 (geometria-compartida 031 y 027)

Fecha: 2026-12-26 · Revisado: `main...sesion/r850-geo-031` en `d9c275d2`, solo lectura, sin `dotnet`. Sustituye a la pasada anterior (hasta `1eea19e7`).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

El código no cambia comportamiento y las fichas están al día. El único hallazgo que quedaba (m1) se descarta.

## m1 descartado (sesión r851, 2026-12-26)
Motivo: no incumple ninguna norma escrita.
- El umbral de «no más de 4 parámetros» está en `.claude/rules/codigo.md:11`, entre los umbrales orientativos de métodos, clases y complejidad. La lista de miembros de un registro posicional de datos (`JunctionDraft`, `Round`) no es la de un método.
- `CLAUDE.md` («Calidad de código») no fija un número de parámetros. `.editorconfig` y `CodeMetricsConfig.txt` solo limitan la complejidad ciclomática (CA1502).
- No se pide el `StripPlan` propuesto. El apartado «Hallazgo» queda como constancia; «Para el repaso» deja de aplicar.

## Hallazgo (descartado)
- **m1 · menor** · `src/Simulation/Geometry/JunctionBuilder.cs:237` (`JunctionDraft`, 6 parámetros) y `src/Simulation/Geometry/LooseEnds.cs:14` (`Round`, 5). Son registros posicionales, no métodos, así que no rompen la letra de la ficha (≤ 4 parámetros por método). Pero son las dos listas largas que quedan en la rama. Escenario: añadir un campo a `JunctionDraft` obliga a tocar `Prepare`, `DraftOf` y las construcciones de `CompoundJunction`.
  Arreglo pedido, en la rama: agrupar `OnTop`, `Corners` y `Cuts` en un registro (p. ej. `StripPlan`), con su test antes (la partición de `JunctionShapeTests` ya cubre el resultado). Así `JunctionDraft` queda en 4 y `Round` en 3–4. Sin cambio de valores.

## Lo pedido

### Excepción de `FarthestOn`: ya no hace falta
- `FarthestOn` (`LooseEnds.cs:196`) tiene 3 parámetros y unas 17 líneas. Se partió en `SidesOf` (1 parámetro) y `FarthestOfSegment` (4, en el límite).
- Comparado con `main`: mismas condiciones (`Covers`, `IsBeside` con `k < Count - 1`, `CrossingOf` sobre el mismo segmento) y mismo máximo. El orden de los máximos no cambia el resultado.

### Métodos de 5 parámetros: ninguno
- Búsqueda en Geometry de la rama: ningún método con 5 o más parámetros. Las dos coincidencias de `git grep` (`StrokeBand.cs:109`, `StrokeNodes.cs:97`) son de archivos que la rama no toca.
- La sobrecarga `Build(..., out string? reason)` ya no existe. Las tres llamadas que la ficha 027 (CA-G027-4) cita como excepción usan `BuildOrReason` (`JunctionShapeTests.cs:301` y `:333`, `JunctionContinuedBranchTests.cs:256`). La excepción de la ficha es histórica; no hay nada que pedir por ahí.
- Los registros de m1 no son métodos (ver «m1 descartado»).

### `using` sin uso (los 7 `.cs` de la rama)
- `JunctionBuilder.cs`: `System`, `Generic` (`List`), `Linq` (`Select` en `BranchesOf`). Quitar `ModApi.Numerics` es correcto: `Mm2`, `Exact` y `GeoRound` son de `TheGrass.Simulation.Geometry`.
- `JunctionCorners.cs`: `System` y `ModApi.Numerics` (`DetMath.Sqrt`). Correctos.
- `LooseEnds.cs`: `System`, `Generic`, `static LooseEndCorners`. Correctos.
- `LooseEndCorners.cs`: `System` (`Int128`, `Math`). Correcto.
- `CompoundJunction.cs`: `Linq` (`Sum`) añadido; `Generic` para `HashSet` y `Dictionary`. Correctos.
- `JunctionShapeTests.cs`: `System`, `Generic`, `Linq`, `Hashing` (`CanonicalWriter`). Todos usados.
- `JunctionContinuedBranchTests.cs`: `Linq`, `Hashing`, `System` (`Math`), `Generic` (`List`). Todos usados.
- Sin compilar: comprobado por lectura y `git grep` de tipos y namespaces. IDE0005 no verificado.

### Comportamiento
- `JunctionBuilder`, `JunctionCorners`, `LooseEnds`, `LooseEndCorners`: diff contra `main` leído completo. Condiciones, orden de efectos (`ShareRightEdgeStart`, `TakeWhole`, `StartsOnTop` antes de `DropThoseOverARoad`) y motivos de `Prepare` y `FromRing` coinciden. Son movimientos, renombres de firma y tuplas.
- `CompoundJunction.cs`: extraído `LowestOuter`, `Prepare` devuelve tupla y `Sum`; mismas cuentas.
- Tests: solo cambian firmas y ayudantes (`Bend`, `RoadPoint`, `RandomBranches`, `AssertPartitionOrOverlap`, `AssertOnItsAxisFromBothEnds`). Ninguna aserción ni valor esperado cambia.
- Filtro sin modelo: `comprobar-premisas.ps1` y `comprobar-deuda.ps1` leen el árbol de trabajo (`-Raiz`) y mi worktree está en `main`, así que no pude correrlos sobre la rama sin checkout. Equivalente: `git grep` de los patrones de premisas (`using Godot`, `DateTime.Now`, `new Random()`, `GetHashCode`, `Stopwatch`) en `src/Simulation/Geometry` y `src/Simulation/Roads` de la rama: sin hallazgos. Desde `1eea19e7` el último commit (`d9c275d2`) solo toca una ficha, así que vale el filtro de la pasada anterior.
- Longitud de línea: no hay `max_line_length` en `.editorconfig`; las líneas largas de la rama no incumplen nada.

## Deuda y fichas
- `deuda-tecnica.md`: TD-213, TD-215, TD-246 y TD-247 quedan puestas al día. TD-246 se cierra por lectura y sin test nuevo; la nota dice por qué. No lo cuento como hallazgo, pero conviene un test de cruce si se toca el evaluador.
- TD-247 apunta a `CompoundJunction.cs` (440 líneas, anterior a la rama) con destino historia 029. Esa historia depende de esta rama y de la 028; es el caso de «rama sin integrar» y no se puede hacer aquí. Deuda solucionable pendiente: 0.
- TD-214 → historia 028 (Lista) y TD-242 → historia 032 (cambia comportamiento). Las tres historias (028, 029, 032) existen en la rama.
- CA-G027-3: `JunctionCorners.cs` tiene 265 líneas, igual que el diff stat.

## Para el repaso
- Sin repaso: m1 descartado, no hay cambios de código. Batería rápida y registro: según la sesión de la rama (sin `dotnet` aquí).
