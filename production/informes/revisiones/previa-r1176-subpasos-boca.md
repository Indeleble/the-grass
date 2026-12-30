# Revisión previa: r1176-subpasos-boca (obras 051, subpasos al abrir una boca)

Sesión r1179-revisar-051, independiente y de solo lectura, 2026-12-30. Diff `main...sesion/r1176-subpasos-boca`, hasta `6c02336ce`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 4

Serios 1 · medios 1 · menores 2. La deuda solucionable son esos mismos cuatro. Caben en los 5 archivos de producción que la rama ya toca.

## Hallazgos

### 1. Serio: abrir solo la boca de una acequia ya cavada y seca echa los mismos 11.460 L que antes
`WaterSimulation.cs`, `ChannelLengths.After`: el hondo sale solo de las caras nuevas **de ese paso**. Si la boca llega sola, `deepest` es 0 y cuenta únicamente lo que baja su solera (0,1 m con 1 × 0,9). La acequia ya no es nueva y el resumen la trae seca, así que nadie cuenta su hondo.

Medido con `MouthRig`: la acequia sin boca, 12 pasos (sigue seca) y después las caras que faltan, 30 pasos.

| Ancho × hondo, cara | Todo a la vez | Boca sola después | Boca + 1 cara después | Tope de la ficha |
|---|---|---|---|---|
| 1 × 0,9, 1 m | 169 L | **11.460 L** (Courant 2,17) | 169 L | 300 L |
| 1 × 0,9, 1,41 m | 307 L | **412 L** | sin medir | 400 L |
| 0,5 × 0,5, 1 m | 35 L | **77 L** | sin medir | 60 L |

- La ficha lo anota como decisión propia, pero sin medirlo ni decir que deja el defecto original intacto.
- **Cuándo pasa.** La especificación pone como momento de referencia abrir al final el tramo junto al agua. Con dos o más caras en ese tramo va bien; falla si es solo la boca. Hoy no es alcanzable (no hay bocas hasta la 040); después basta un trazo de una cara, y luego la obra por tramos.
- **Arreglo:** con una boca entre las caras nuevas, contar la solera más honda de **toda la tabla** (con las ediciones del paso ya aplicadas), no solo la de las nuevas. Pide guardar la solera junto al largo en `_byFace`. Tras cargar vale igual, porque la primera entrada trae la tabla entera. El límite del agua más honda del resumen se mantiene.
- **Test antes:** la boca sola tras más de R pasos, con los topes de la ficha.

**Casos parecidos:** boca de fila positiva (acequia más honda que el hueco), sola: `deepest` es su propia fila y también se queda corto (leído, sin medir); lo cubre el mismo arreglo si no depende de `drop > 0`. Compuerta que se reabre: ver «Decisiones».

### 2. Medio: tras cargar, una cara guardada que ya no tiene fila se queda como «ya existente»
`ChannelLengths.Loaded` mete con largo 0 todas las caras del estado del agua. La primera entrada trae la tabla entera, pero nada retira las que no vienen en ella, y para ellas no llega un borrado. Si esa cara se vuelve a construir, no cuenta como nueva y N diverge.

Medido con el montaje de `ChannelNewFaceSubstepTests` (fila quitada tras el último paso, guardar, seguir y construirla otra vez):
- sin guardar: `2 263 263 263 2`
- cargada: `2 2 2 2 2`

N distinto da agua y hash distintos. La gemela y la GPU ya tratan este caso (`CpuWaterSolver.ForgetFlowsWithoutARow`, obras 008; `GpuWaterChannels.Apply`); el planificador no. Hoy ningún comando quita canales, así que no es alcanzable todavía; lo será con la demolición.
- **Arreglo:** en la primera entrada tras cargar, **aunque venga vacía** (`edits.Count == 0` sale antes), descartar las caras que sigan con largo 0.
- **Test antes:** el escenario de arriba, con primera entrada vacía y con otra cara en la tabla.

