# Revisión previa: r362-terraformacion-043

> **Revisor**: sesión r366-previa-r362 (solo lectura, Opus) · **Fecha**: 2026-12-19 · **Rama**: `sesion/r362-terraformacion-043` (4 commits, e30cb9fd..381181f9) · **Historia**: `production/stories/terraformacion/historia-043-cierre-cuenta-solo-tierra-reservable.md` · **Origen**: H2 de `2026-12-19-terraformacion-revision-independiente.md`

## Filtro sin modelo
- Premisas: `comprobar-premisas.ps1` no aceptó la copia temporal del archivo de la rama (avisa «no existe» y da «sin hallazgos» sin leerla). Se buscó a mano en el diff de `src/`: ni `DateTime`, ni `Random`, ni `GetHashCode`, ni Godot.
- Batería: último registro `production/informes/baterias/2026-12-19-bateria-b.md` (PASS, de `main`). La rama no se ha compilado aquí; la ficha da las rápidas en verde (8678) y la lenta de `World` 1/1.

## Comprobado sin defecto
- **Mismo recuento que `Reserve`**: `AvailableEarthCm3` (`EarthReservations.cs:82-90`) suma `CandidatesFor`, la misma lista que usa `Reserve` (`:60-62`). `SourcesNear` (`StockpilePlacement.cs:59-60`) no tiene radio: solo filtra los mojados y ordena, así que el origen `(0, 0)` no cambia el conjunto, y la suma no depende del orden. Se trunca igual, por candidato (`CandidateOf`, `:189-198`). El comprometido de un acopio mojado, de un sitio que no es acopio o de un lote que ya no existe queda fuera en los dos. El comprometido partido entre acopios se trunca por partes en los dos (eso es H4, de la 045). `Reserve` solo comprueba el total (`soilHave + bareHave`), así que una reserva puede tomar justo lo que `AvailableEarthCm3` cuenta.
- **Quién lo llama**: solo `CancelWorkOrderHandler.cs:110` (Grep). `ClosingBatters.cs:194` lee `run.EarthCm3`, que sale de `ClosingRequest.EarthCm3`, y no llama a la función. Nadie depende de la suma antigua.
- **Hash y determinismo**: el cambio solo afecta a `Close`. Una partida sin cancelaciones no cambia. No se recorre ningún `Dictionary` ni `HashSet` nuevo.
- **Solape con H4 (045)**: el test del resto de 399 cm³ (`EarthReservationTests.cs`, `AvailableEarth_CountsWholeUnitsOfEachLot`) comprueba lo que pide CA-H043-1 («redondea a unidades como `Reserve`») y no cambia el redondeo de `Reserve`. Es legítimo y no invade la 045.
- **Fallo inicial**: los tres tests fallan por aserción y hay uno por criterio (70000000, 20000399 y ningún `NoEarth`). Es válido para CA-1 y CA-3, y para la parte `NoEarth` de CA-2 (ver M1).
- **Ficha**: 1 archivo de producción, `## Evidencias` y `## Revisión de código` presentes, el commit `test` va antes que el `fix`.

## Hallazgos

### M1 (medio) · El test de cruce no comprueba la mitad de CA-H043-2; su segunda aserción no puede fallar
- `CancelClosingTests.cs:190-191`: `Assert.DoesNotContain(ClosingSegments(order), id => StateOf(id) == SegmentState.WaitingForEarth)`. Un tramo de cierre **nunca** puede pasar a `WaitingForEarth`: la transición lo prohíbe (`SegmentState.cs:38`, `... && !isClosing`). Un relleno de cierre que no encuentra tierra se queda en `Pending` sin reserva (como en `Reserve_AClosingFillWhoseEarthComesFromAClosingCut_IsServedWhenTheCutIsDone`). La aserción se cumple siempre, con el arreglo y sin él.
- El commit 1aceeefd, anterior al `fix`, cambió las dos aserciones que sí distinguían el caso: `Assert.Equal(WorkOrderState.Cancelled, ...)` y «ningún tramo de cierre `Fill`». No es un ajuste para que el test pase con el arreglo, porque seguía fallando por `NoEarth`. Pero debilita el test, y la ficha no explica por qué se cambiaron. El encargo queda `Closing` seguramente por el tajo real de la fila 0, que está excavada junto a la fila 1, que no se terminó. Sin aserción no se distingue de un `Closing` por esperar tierra.
- La ficha promete «el encargo no se queda `Closing` hasta que el acopio se seque» (CA-H043-2, marcado `[x]`). Nada lo comprueba.
- Escenario: una regresión deja un borde con `NoEarth` pero planea otro talud de relleno contando la tierra del acopio mojado. Ese relleno se queda en `Pending` sin reserva y el encargo se queda `Closing` hasta que el acopio se seque. El test sigue en verde.
- Arreglo (solo test): tras `Cancel`, aplicar los tramos de cierre `Cut` y pedir `Reserve` de los `Fill` de cierre. Después comprobar que todo relleno de cierre tiene reserva (o que no hay ninguno) y que, aplicados todos los tramos, el encargo llega a `Cancelled`. Hay que quitar la aserción de `WaitingForEarth` o sustituirla.

### m1 (menor) · Comentario de `AvailableEarthCm3` desfasado
- `EarthReservations.cs:80-81`: dice «from the free earth of every stockpile and from what the cuts of its order keep». Ahora deja fuera los acopios mojados, cuenta el comprometido solo si su acopio es fuente y cuenta en unidades enteras de 400 cm³.
- Escenario: quien lea la firma volverá a esperar la suma de H2. Arreglo: «what a fill could reserve now: whole units of the stockpiles that are sources (not wet), what the order keeps in them included».

## Pendiente que no es hallazgo
- Hash con SimCli: lo mide la principal en la tanda. No se espera cambio salvo en partidas con cancelación.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
