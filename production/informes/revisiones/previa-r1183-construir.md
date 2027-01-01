# Revisión previa: r1183-construir (obras 040, construir una acequia con ancho, hondo, bocas y toma)

Sesión r1185-revisar-040, independiente y de solo lectura, 2026-12-30. Diff `main...sesion/r1183-construir`, hasta `e6d6dbb94`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repasada el 2026-12-30 hasta `6edd59032`: los tres hallazgos están cerrados (ver «Repaso», al final). Lo que sigue es la primera pasada, que acabó con defectos y 3 abiertos.

Serios 0 · medios 0 · menores 3. La deuda solucionable son esos mismos tres. El comportamiento del comando es correcto; lo abierto es una comprobación al cargar, comentarios y un literal.

## Hallazgos

### 1. Menor: al cargar, nadie compara las bocas de la acequia con la marca de sus caras
`Ditches.Saving.cs`, `RequireCanals`: comprueba el ancho y el largo de cada canal, pero no `IsIntake`. Desde esta rama la boca está guardada dos veces: en `DitchProfile` (sección de acequias) y en la fila de la cara (sección del terreno).

- **Escenario:** un guardado dañado o editado, con `OpensAtStart` verdadero y la primera cara sin marca (o al revés, o una marca en una cara intermedia). Carga sin error. La celda ocupada (`FaceChannels.TakesUp`) sale entonces de la marca, y no de lo que dice la acequia. Leído, no ejecutado.
- El criterio de la ficha dice «al cargar, sus caras cuadran con la rejilla», y con el ancho ya se rechaza ese caso.
- **Arreglo:** pasar el perfil a `RequireCanals` y exigir en cada cara `IsIntake == (primera y OpensAtStart) || (última y OpensAtEnd)`. Es la misma cuenta que `BuildDitchHandler.RowsOf`: conviene escribirla una sola vez.
- **Test antes:** cargar con el perfil y la marca distintos en la primera cara, en la última y en una intermedia; se espera `InvalidDataException`.
- Es un sexto archivo de producción: cabe en el tope de `CLAUDE.md` (para con más de 6), pero la ficha dice 5 y hay que actualizarla.
- **Casos parecidos:** la solera de la fila tampoco se compara con F1. No es hallazgo: es así desde antes, y los topes de los datos pueden cambiar sin invalidar lo cavado (ADR-0012 D12).

### 2. Menor: comentarios que esta rama deja falsos
La orden ya admite una solera fijada, y el ancho ya no es el del tipo. Buscado en `src/` y en los tests de acequias:
- `HydraulicWorks/Ditches.cs:59`: «none in the MVP».
- `HydraulicWorks/IDitchReader.cs:45`: «empty until they come after the MVP».
- `World/Terrain/FaceChannels.cs:9` y `Water/ChannelQuantisation.cs:10`: «Nominal width of its type».
- `DitchBedTests.cs:191-193`: «Fixed beds come after the MVP» y el nombre `Resolve_WithAPinnedBed_IsNotSupportedYet`. Lo que prueba ahora es una solera fuera de la primera cara.
- `BuildDitchTests.cs`, clase `Game`: «What the tool sends for a stroke it has resolved» ha quedado sobre la sobrecarga nueva de `Command`; describe la otra.

### 3. Menor: el hondo del caso del valle está escrito dos veces
`SessionDitchesValleyTests.cs:71` (`depthUnits`) y `:188` (`5_000` dentro de `CanDig`). Si cambia uno solo, la orilla se elige para otra acequia que la que se cava. **Arreglo:** una constante de la clase o un parámetro de `FromALowBank`.

## Comprobado y correcto
- **Comando y códec:** versión 2 con los cuatro valores, ida y vuelta con bocas distintas en cada extremo; la versión 1 se rechaza. Los números de las razones no cambian y las nuevas van al final (16 a 19).
- **Rangos:** salen del tipo (`data/`), no del código. Límites de ancho, hondo y toma probados a los dos lados.
- **Toma:** solo la cara 0; otra cara o dos soleras dan `ditch_fixed_beds_unsupported` antes de llegar a F1, que lanzaría. Las restas van en 64 y 128 bits: una cota extrema se rechaza, no desborda.
- **Bocas:** la celda de fuera sale de `StartCellOf`, la misma cuenta que `ChannelWalker` y que el publicador, también con un vértice sobre la línea de la rejilla. Con una cara y las dos bocas se rechaza siempre. F1 recibe el terreno de tierra para el hondo y la cota de la cara para la fila, en el orden de la 037.
- **`Validate` y `Apply`** usan el mismo cálculo: no hay orden validada que luego falle.
- **CA-49 y CA-54** siguen cubiertas por `DitchBedTests` y `ChannelMouthTests` (037).
- **TDD:** `08fe4d708` (tests y firmas) antes que `b36579014`, con aserciones en el fallo inicial.

## Filtro y pruebas
- `comprobar-antes-de-revisar.ps1`: 0 avisos (using, premisas, deuda, fichas, documentos y evidencias). `comprobar-historia.ps1`: sin problemas.
- Release, `HydraulicWorks`, `SessionDitch*` y `ChannelMouth*`, rápidas y lentas: 209 superadas, 0 fallos.
- No he repetido la batería rápida de la solución ni el hash con río: constan en la ficha (`53c88b320adbd892` a las 12:00, sin cambios). Las demás lentas de `Session` y `SimCli` no constan pasadas; las cubre la batería completa de la principal.

## Queda apuntado (no es hallazgo ni deuda solucionable)
- La mitad de 0,3 m del criterio del valle: espera la decisión del usuario, escrita en la ficha con tres opciones.
- Las cuatro razones nuevas en el glosario de identificadores: las añade la principal al integrar (documento reservado; está en la ficha).
- Recortar el trazo dentro del hueco y partirlo al cruzar: historia 041.

## Repaso (r1188-repaso-040, 2026-12-30): `9bec07b20`..`6edd59032`
1. **Cerrado.** `RequireCanals` recibe el perfil y exige en cada cara la marca que dice `DitchProfile.IsMouth`, que ahora usa también `RowsOf`: la cuenta está escrita una vez. El test va antes (`9bec07b20`, luego `1e090524c`), con 7 casos: primera, última e intermedia, marca que falta, que sobra o en el otro extremo.
2. **Cerrado.** Corregidos todos los comentarios de la lista y el nombre del test; buscado otra vez en `src/`, no queda ninguno falso.
3. **Cerrado.** Una sola constante, `DepthUnits`, en `SessionDitchesValleyTests`.

**Ningún guardado válido se rechaza** (leído en el código):
- Partida de esta rama: `Apply` cava las filas y registra la acequia con el mismo perfil y el mismo trazo; al cargar, la cadena sale de ese trazo en el mismo orden. Ningún otro código de `src/` coloca canales.
- Partida de `main`: el manejador guardaba las dos bocas en falso y las filas sin marca; cuadran.
- Terreno de versión 1 o 2: sus caras se leen sin marca. Las acequias de versión 1 con filas ya se rechazaban antes; las de versión 2 de `main` no tienen bocas.

**Pruebas:** Release, `HydraulicWorks`, `SessionDitch*` y `ChannelMouth*`, rápidas y lentas: 216 superadas, 0 fallos. Las rápidas de la solución y el hash con río constan en la ficha; no los he repetido.

La ficha ya cuenta los 10 archivos de producción (3 solo por comentarios); no es hallazgo. La mitad de 0,3 m del valle sigue pendiente del usuario.
