# Revisión previa: r1202-bocas (obras 041)

> Sesión `r1207-revisar-041`, solo lectura · 2026-12-31 · diff `main...sesion/r1202-bocas` (`9547a4c90`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 1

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