### 3. Menor: el bloque −3 acepta valores que ninguna partida escribe, y no tiene test de sección corrupta
`WaterSaving.ReadNewDitchDepths` solo pide pasos crecientes. Acepta:
- un paso igual o posterior a `nextStep`: `step - entry.Step < R` se cumple hasta que se alcanza, y N queda alto todo ese tiempo;
- un paso de hace R o más, o una entrada con los dos hondos a 0: el juego no los escribe, y el viejo no se vuelve a escribir igual.

Los bloques vecinos sí lo rechazan y lo prueban (`WaterChannelFlowTests.CorruptChannel_FailsNamingIt`, `SectionCutWithinTheChannels_Fails`, `Summary_MarkedWithoutAnyChannelDepth_IsRefused`).
- **Arreglo:** validar contra `nextStep` y R (los resúmenes pendientes), rechazar la entrada a 0 y añadir esos casos y el corte dentro del bloque.

### 4. Menor: huecos de test
- **Dos ediciones en pasos distintos** dentro de la ventana (la lista con dos entradas, que caducan por separado): sin test, ni de N ni de guardado.
- **Cara nueva que se quita:** es una decisión de la ficha y ningún test la fija.
- **Caso del arnés:** guarda siempre desde la gemela (`first` usa `cpu`), y su acequia no tiene boca. Falta exportar desde la GPU con la cara aún nueva, y una boca con agua, cuyo límite sale del resumen de la GPU.

## Decisiones aplicadas
- **Cara reeditada, no cuenta como nueva: de acuerdo.** Una compuerta en la boca o más adentro tiene el agua retenida detrás, y el resumen ya la cuenta (el hueco de la boca cuenta como zanja). Razonado, sin medir.
- **Cara nueva quitada, sigue contando hasta R pasos: de acuerdo.** Solo da subpasos de más, y es determinista.
- **Boca con el hondo de su mismo paso (obra por tramos): no**, es el hallazgo 1.
- **Límite del hueco y versión 4 de la sección: de acuerdo.** El bloque solo se escribe con caras nuevas, como los de canales y hondo de zanja.
- **Margen de × 1,5 por velocidad:** decisión del usuario, no es hallazgo. No tapa el 1.

## Caso de GPU escrito después de implementar
No es hallazgo. El planificador es común a los dos solvers y su test sí falló antes por aserción (`[2, 263, 263, 263, 2]` frente a `[2, 2, 2, 2, 2]`). El caso compara con valores fijos, no solo un solver con otro: sin la regla, los primeros pasos no darían los subpasos de zanja llena. La ficha lo declara. Lo que le falta está en el 4.

## Comprobado
- **Ventana exacta:** el paso s + R planifica con el resumen de s, y la cara cuenta de s a s + R − 1.
- **Guardar y cargar con la cara aún nueva:** mismo N y mismo hash; el bloque va antes de `nextStep` y se lee en el mismo orden, también sin canales. Un paso rechazado no deja rastro. Los máximos y mínimos no dependen del orden.
- **Sin acequias:** no se escribe nada nuevo y N sale igual.
- **TDD:** `1bfb8ceec` (test) va antes que `3fa93996a`; fallos iniciales por aserción.
- **Filtro:** `comprobar-antes-de-revisar.ps1`, 0 avisos. Deuda: EXACTA TD-485 con destino (046b de hidrología); CARPETA TD-434 y TD-452, sin disparador cumplido.
- **Tests en Release:** historia y bocas 31 pasan; rápidos de agua 863 pasan; lentos `Water.Channel*` 85 pasan y 5 omitidos (los conocidos); 0 fallan.
- **Arnés:** recompilado con el código final (el binario era anterior a la última edición del planificador), los cinco casos de subpasos pasan; gemela y GPU `157 157 157 36 …`, cargada en la GPU `157 157 36 …`.
- **No pasado:** la solución entera, los demás lentos de agua y SimCli; me apoyo en la ficha (`53c88b320adbd892`).

## Para el repaso
Los hallazgos 1 y 2 cambian N solo con acequias. Tras los arreglos: tests de la historia, lentos de `Water`, los cinco casos del arnés y el hash de SimCli una vez. Corregir también en la ficha las decisiones 2 y 3 y la línea de guardado.
