# Revisión previa: r1166-marca-boca (obras 044, marca de boca en la rejilla)

Sesión r1167-revisar-marca, independiente y de solo lectura, 2026-12-30. Diff `main...sesion/r1166-marca-boca`, commit `d2976b025`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso de los arreglos** (r1169, 2026-12-30, commits `23c991dfe`..`55d808868`): los tres hallazgos están cerrados; el detalle, en «Repaso», al final. La primera revisión acabó con defectos: 3 abiertos y 1 deuda solucionable. El hallazgo 1 y sus casos parecidos describían mal dónde se rechaza el guardado; llevan su corrección debajo.

Primera revisión: serios 0 · medios 1 · menores 2. **La ocupación, el rechazo sin desnivel, el hash y la ida y vuelta de la versión 3 están bien.** Falla la lectura de guardados antiguos: funciona en la rejilla suelta, pero no al cargar una partida que ya tenga acequias.

## Hallazgos

### 1. Medio: una partida de versión 1 o 2 con alguna acequia se rechaza como dañada
`src/Simulation/World/Terrain/TerrainGridSnapshot.cs:178`, con `src/Simulation/Saving/WorldLoader.cs:62-65`.

- **Escenario:** se construye una acequia con el juego de `main` (versión 2), se guarda y se carga con esta rama. `ImportState` lee bien las filas, con la marca en falso. Después `WorldLoader` recalcula el hash y lo compara con el del pie. La fila escribe ahora un byte más también en el hash, así que no coincide y sale `Damaged`, «its state does not have the hash of the save», en `world.terrain`. `[leído en el código; no ejecutado con un archivo de versión 2]`
- **Sin acequias sí carga:** no hay filas y el hash es el mismo.
- **Por qué no lo ve ningún test:** `Import_ASaveFromBeforeTheIntakeMark_ReadsItAsUnset` llama a `ImportState` directamente y no pasa por el hash del pie.
- **Por qué es medio y no serio:** ADR-0012 (D10, P15) no promete compatibilidad antes del vertical slice. Pero la ficha da por cumplido «uno de versión 1 o 2 se lee con la marca en falso», y el mensaje «dañado» no es cierto.

**Arreglo recomendado:** escribir las dos marcas en el byte que ya ocupa la de conducto: bit 0, conducto; bit 1, boca. `Write(bool)` escribe hoy 0 o 1, así que una fila sin boca conserva los mismos bytes y el mismo hash, y los guardados de versión 2 con acequias cargan. Al leer:
- versión 3: se admite de 0 a 3 y lo demás se rechaza como dañado;
- versión 1 o 2: se sigue leyendo con `ReadBoolean`, que ya rechaza un 2 o un 3.

La versión sigue subiendo a 3. Son unas 10 líneas en dos archivos ya tocados. Los desplazamientos de `Import_AMalformedChannel_IsRejected` vuelven a los de antes.
**Test antes:** el hash de una rejilla con un canal sin marca es el de los bytes de la versión 2, escritos a mano en el test. Mejor aún si además se carga por `WorldLoader` un guardado con la sección en versión 2.
**Alternativa:** dejar el byte aparte y corregir la ficha: los guardados anteriores con acequias no cargan, por P15. No la recomiendo, porque el arreglo es pequeño.

**Corrección (r1169, leído en el código):** el escenario de arriba no llega al hash. `StateSectionSet.Restore` (línea 66) llama antes de importar nada a `FormatVersionCheck.ThrowIfStateVersionsDiffer` (`FormatVersionCheck.cs:37`), que exige la versión actual exacta en cada sección. Por tanto, una partida de versión 1 o 2 se rechaza **tenga o no acequias**, y «Sin acequias sí carga» también era falso. El estado es `Damaged`, con el detalle «The section 'world.terrain' has state version 2; this game reads 3». Es lo previsto antes del vertical slice (ADR-0012 D10 y P15), no un defecto de la rama. El arreglo sigue valiendo: conserva los bytes de las filas antiguas para cuando existan los lectores de D10.

**Casos parecidos, ya en `main` y fuera de la rama** (misma causa: aceptan versiones viejas, pero lo añadido entra en el hash de cada fila):
- `src/Simulation/Roads/RoadNetwork.Saving.cs:115`: versión 1 con algún tramo (recuento de pilares).
- `src/Simulation/World/Terraforming/WorkOrders.Saving.cs:59`: versiones 1 a 3 con órdenes (formas; muros con largo y línea).

**Corrección (r1169):** estos dos tampoco llegan hoy al hash; los para la misma comprobación de versión, con o sin filas. El problema del hash solo aparecería al quitar esa comprobación para escribir los lectores de D10.

Los demás sistemas solo leen su versión actual, o no han cambiado de versión. El paso de la 1 a la 2 de la rejilla no tenía este fallo: las versiones de trozo no entran en el hash.

