# Revisión previa: sesion/r382-terraformacion-045 (historia 045, CA-H045-1 y CA-H045-2)

> **Fecha**: 2026-12-19 · **Revisor**: r384-previa-r382 (primera pasada), r389-repaso-r382 (repaso de R1-R4), r393-repaso2-r382 (repaso de R5) y r400-repaso3-r382 (repaso de R6), solo lectura, Opus · **Diff**: `main...sesion/r382-terraformacion-045`; el tercer repaso, solo `90602468` y `7dc8d0a7`
> **Alcance**: H4 y M1 de `2026-12-19-terraformacion-revision-independiente.md`. CA-H045-3 y CA-H045-4 van a la 045b (no es hallazgo).

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `src/Simulation/World/Terraforming`: sin hallazgos (la ficha lo repite tras R6).
- Los repasos no compilan ni pasan tests (indicación de la tarea); la ficha anota la rápida en verde tras R6 (8722 + 1872) y las lentas de `World` y `Session` tras R5.

## Primera pasada y R1-R5 (resumen)
TDD correcto en H4 y M1; `SourcesOf` nunca saca más que cada pieza; `AvailableEarthCm3` y `Reserve` comparten `CandidatesFor`.
- **R1 · cerrado** (`dca8f8ba` → `a8843a9e`): un candidato por pieza en el orden de los cortes.
- **R2 · cerrado**: por lote, `floor(sum) + completed + floor(free) = floor(sum + free)`; lo libre tomado nunca pasa de `free`.
- **R3 · cerrado** (`8764a18d`): `Take` calcula sobre copias y escribe al final.
- **R4 · cerrado** (`cbfaf23b`, refactor aparte): `Return` con `IndexOfRecord`.
- **R5 · cerrado** (`55311b80` → `296fcdc1`): `KeptCandidates` recorre `firstSeen` (orden de primera aparición), no el `Dictionary`; fallo inicial por mutación, aceptado en el segundo repaso.

## Estado de R6 (tercer repaso)
- **R6 · cerrado** (`90602468`, solo test). `Reserve_WithTheCutsInTheOppositeOrder_TakesTheLotThatAppearsFirst` (`EarthReservationTests.cs:373-387` de la rama) es el simétrico real del de R5: mismo montón y mismas cantidades (grava 400 y limo 400 puestos en el mismo orden; 200 de cada uno comprometidos), pero los cortes al revés (limo en el corte 2, grava en el 3) y esperado `[Silt]`, distinto del orden ascendente de la variante (`substrate` = `["gravel", "sand", "silt", "clay"]`, grava 0 < limo 2).
- **Cualquier orden fijo cae en uno de los dos**: mismo sitio en ambos, así que la clave `(SiteId, LotVariant)` solo varía por variante; ascendente da grava en los dos (cae el simétrico), descendente da limo en los dos (cae el de R5). Tampoco pasa los dos el orden de `Put` en el montón (grava primero en ambos). Solo el orden de los cortes los pasa a la vez.
- **Mutaciones de la ficha creíbles**: con 200 comprometidos + 200 libres por lote, ninguna pieza completa unidad en el primer bucle y el libre (200) tampoco; los dos candidatos salen del bucle de `firstSeen` (`EarthReservations.cs:221-240`) y la reserva de 1 unidad toma el primero. Ordenar `firstSeen` por variante cambia exactamente ese primero, como dice la ficha.
- **Producción intacta**: `git diff c3610ec1 sesion/r382-terraformacion-045 -- src` está vacío (incluidas las fusiones de `main`); desde el segundo repaso solo cambian el test y la ficha. No repetir las lentas es aceptable: miden el código de producción, que es el mismo que tras R5; la rápida sí se repitió con el test nuevo (8722 = 8721 + 1). La batería completa la pasa la principal al integrar.
- **Historial**: `90602468` (test) antes que `7dc8d0a7` (ficha); sin commits de producción mezclados.

## Ficha (`7dc8d0a7`)
- Un solo bloque de **Verde final** (tras R6), que dice sin disimular que las lentas son las de tras R5 «sin código nuevo desde entonces»: honesto y correcto.
- Línea de R6 en Evidencias con el caso, el esperado y las dos mutaciones revertidas: correcto.
- `Estado: En curso` con CA-3 y CA-4 fuera (a la 045b): coherente con el alcance.

## Observaciones (no son hallazgos)
- La línea de R6 está tras el párrafo de **Implementación**, no junto a la de R5 bajo **Fallo inicial**; es cosmético y el contenido es correcto. Si la ficha se toca al cerrar, conviene moverla junto a R5.
- La sección `## Revisión de código` de la ficha resume hasta R5; puede añadir R6 en una frase al cerrar (no bloquea: el informe lo registra).
- Siguen valiendo las del segundo repaso: con R3, dos registros del mismo sitio y variante en un corte harían lanzar «keeps less» (hoy no puede pasar); el test de R2 comprueba la suma, no el reparto.

## Defectos nuevos
Ninguno: el diff del tercer repaso es un test y dos líneas de ficha, y ambos son correctos.

Veredicto: APROBADA
Hallazgos abiertos: 0
