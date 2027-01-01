# Revisión previa: r1202-bocas (obras 041)

> Sesión `r1207-revisar-041`, solo lectura · 2026-12-31 · diff `main...sesion/r1202-bocas` (`9547a4c90`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

> Recuento tras el cuarto repaso, `r1214-repaso-041` (2026-12-31), al final: ninguno abierto; el usuario ha cambiado la regla del hueco y los hallazgos 4, 7, 9, 10, 11 y 12 (alturas) quedan superados. Antes: Recuento tras el tercer repaso, `r1211-repaso-041` (2026-12-31), al final: hallazgos 11 y 12. El segundo (`r1210`) dejó 2 abiertos, el 9 y el 10; el primero (`r1208`), 3. La primera pasada dejó 5 hallazgos y 1 deuda; los apartados siguientes son los suyos, sin cambios.

Repartir la cadena, la captura y el paso al manejador están bien. Falla `DitchMouths.Cut`: en arcos pierde trozos y en esquinas mete la acequia en el hueco.

## Filtro sin modelo
- `comprobar-premisas`, `comprobar-historia`, `validar-docs` y `git diff --check`: limpios. `comprobar-deuda`: EXACTAS TD-437 y TD-445, bloqueadas por decisión del usuario, como dice la ficha.
- `comprobar-antes-de-revisar.ps1` no se ha pasado entero: modifica `.editorconfig` mientras compila. Queda sin repetir la búsqueda de `using`.
- Tests repetidos: `Preview` y `BuildDitchTests`, 231 superados. Rápidas enteras y lentas: las cita la ficha, no se han repetido.
- **Barrido aleatorio** (en memoria, sobre el ensamblado de la rama y con el `World` de sus tests): trazos de una sola recta o arco en un mapa de 32 × 32, con un hueco recto o diagonal de 1 a 5 celdas. 56 726 rectas y 58 438 arcos con algún corte, evaluados y enviados al manejador real.

## Hallazgos
1. **[SERIO] En un arco, un trozo de la acequia desaparece sin aviso y el resto se construye.**
   - **Dónde**: `DitchMouths.cs:85-107` y `165-188` (`Cut`, `Near`); lo omite `DitchPlanEvaluator.cs:127-135`.
   - **Medida**: 2 947 de 58 438 arcos (5 %). En 2 608 el plano lleva comando con los trozos que quedan; en 339 no queda nada. En rectas sueltas, ninguno; en trazos de varias rectas, algunos. La ficha dice «no se ha visto».
   - **Ejemplos**: (30000,8000)→(41000,50000), flecha −9413, río en las columnas 13 y 14: se esperan 2 y sale 1, construible. (21000,36000)→(50000,47000), flecha −104, fila 18: no sale nada.
   - **Causa probable**: `At` lleva el corte al círculo, y la cuerda por la que se cruzó la orilla puede separarse de él hasta 10 mm (`ArcSampling.ToleranceMm`); `Near` solo busca a 2 mm de lado y 8 de avance. Además, el inicio se elige con el arco hasta el final y no se vuelve a buscar cuando cortar el otro extremo cambia las cuerdas.
   - **Consecuencia añadida**: si se pierde el primer trozo, `isFirst: parts.Count == 0` (`:130`) pasa la toma ajustada al segundo.
   - **Arreglo**: que la búsqueda cubra la tolerancia de las cuerdas y pruebe los dos extremos juntos. Si aun así no hay corte, no callar: devolver el trozo como no construible con su motivo, para que la regla 27 pare el plano entero. La toma va con el primer tramo de `Split`, no con el primero que sale.

2. **[SERIO] Si el trazo pasa por una esquina de la rejilla, el trozo recortado entra en el hueco.**
   - **Dónde**: `DitchMouths.cs:106`, `112` y `118`: solo se comparan la primera y la última celda. La ficha lo acepta («puede tomar una esquina por la otra celda»), pero esa otra celda puede ser hueco.
   - **Caso A, el plano no se puede construir**: recta (52000,13000)→(30000,46000) con agua en la columna 25. El corte cae en (50001,15999), pasa por dos celdas de agua y la boca queda entre ellas: `ditch_mouth_without_hole`. Pasa en 234 de 17 993 rectas con puntos en metros enteros y río recto (1,3 %), y en 7 de 18 699 con puntos libres. El jugador ve un motivo falso.
   - **Caso B, se construye dentro**: (10000,22000)→(34000,28000) con río diagonal: construible, con caras interiores en el hueco. 42 casos. Incumple el criterio 3 («sin ninguna cara dentro»).
   - **Arreglo**: aceptar un corte solo si ninguna celda interior del trozo es hueco; `Cut` necesita saber cuáles lo son. Va con el arreglo del 1.
   - **Tests de 1 y 2**: `Cut_AtAnyAngle_…` solo mira los extremos y tres flechas desde un mismo punto. Añadir, en rojo antes, los ejemplos de arriba y un barrido con semilla fija que compare el número de trozos, las celdas interiores y el manejador.

3. **[MEDIO] Una esquirla de tierra impide construir todo el trazo.**
   - **Dónde**: `DitchMouths.Split` da un tramo por cada celda de tierra entre huecos, aunque el trazo solo le roce la esquina.
   - **Escenario**: (32000,40000)→(52000,50000) sobre un río diagonal: 4 trozos y el tercero `ditch_face_too_short`. Con la regla 27, no se construye ninguno. 123 de 56 726 rectas, casi todas con río diagonal. El jugador no dibujó ese trozo ni puede quitarlo.
   - **Arreglo**: descartar el tramo con las dos bocas cuyo largo no llega al mínimo de una cara, como si fuera hueco. La especificación no lo dice: `[PREGUNTA]` con esa recomendada.

4. **[MEDIO] Un trazo entero sobre un cauce o una zanja ya rellenados desaparece sin decir nada.**
   - **Dónde**: `DitchMouths.cs:141-163` (sin tierra en la cadena nada deja de ser hueco) y `DitchPlanEvaluator.cs:103-106`. Leído en el código; la ficha lo declara como `[PREGUNTA]`.
   - **Frente a los criterios**: el 7 dice que una celda rellenada «deja de ser hueco», y el caso límite solo descarta el trazo que está dentro de uno.
   - **Arreglo**: comparar también con las vecinas de tierra de fuera de la cadena, y restar de los candidatos las celdas `Filled` de los encargos posteriores: la captura ya las trae y `HoleCandidates` (`:80-89`) no las mira.

5. **[MENOR] `DitchMouths.cs` tiene 394 líneas; el orientativo es 300.**
   - **Sí es un defecto**: mezcla dos responsabilidades. `Path`, `Place` y `Edge` (unas 195 líneas) son geometría de un trazo y no saben de huecos. «Era un séptimo archivo» no es motivo: el tamaño no lo convierte en deuda («Antes de integrar, todo lo solucionable», 3).
   - **Arreglo**: sacarlos a un archivo propio en un commit `refactor`, después de 1 y 2. Es la deuda solucionable de la cabecera. El límite de 6 archivos obliga a consultar: la principal tiene que dar el sí al séptimo.

## Lo que se pedía mirar y está bien
- **El manejador acepta lo que da el evaluador**: 114 379 comandos enviados, 0 rechazos. Los dos usan `DitchSurvey`.
- **Entrar y salir varias veces, empezar o acabar dentro, dos bocas en un trozo**: `Split` y las bocas son correctos; lo que falla es el corte (1 y 2).
- **`GameSession.cs`, sexto archivo: no es un defecto.** Cabe en el límite de 6, solo añade una lectura, y el cauce no tiene otro camino hasta la herramienta. Al cargar, el terreno sale otra vez de la semilla.
- **Captura**: el cauce se pide una vez por `CaptureBuilder`.

## Decisiones [PREGUNTA] frente a la especificación
| Decisión | Juicio |
|---|---|
| Corte 1 mm dentro del hueco | Correcta: en la orilla exacta no se cruza la cara. |
| Largo de un arco ± 2 mm | Razonable, por ADR-0020 D2; no se ha medido. El criterio 5 sigue sin marcar: que lo acepte el usuario. |
| Omitir el trozo sin corte | **No**: contradice las reglas 27 y 32 (hallazgo 1). |
| Cadena sin tierra, descartada | **No** si está rellenada (hallazgo 4). |
| Orilla que no queda por encima: deja de ser hueco en cadena | Decide el usuario, con la medida de abajo. No cuenta como hallazgo. |

**Medida para la última**, en el valle de los tests (una sola semilla), con rectas de 160 m al azar: no se cortan 141 de 10 785 pasos por el cauce (1,3 %), 474 de 5 145 por ramblas (9 %), 51 de 8 782 por la charca y ninguno por los meandros. Los ejemplos vistos son pasos de 1 a 4 celdas, no cruces anchos. Alternativa: que baste con estar por debajo de una de las dos orillas; cortaría más ramblas, pero la boca del lado bajo la rechazaría el manejador (`ditch_mouth_without_hole`), así que exige más cambios.

## Repaso de `3e8e5ed85`..`09799c765` (r1208, 2026-12-31)
**Los cinco de arriba**: 2, 3 y 5 cerrados. Del 1 queda un caso (hallazgo 6) y el arreglo del 4 trae un defecto nuevo (hallazgo 7). El test va antes que el arreglo y el refactor, aparte.

**Pruebas**: `Preview` y `BuildDitchTests`, 205 superados. Rápidas enteras, lentas y `comprobar-antes-de-revisar.ps1`: no repetidas.

**Barrido repetido**, con semillas nuevas, sobre el ensamblado de la rama:
- Con comprobación propia, 160 000 trazos de una recta o un arco: 43 824 con corte, 0 rechazos del manejador, ninguna excepción y 1 plan no construible. Los tramos de tierra sin acequia pasan de 50 mm en 7 casos, todos arcos que rozan la orilla (el mayor, 1,5 m).
- Con el barrido de la rama, otros 100 000 (5 clases): 0 fallos.
- Trazos casi pegados a una orilla, que ninguno de los dos cubre: de ahí sale el hallazgo 6.

6. **[MEDIO] Un trazo largo pegado a la orilla sigue desapareciendo sin aviso.**
   - **Dónde**: `DitchMouths.cs:222-226` (`IsSliver`, rama `IsAlong`): no pone límite al largo.
   - **Ejemplo**: recta (31992,54401)→(32001,7403) con agua en la columna 16. Son 41,8 m de tierra en 22 caras, a 8 mm de la orilla como mucho: 0 acequias, ningún motivo y ningún comando.
   - **Medida**: 6 000 trazos con los extremos a ± 10 mm de la línea de la orilla: 1 253 pierden más de 1 m (695, más de 10 m) y en 37 de ellos el resto del plan se envía sin ese trozo. A mano alzada es muy raro, pero el jugador sí lo dibujó. `IsAlongTheShore` (`DitchPlanEvaluatorTests.Cuts.cs:372`) da por bueno lo mismo, así que el barrido no lo ve.
   - **Arreglo**: descartar por `IsAlong` solo si el trozo es corto (por ejemplo, menos de una celda); si no, rechazarlo con su motivo, como los demás sin corte. El mismo límite en el test, y este ejemplo en rojo antes.

7. **[MEDIO] Una zanja abierta en terreno rellenado se toma por tierra y la acequia la cruza sin partirse.**
   - **Dónde**: `DitchMouths.cs:86` (`IsFilled`): `FillCount > 0` también vale para el relleno anterior a la zanja, que queda debajo de ella.
   - **Ejemplo ejecutado**: explanada rellenada 2 m, zanja de 1 m de hondo que sale por su borde a terreno más bajo, y un trazo que la cruza. Sale 1 acequia construible, que el manejador acepta; con las mismas cotas sin relleno, salen 2. Si la zanja no sale a terreno más bajo, también salen 2.
   - **Consecuencia**: incumple el criterio 3 (dos acequias) y el 7: la celda está 1 m más baja que su vecina de tierra.
   - **Arreglo**: en una zanja, contar como rellenada solo la celda que esté en `Filled` de un encargo posterior al último que la excavó, y mantener la comparación de cotas. Test con ese ejemplo.

8. **[MENOR] Comentarios en `DitchPlanEvaluatorTests.Cuts.cs`**: el de la línea 272 mide 162 caracteres y los de 310 y 311 son dos frases sueltas sobre lo mismo. Recortar y unir.

**Lo que se pedía juzgar**
- **2 de 250 000 con `ditch_faces_mismatch`: aceptable.** Aquí, 1 de 43 824 con corte. No se calla, para el plano entero (regla 27) y basta mover el trazo unos centímetros. Para la 016: el texto de ese motivo tiene que decirle al jugador que mueva el trazo.
- **No restar sin más las celdas `Filled`: correcto, cumple el criterio 7.** Una celda a medio rellenar sigue más baja que la tierra y sigue siendo hueco (`Evaluate_AlongABedFilledHalfway_IsDiscarded`). Rectifica el arreglo propuesto en el hallazgo 4. Lo que falla es lo contrario (hallazgo 7).
- **Descarte de esquirlas**: por el largo mínimo (5 mm de media por cara) está bien, también con una sola boca. Por cercanía a la orilla, no: hallazgo 6.

## Segundo repaso, `501d5bd3c`..`b5283b225` (r1210, 2026-12-31)
**Hallazgos 6, 7 y 8: cerrados.** Quedan abiertos el 9 y el 10, los dos en `DitchHoles.cs`. Los tests van antes que el arreglo y el refactor, aparte.
- **6**: el ejemplo se rechaza con `ditch_faces_mismatch`. En 6 000 trazos nuevos a ± 10 mm de una orilla (rectas y arcos, filas y columnas), ninguno pierde más de 2 m en silencio; 16 pierden entre 1 y 2 m, dentro del límite de una celda.
- **7**: el ejemplo da 2 acequias, y también la zanja vuelta a excavar. Las rellenadas a medias con salida, también, salvo el caso del hallazgo 9.
- **8**: comentarios unidos y recortados.

**Pruebas**: `Preview` y `BuildDitchTests`, 213 superados. `comprobar-premisas` y `comprobar-historia`, limpios. Rápidas enteras, lentas y `comprobar-antes-de-revisar.ps1`: no repetidas.

**Barrido repetido**, con las comprobaciones de la rama y semillas nuevas: 50 000 trazos (10 000 por clase), 0 fallos. El nuevo orden de los cortes en `DitchCutPath` (primero sobre el círculo, luego sobre la cuerda) no pierde trozos ni cambia las rectas.

9. **[MENOR] Un hueco a medio rellenar, más ancho que largo y con salida a terreno más bajo, no parte la acequia.**
   - **Dónde**: `DitchHoles.cs`, `IsBetweenHigherBanks`: solo mira la dirección en la que las orillas están más cerca, y aquí esa es la de la salida.
   - **Ejemplo ejecutado**: zanja de 5 celdas de ancho y 4 de largo, de 1 m, rellenada 50 cm, con salida por un extremo; un trazo que la cruza a lo ancho da 1 acequia construible sin bocas. Con 7 de largo salen 2. La celda está 50 cm por debajo de las dos orillas del trazo: incumple los criterios 3 y 7.
   - **Arreglo propuesto**: si en el trazo la celda queda por debajo de la tierra de los dos lados del hueco, es hueco sin mirar `IsFilledBack`, que solo hace falta cuando el trazo no toca tierra a los dos lados. Test con ese ejemplo.

10. **[MEDIO] Un trazo a lo largo de una zanja desaparece sin aviso si se excavó el terreno de alrededor hasta su fondo.** Es anterior a estos commits; no lo vieron los repasos previos.
   - **Dónde**: `DitchHoles.cs`, `IsFilledBack`: solo descarta celdas con relleno. Una zanja que dejó de ser hueco porque se rebajó lo de alrededor sigue contando como hueco si el trazo no sale de ella.
   - **Ejemplo ejecutado**: zanja en la fila 5, el resto excavado después sin forma (una explanada) a la misma cota, trazo por la fila 5: 0 acequias y ningún motivo. Es el caso del hallazgo 4, por corte en vez de por relleno, e incumple el criterio 7.
   - **Arreglo propuesto**: comparar también con la tierra de fuera las celdas de zanja sin relleno, manteniendo la regla de las dos orillas para la zanja abierta con salida. Test con ese ejemplo.

**Largo de los arcos: la medida de la sesión es correcta, pero su muestra se queda corta.** Con su semilla sale lo mismo: 1 104 trozos, la curva siempre dentro de ± 2 mm (máximo 1,96) y 134 (12 %) fuera por cuerdas, hasta 6,6 mm. Con ocho semillas, 8 984 trozos: por cuerdas, 1 148 (13 %), hasta 10,9 mm; por la curva, 11 (0,1 %), hasta 10 mm, así que «en todos» solo vale para esa muestra. En esos 11 el corte queda fuera del círculo, de 2,6 a 9,5 mm. Decide el usuario; no cuenta como hallazgo.

**Para el usuario, no cuenta como hallazgo**: una zanja rellenada hasta su cota original en una hondonada natural sigue siendo hueco aunque quede solo 1 cm por debajo de sus orillas, y parte la acequia en dos (ejecutado). Cumple el criterio 7 a la letra, pero roza el 6 («una hondonada natural no es hueco»). Si molesta al jugar (016), haría falta una profundidad mínima en `data/`.

**Octavo archivo**: solo separa código de la historia; no es hallazgo.

## Tercer repaso, `6236d81c6`..`cdfc51574` (r1211, 2026-12-31)
**Hallazgos 9 y 10: sus ejemplos, cerrados.** Quedan abiertos el 11 (el resto del 10) y el 12 (lo trae el arreglo), los dos en `DitchHoles.cs`. Los tests van antes que el arreglo.

**Pruebas**: `Preview` y `BuildDitchTests`, 232 superados. `comprobar-premisas` y `comprobar-historia`, limpios. Los ejemplos de abajo, ejecutados en memoria con el `World` de los tests. Rápidas enteras, lentas y `comprobar-antes-de-revisar.ps1`: no repetidas.

11. **[MEDIO] El terreno excavado alrededor solo cuenta si esa obra se confirmó después de una zanja; si no, el trazo sigue desapareciendo sin aviso.**
   - **Dónde**: `DitchHoles.cs:86` y `127` (`_levelled`) lee las obras sin forma de `Excavations`, pero `WorkOrders.Excavations.cs:25` no publica las anteriores a la primera obra con forma. Leído en el código; los ejemplos ponen a mano lo que se publicaría.
   - **Ejemplo A**: cauce en la fila 5, todo lo de alrededor excavado a su cota y ninguna zanja en la partida; trazo por la fila 5: 0 acequias y ningún motivo. Con esa obra en la lista sale 1, construible. `Evaluate_AlongAHollowWithTheGroundDugAround_…(false, …)` la pone en la lista sin ninguna zanja, lo que el juego no publica: por eso pasa.
   - **Ejemplo B**: explanada de 1 m y, después, una zanja a la misma cota que la ensancha por un borde; trazo a lo largo de esa franja: 0 acequias y ningún motivo. Con la explanada en la lista sale 1.
   - **Consecuencia**: incumple el criterio 7 (la celda no está más baja que su vecina de tierra), y el jugador no ve por qué no sale nada.
   - **Arreglo propuesto**: no depender de quién excavó la tierra de al lado: que baste cualquier tierra que no quede más alta, y quitar `_levelled`. Las celdas entre dos orillas más altas ya quedan fuera por `IsBetweenHigherBanks`. Sin probar: tiene que pasar los barridos de `Holes.cs`. Tests con A y B y la lista tal como se publica.

12. **[MEDIO] En una curva del cauce rellenada por encima de una de sus orillas, un trazo a lo largo del relleno desaparece sin aviso.**
   - **Dónde**: `DitchHoles.cs:161-173` (`IsBetweenBanksOfBed`), segunda condición. Con una orilla más baja y otra más alta toma el paso por una salida y mira la otra dirección, que en una curva da dos veces con la misma orilla, la alta.
   - **Ejemplo**: cauce curvo de 3 celdas de ancho, orilla oeste 20 cm por encima del relleno y orilla este 20 cm por debajo; trazo de 12 m por el relleno: 0 acequias y ningún motivo. Con la orilla este a la cota del relleno sale 1, construible. A través, bien en los dos casos.
   - **Consecuencia**: el relleno está por encima de su orilla este y no es hueco (criterio 7). Vuelve el hallazgo 4 en ese caso; por lectura, antes de `444195133` salía bien.
   - **Arreglo propuesto**: que la otra dirección solo decida si da con las dos orillas del cauce y no dos veces con la misma, o mirar si se llega sin subir a la orilla baja por un lado y no por el extremo. Test con ese ejemplo, sin perder el del hallazgo 9 en un cauce.

**`IsLevelWithTheLand`, lo demás**: no seguir la letra de los hallazgos 9 y 10 está justificado. Buscar las orillas a través del eje de la zanja es correcto, y el recorrido no se escapa por el extremo abierto.

**No cuentan como hallazgo, con su destino**
- **Una orilla rebajada en un solo punto**: por lectura, un trazo a lo largo de la zanja que pase por ahí la toma entera por tierra. Es la decisión ya tomada para la zanja en ladera: se mira jugando, en la 016.
- **Coste**: en una zanja en ladera de 32 × 8 celdas, evaluar un trazo de 31 celdas tarda 24 ms en Debug; los demás ejemplos, de 0,6 a 4 ms. El recorrido se repite por cada celda y crece con la zanja. No se ha medido en Release ni con zanjas mayores: medirlo en la 016, moviendo el cursor. Si se nota, guardar el resultado por celda.
- **Largo de los arcos y profundidad mínima de una hondonada**: decididos por el usuario. La ficha aún dice ± 2 mm y deja el criterio 5 sin marcar: actualizarla a 1 cm con los arreglos.

## Cuarto repaso, `ccfbb320c`..`6d103b5d3` (r1214, 2026-12-31): regla nueva
**Regla del usuario (2026-12-31)**: hueco es el agua generada del mapa o una zanja excavada por orden, sin rellenar; no se miran alturas. La familia de alturas (4, 7, 9, 10, 11 y 12) queda superada. **Sin hallazgos nuevos.** El test va antes que el arreglo.

**Pruebas**: `Preview` y `BuildDitchTests`, 218 superados. `comprobar-premisas`, `comprobar-historia` y `git diff --check`, limpios. Rápidas enteras (las cita la ficha), lentas y `comprobar-antes-de-revisar.ps1`: no repetidas.

**1. La regla está bien implementada** (`DitchHoles.Contains` y `OpenTrenchesOf`).
- El agua deja de ser hueco con cualquier relleno. La zanja, solo con uno de su orden o de otra posterior: excavada sobre relleno, o vuelta a excavar, sigue siendo hueco. Una obra sin forma (camino, explanada) no lo es.
- La roca de los afloramientos también cuenta como relleno en la columna, y habría tapado un hueco. No coincide con el agua en ninguna celda de los cinco valles medidos.
- **Los 9 tests borrados no dejan nada vigente sin cubrir.** Siete distinguían orillas, ejes, ángulos o terreno de alrededor, que el código ya no mira. El del cauce a medio rellenar afirmaba lo contrario de la regla y lo sustituye `Evaluate_AcrossWhatWasFilledHalfway_…`. El de no leer fuera de la captura cubría una búsqueda de orillas que ya no existe.

**2. Un trazo normal sigue cortando con sus bocas.** Medido con el evaluador de la rama en cinco valles generados (semillas `1` y `valle-1` a `valle-4`), con rectas de 60 m al azar que cruzan agua de lado a lado:

| Agua | Pasos | Con las dos bocas | Con una | Con ninguna |
|---|---|---|---|---|
| Cauce | 13 135 | 13 052 (99,4 %) | 57 | 26 |
| Ramblas | 7 153 | 6 218 (86,9 %) | 696 | 239 |
| Meandros | 8 885 | 8 818 (99,2 %) | 27 | 40 |
| Charca | 6 740 | 6 691 (99,3 %) | 49 | 0 |

- «Con boca» es que la celda del hueco queda más baja que la orilla, la condición que aplica `StretchOf`. Donde falta, la acequia se parte igual, sin la marca: es la decisión propia de la ficha.
- El número de acequias es el de tramos de tierra, salvo en 29 trazos de unos 24 000, donde no coincide. En los 12 mirados hay un tramo de 1 o 2 caras: encaja con las esquirlas que se descartan a propósito.
- Los planes sin comando lo son solo por `ditch_too_deep`, el tope de hondo de siempre; ninguno por la boca ni por el corte.
- La zanja no está en esa medida: la cubren `Evaluate_AnyHollow_…` (756 huecos por clase, enviados al manejador) y los cruces de `Cuts.cs`.

**3. Criterios de la ficha.** Los dos textos son coherentes con la regla nueva, pero les falta concreción. Redacción recomendada, que aprueba el usuario y escribe la principal; después se pueden marcar, porque sus tests ya pasan:
- **Criterio 2**: «Empieza dentro de un hueco: se corta en la celda del hueco pegada a la orilla. Acaba dentro: igual. Ese extremo es boca (`OpensAtStart`, `OpensAtEnd`) si la celda del hueco está más baja que la de la orilla; si no, la acequia acaba en esa misma celda sin marca de boca». La altura decide solo la marca, nunca qué es hueco.
- **Criterio 7**: «Un hueco es una celda del agua generada del mapa (cauce, ramblas, meandros, charca) o de una zanja excavada por orden, mientras no se rellene. No se mira su altura ni la del terreno de alrededor. Con cualquier relleno, aunque sea parcial, la celda es terreno; si se vuelve a excavar como zanja, vuelve a ser hueco». Se quitan «si está más baja que su vecina de tierra» y su `[PREGUNTA]`, ya contestada; la frase sobre desaguar (046) se queda.
- **Meandros**: la regla dictada nombra cauce, ramblas y charca; el código incluye también los meandros abandonados, que son agua generada. Conviene que el usuario lo vea al aprobar el texto.
- El criterio 6 (hondonada natural, explanada, bancal y camino no son hueco) sigue valiendo sin cambios.

**Octavo archivo**: sigue pendiente del sí del usuario; no es hallazgo.