### 2. Menor: tres comentarios que la rama deja atrasados
- `src/Simulation/Vegetation/FreeCells.cs:46`: «A face with a channel takes up its lower cell for sowing». En una boca es la más alta. El código es correcto, porque lee el bit; basta con remitir a `ChannelCell` sin decir cuál es.
- `src/Simulation/World/Terrain/TerrainGridEditing.cs:6`: dice que solo `Separates` lee. `CellsOf` también lee.
- `tests/Simulation.Tests/World/Terrain/TerrainEditorArchitectureTests.cs`, sobre `IsAMutator`: «the getters and the one query». `CellsOf` es una segunda consulta y el test la cuenta como cambio. Hoy no falla porque solo la usa el editor. Conviene eximirla junto a `Separates` y decir «queries».

Buscados todos los usos de `ChannelCell`, `IsColumnLocked` y «lower cell» en `src/`: no hay más. `DitchBed.cs:29` y `DitchCells.cs:110` hablan de la cota de la cara, que no cambia con la marca.

### 3. Menor: dos líneas de más de 120 caracteres en archivos tocados (deuda anterior)
`TerrainEditor.cs:189` (130) y `TerrainGridSaving.cs:18` (139). No las añade la rama, pero están en archivos que toca («Antes de integrar, todo lo solucionable», punto 1). Las nuevas cumplen. Hay otras 7 en la carpeta, en archivos que la rama no toca; no se exigen.

## Para la principal
- **Reclamo:** `TerrainGridEditing.cs` está modificado y no figura entre los reclamos de r1166. No choca con ninguna otra sesión. Hay que añadirlo, y también `src/Simulation/Vegetation/FreeCells.cs` para el hallazgo 2.
- **Número de archivos:** con `FreeCells.cs` serían 6 de producción, uno de ellos solo un comentario. No pasa el límite de `CLAUDE.md` («más de 6»).
- **Índice de la épica:** la fila 044 dice 3 archivos y `Lista`.
- **Casos parecidos del hallazgo 1:** anotarlos en `hallazgos-abiertos.md`. Destino propuesto: la historia de lectores de versiones anteriores (D10), prevista para el vertical slice.

## Comprobado
- **Filtro sin modelo:** `comprobar-antes-de-revisar.ps1 -SinCompilar`, 0 avisos; `comprobar-historia.ps1`, sin problemas. No se ha pasado su búsqueda de `using` sin uso, porque cambia el `.editorconfig` del worktree ajeno; la rama no añade ningún `using` en `src/` ni en los tests.
- **Tests** (Debug, `World.Terrain`, `HydraulicWorks` y `FreeCells`): 428 pasan, 0 fallos. No se ha repetido la batería de rápidas ni SimCli: valen los de la ficha, pasados sobre `e255f807d`, el último commit con código.
- **Versión 3:** hash y guardado comparten escritor; el orden de lectura coincide con el de escritura. La marca se lee solo desde la 3 y las versiones de trozo desde la 2, como antes.
- **Rechazo al cargar:** compara cotas ya restauradas, porque los trozos se leen antes que los canales. Una boca válida no puede quedarse sin desnivel después: las dos columnas están bloqueadas.
- **Ocupación al cargar:** `RebuildDerived` usa la misma `TakesUp`, así que la celda es la misma que en vivo.
- **Cambio de marca en una fila existente:** mueve el bit y sube la versión de ocupación; tiene test.
- **El agua no lee la marca:** `ChannelQuantisation` no la copia, como dice la ficha.
- **Orden:** el commit de tests va antes que la implementación, y el fallo inicial es de aserción.
- **Deuda:** TD-389 y TD-517 solo coinciden por carpeta; sus disparadores no se cumplen.
- **Decisión propia** (`InvalidChannel` para la boca sin desnivel, sin motivo nuevo): razonable. El motivo para el jugador lo da la 040.
- **Soak:** no hace falta. Ninguna partida pone aún la marca y el hash sin acequias no cambia.

## Queda apuntado (no se puede solucionar aquí)
- El criterio nuevo que propone la ficha para CA-33 (sembrar y edificar en una boca) espera el sí del usuario.

## Repaso (r1169-repaso-marca, 2026-12-30)
1. **Cerrado.** Conducto y boca comparten byte (bits 0 y 1), y `Write(bool)` ya escribía ese byte como 0 o 1, así que una fila sin boca conserva bytes y hash. La versión 3 admite de 0 a 3; la 1 y la 2, solo 0 y 1; lo demás se rechaza. `TerrainOldSaveTests` compara con bytes escritos a mano en versiones 1 y 2. No pasa por `WorldLoader` porque hoy no puede; la ficha lo dice.
2. **Cerrado.** Los tres comentarios están al día y el test de arquitectura exime a `CellsOf`.
3. **Cerrado.** No quedan líneas de más de 120 caracteres en los archivos de código tocados.

**Comprobado:** el commit de tests va antes que el arreglo. Tests rápidos de `World.Terrain`, `FormatVersion` y `FreeCells` sobre `55d808868` (Debug): 341 pasan, 0 fallos. No se han repetido la batería, las lentas ni SimCli; valen los de la ficha, sobre `92478adb8`, último commit con código.

**Para la principal:** K1 de `hallazgos-abiertos.md` repite el error de la primera revisión. El rechazo es por versión, con o sin tramos u órdenes. Lo que queda para la historia de lectores de D10 es que, al admitir versiones viejas, el hash de esas filas no coincidirá con el del pie.
