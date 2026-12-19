# Revisión previa: sesion/r382-terraformacion-045 (historia 045, CA-H045-1 y CA-H045-2)

> **Fecha**: 2026-12-19 · **Revisor**: r384-previa-r382 (primera pasada) y r389-repaso-r382 (repaso de los arreglos), solo lectura, Opus · **Diff**: `main...sesion/r382-terraformacion-045`; el repaso, solo `dca8f8ba..8d3a526d` (5 commits)
> **Alcance**: H4 y M1 de `2026-12-19-terraformacion-revision-independiente.md`. CA-H045-3 y CA-H045-4 van a la 045b (no es hallazgo).

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `EarthReservations.cs` y `CommittedEarth.cs`: sin hallazgos (primera pasada; la ficha lo repite tras R1-R4).
- El repaso no compila ni pasa tests (indicación de la tarea); la ficha anota la rápida en verde (8709 + 1870) y las lentas de `World` y `Session`.

## Primera pasada (resumen)
TDD correcto en H4 y M1; `SourcesOf` nunca saca más que cada pieza; `AvailableEarthCm3` y `Reserve` comparten `CandidatesFor`. Hallazgos R1 (medio), R2-R4 (menores), abajo con su estado.

## Estado de R1-R4 (repaso)
- **R1 · cerrado** (`dca8f8ba` → `a8843a9e`). `KeptCandidates` (`EarthReservations.cs:180-235`) da un candidato por pieza en el orden de `committed`, con `floor(acumulado/400) − floor(anterior/400)` unidades de su sitio y variante, y `SourcesOf` (`:251-273`) las saca de las piezas de ese sitio y variante desde `Offset`. Con piezas múltiplos de 400 (lo normal: `ToVolumes` y `WantedEarth` van en unidades) `Offset` cae justo al inicio de la propia pieza y sale una fuente `(corte de la pieza, cantidad entera)`: mismas fuentes y mismo orden que `main`; el candidato de completar da 0 y no aparece; `Merged` no une nada porque un corte guarda un registro por sitio y variante (`ToVolumes` agrega por sustrato y suelo; `Spread` no repite acopio; `Return` y `SetAsideRelocation.Record` suman). Comprobado con silt/gravel del corte 2 y silt del corte 3, sitios distintos y variantes distintas. El test cae por aserción con el código anterior (`Joined` daba (c2, 400), (c3, 400)): comprueba el orden, no solo la suma.
- **R2 · cerrado.** Por lote el total es `floor(sum) + completed + floor(free) = floor(sum + free)`, nunca más de lo que hay; `completed` ≤ 1. 600+200 → 1+1+0 = 2 unidades, fuentes (c2, 400), (c2, 200), (libre, 200); `Merged` une las dos del corte 2 si van seguidas y, si otro candidato queda en medio, `Take` las resta del mismo registro (600 → 200 → 0). 500+100 → 1 unidad; 399+1 → 1 unidad, fuentes (corte, 399), (libre, 1). Lo libre tomado es `floor(sum+free)·400 − sum` ≤ `free`. `SetAside` pide al grupo solo lo comprometido y al libre el resto; `AvailableEarthCm3` usa los mismos candidatos, así que sigue coherente con `Reserve` (la 043). Sin comprometido, nada cambia.
- **R3 · cerrado** (`8764a18d`). `Take` (`CommittedEarth.cs:105-145`) trabaja sobre copias por corte y solo escribe con `Keep` al final, en orden de corte (`Keep` solo asigna, el orden no importa): ningún throw deja nada a medias, tampoco con dos cortes donde falla el segundo. El mensaje («Cut n keeps less earth at site s than the reservation takes») nombra corte y sitio. El test cubre dos fuentes del mismo corte, la segunda de más, y comprueba que el registro sigue en 400.
- **R4 · cerrado** (`cbfaf23b`, refactor aparte). `Return` llama a `IndexOfRecord` con el mismo predicado: sin cambio de comportamiento.
- `SourcesOf` con desplazamiento: legible con su comentario; los bordes (`skip == piece.Quantity`, pieza parcial al principio y al final, candidato tomado en parte por `Draw`) dan bien. Sin off-by-one.

## Hallazgo nuevo

### R5 (menor) · El orden de los candidatos de completar sale de recorrer un `Dictionary`
- `EarthReservations.cs:188` y `:213`: `foreach (... in sums)` sobre `Dictionary<(SiteId, LotVariant), long>` decide en qué orden van los candidatos de completar (R2), y ese orden decide qué lote se toma cuando un relleno pide menos del total, es decir capas, terreno y hash.
- Hoy da el orden de inserción porque no se borra nada, pero es un detalle de implementación de .NET, no un contrato; `determinismo.md` (contrato de hash) no admite `Dictionary` sin ordenar en lo que acaba en el estado.
- Escenario: dos lotes A y B con restos comprometidos de 200 y 200 libres cada uno, relleno de 1 unidad: el lote que se toma depende del orden de enumeración.
- Arreglo: recorrer las claves en orden de primera aparición en `kept` (una `List` aparte que se llena al ver cada clave por primera vez) o en un orden explícito (`SortedDictionary` con comparador de sitio y variante). No hace falta test nuevo si se cambia solo el recorrido; si se quiere, uno con dos lotes que compruebe que completa primero el del corte anterior.

## Observaciones (no son hallazgos)
- Con R3, si algún día un corte guardara dos registros del mismo sitio y variante, `Merged` uniría sus fuentes y `Take` lanzaría «keeps less» (en `main` se toleraba). Hoy no puede pasar (ver R1); la nota de la primera pasada sobre `StockpileSurplus.cs:152` no se sostiene: cada volumen es de una variante distinta.
- El test de R2 comprueba la suma, no el reparto comprometido/libre; el reparto lo garantiza `SetAside` por `Cut` y se ha seguido a mano.
- Los comprometidos de menos de una unidad ya no dan candidatos de 0 (cambio de H4, aceptado en la primera pasada).

## Ficha
- `Estado: En curso`, Fallo inicial de R1-R3 con aserción, R4 como refactor y la revisión actualizada: correcto. Al cerrar R5, añadir su línea.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
