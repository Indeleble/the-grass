# Previa de `sesion/r750-fichas-errores` (r751, solo lectura)

Diff `main...sesion/r750-fichas-errores` (`19a9008a`): 8 fichas nuevas, sin código. Contrastado leyendo `src/` en `814b3ac6`; no se ha ejecutado nada. Filtro sin modelo: no aplica (solo fichas).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3

## Hallazgos que bloquean
1. **Serio** — textos 027, CA-H027-4 y su `[PREGUNTA]`: contradicen el ADR-0027 D5 (`adr-0027-traduccion.md:158`: «Una traducción puede usar `X_gender` aunque `en` no lo use»; igual en `:205`). Escenario: base `en` «{resource} depleted» y base `es` con `{resource_gender, select, …}`, el caso normal porque el inglés no tiene género. Con la firma deducida solo del inglés sigue siendo «no entregado» (`EntryValidator.cs:189-194`) y bloquea el arranque: TD-410 no queda pagada. Corregir: deducir el tipo de los sufijos usados en cualquier idioma, siempre que el inglés tenga el hueco `X`; CA-3 añade ese caso (inglés sin sufijo, español con él) y CA-4 pasa a «`X_gender` sin hueco `X` en el inglés da error».
2. **Serio** — recursos 021: falta la tercera vía de gastar una reserva ajena, `PickUpHandler` (`TransferHandlers.cs:105-119`, `TransferSource.Reserved`), que usa los mismos `CanUnreserve` y `ReservationPart`. Escenario: el mod B recoge lo reservado por A y se lo lleva; o, si el titular por defecto es el puerto interno, A ya no puede recoger lo suyo. Corregir: añadir `TransferHandlers.cs` (3 archivos) y un criterio. Decidir además quién recoge lo del puerto interno: terraformación reserva por él (`EarthReservations.cs:124-128`) y el transporte recoge con un comando de sistema (doble en `EarthReservationTests.cs:602-610`); CA-H021-4, extendido sin más a recoger, rompería ese flujo.
3. **Medio** — recursos 020, archivos mal contados. (a) Falta `TransferHandlers.cs`: `HoldArithmetic` (`:11-60`: `Plus`, `Minus`, `ShareFor`) suma, resta y reparte los `Hold` campo a campo; sin tocarlo, `Unset`, `Reset` y la entrega pierden los titulares y fallan CA-H020-3 y 4. (b) El emisor no queda por comprobar: es un índice por orden de IDs (`EmitterTable.cs:50-54`), y el ADR-0012 (`:88`) y `CommandQueueSaving.cs:75` guardan IDs de texto. `ResourceState` no recibe la tabla de emisores: hay que pasársela en `SessionStates.cs:79` (hoy reclamado por r748). Con ambos y los 4 de la ficha salen 6. Corregir: quitar `StorageSites.cs` (le basta el titular por defecto) y dejar 5, o partir la historia.

## Menores (no bloquean; se pueden aplicar en el mismo arreglo)
- comandos 020, CA-H020-2: `FeedStep` solo puede comparar al paso siguiente; decir cómo se comprueba el último paso del registro (p. ej. un cierre explícito).
- necesidades 018, CA-H018-2: `NeedErrors` sale antes en las necesidades `condition` (`NeedsRules.cs:36-39`), y el esquema les admite `lethal`; decir que el criterio también las cubre.

## Correcto
- **Defectos y «hoy falla»**: los de comandos 020, geometría 025, necesidades 018, publicación 019, contenido 038 y el resto de textos 027 existen en las líneas citadas y sus criterios de fallo no se cumplen hoy. En la 025, el ejemplo da un radio de unos 100 km con la tolerancia de 1 mm de `junctions.jsonc:23`.
- **Archivos**: comandos 5, geometría 1, necesidades 5, publicación 3, contenido 2 y textos 5; no falta ninguno. En la 038, `ParameterBinding.CheckedBy` permite validar sin tocar `BaseGameContent.cs`.
- **Carga del cierre diferido**: `Header.Step` son los pasos completados (`SessionLoad.cs:176`), así que `Header.Step + 1` es el paso siguiente, como dice CA-H020-4.

## Puntos descartados: los cuatro se sostienen como descartados
- **TD-161**: `FittedPart` da `End` e `IsAdjusted`; `CurveModes` no tiene llamadas en `src/`.
- **TD-393**: `RoadTypeValidator.cs:43-46`, registrado en `BaseGameContent.cs:166`.
- **TD-395**: `SpeciesBinding.cs:53` y `MapGenerationBinding.cs:158` usan `TryVolume`, que rechaza lo que no es múltiplo exacto (`QuantityConverter.cs:218-222`).
- **TD-422, subpasos**: los datos base tienen 8 y 2, y ningún invariante los liga; la mitad del presupuesto sí sigue viva y está en la 038.
