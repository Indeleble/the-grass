# Revisión previa: sesion/r382-terraformacion-045 (historia 045, CA-H045-1 y CA-H045-2)

> **Fecha**: 2026-12-19 · **Revisor**: r384-previa-r382 (primera pasada), r389-repaso-r382 (repaso de R1-R4) y r393-repaso2-r382 (repaso de R5), solo lectura, Opus · **Diff**: `main...sesion/r382-terraformacion-045`; el segundo repaso, solo `55311b80`, `296fcdc1` y `c3610ec1`
> **Alcance**: H4 y M1 de `2026-12-19-terraformacion-revision-independiente.md`. CA-H045-3 y CA-H045-4 van a la 045b (no es hallazgo).

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `EarthReservations.cs` y `CommittedEarth.cs`: sin hallazgos (la ficha lo repite tras R5).
- Los repasos no compilan ni pasan tests (indicación de la tarea); la ficha anota la rápida en verde tras R5 (8721 + 1872) y las lentas de `World` y `Session`.

## Primera pasada y R1-R4 (resumen)
TDD correcto en H4 y M1; `SourcesOf` nunca saca más que cada pieza; `AvailableEarthCm3` y `Reserve` comparten `CandidatesFor`.
- **R1 · cerrado** (`dca8f8ba` → `a8843a9e`): un candidato por pieza en el orden de los cortes; con piezas múltiplos de 400, mismas fuentes y orden que `main`.
- **R2 · cerrado**: por lote, `floor(sum) + completed + floor(free) = floor(sum + free)`; lo libre tomado nunca pasa de `free`.
- **R3 · cerrado** (`8764a18d`): `Take` calcula sobre copias y escribe al final; ningún throw deja nada a medias.
- **R4 · cerrado** (`cbfaf23b`, refactor aparte): `Return` con `IndexOfRecord`.

## Estado de R5 (segundo repaso)
- **R5 · cerrado** (`55311b80` → `296fcdc1`). `KeptCandidates` (`EarthReservations.cs:186-240` de la rama) guarda `firstSeen`, una `List<(SiteId, LotVariant)>` que se llena al ver cada clave por primera vez (después de `LotOf`, así que solo entran claves con lote), y el bucle de completar recorre `firstSeen`; `sums` queda solo como consulta (`ContainsKey`, `GetValueOrDefault`, indexador).
- Nada itera ya un `Dictionary` ni un `HashSet` sin orden en lo que tocó la rama: en `EarthReservations.cs`, `everyStockpile` (`:143`) solo se usa con `Contains` y `values` (`:311`) es una consulta anterior a la rama; en `CommittedEarth.cs`, `Take` recorre un `SortedDictionary` por corte (`:108`, `:141`) y `stalled` (`:433`) se recorre con `OrderBy(id => id.Value)`.
- **El resultado no cambia**: no se borra nada de `sums`, así que el orden de inserción de .NET y `firstSeen` coinciden; mismos candidatos, mismas fuentes y mismo hash en todos los casos.
- **Historial**: `git log` muestra `55311b80` (test) antes que `296fcdc1` (fix) y `c3610ec1` (ficha). La edición de producción revertida con `git checkout` antes de cualquier commit no deja rastro ni importa para el criterio «el historial muestra el test antes».
- **Fallo inicial por mutación**: aceptable. El defecto era de robustez (un orden que dependía de un detalle de implementación), no de comportamiento observable, así que ningún test podía caer contra el código anterior en .NET actual. La ficha lo dice sin disimular y la mutación cae por aserción (`Assert.Equal`, esperado `[1]`, real `[0]`), que es lo que pide la práctica 7. Creíble: `substrate` es `["gravel", "sand", "silt", "clay"]` en `data/resources/resources.jsonc:32`, así que `LotVariant.CompareTo` descendente pone el limo (índice 2) delante de la grava (índice 0) y la capa sale `Silt` = 0.

## Hallazgo nuevo

### R6 (menor) · El test de R5 no distingue la primera aparición del orden ascendente de la variante
- `EarthReservationTests.cs:357-371` de la rama: grava en el corte 2 y limo en el corte 3. La primera aparición (grava, limo) coincide con el orden ascendente de `LotVariant` (grava 0 < limo 2). La mutación de la ficha (descendente) cae, pero la alternativa más natural, `SortedDictionary` u `OrderBy` ascendente de la clave (la que proponía el propio R5), pasa el test.
- Escenario: alguien cambia `firstSeen` por un recorrido ordenado por clave; el test sigue en verde, aunque se llama `..._TakesTheOneThatAppearsFirst`, y el orden cambia con limo en un corte anterior a la grava (otro lote, otras capas y otro hash). Solo lo vería el soak.
- Arreglo (solo test, sin cambio de producción): una segunda variante del caso con el orden de cortes invertido (limo en el corte 2, grava en el corte 3, esperado `[Silt]`), p. ej. `[Theory]` con los dos órdenes. Con los dos, cualquier orden fijo por clave cae en uno de ellos. No necesita fallo inicial: es un refuerzo de cobertura del arreglo de R5; basta anotar en la ficha que ambos casos pasan y que `OrderBy` de la clave hace caer el invertido.
- Si la principal prefiere no reabrir por un test, puede descartarse con el motivo «el código ya no depende de ningún orden de diccionario y el soak fija el hash»; el revisor recomienda arreglarlo (es una línea de datos de test).

## Observaciones (no son hallazgos)
- Con R3, si algún día un corte guardara dos registros del mismo sitio y variante, `Merged` uniría sus fuentes y `Take` lanzaría «keeps less». Hoy no puede pasar.
- El test de R2 comprueba la suma, no el reparto comprometido/libre; el reparto lo garantiza `SetAside` por `Cut`.
- La ficha mantiene dos bloques de «Verde final» (tras R5 y el anterior); conviene dejar solo el último al cerrar, sin importancia.

## Ficha
- `Estado: En curso`, R5 con su línea en Evidencias (mutación, explicada), implementación `296fcdc1` y revisión actualizada: correcto. Al cerrar R6, añadir su línea.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
