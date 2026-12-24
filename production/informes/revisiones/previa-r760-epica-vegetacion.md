# Previa r763: `sesion/r760-epica-vegetacion` (épica y 39 fichas, solo texto)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 8
Deuda solucionable pendiente: 0

Las cuentas cubren lo que bloquea (1 serio y 7 medios). Los menores van aparte. Sin `dotnet`: los fallos se han comprobado leyendo el código y las fórmulas, no ejecutando. Todo se arregla en las fichas; la épica no necesita rediseño.

## Serio
1. **007 y épica (pregunta 5): la hierba seca sin paja contradice la especificación aprobada.** La regla 15 y F8 dicen que lo que se agosta pasa a `seca`, y CA-17 lo mide (0,019 kg/m²). La épica reconoce que «esa masa desaparece, y la especificación pide que no», pero la 007, que es `Lista`, ya lo aplica. Un documento aprobado no se cambia con una «recomendada». Arreglo: la fórmula de la 007 devuelve también la masa agostada (función pura, sin memoria), con CA-17 entero y `biomasa_herb_kg_m2` 0,3 en la 002. Guardarla o no queda como `[PREGUNTA]` sin aplicar que bloquea 027 y 028 (ya bloqueadas), y se resuelve con el usuario y `/propagate-design-change`.

## Medios
2. **007, CA-18: el criterio no se cumple con los valores aprobados.** Dice que tras un verano con H_ef ≤ 10 h baja de 0,01. Con F8, `agostamiento` 0,03 y 91,3 días, h queda en el 6,5 % de la inicial: desde h = 1 da 0,065. Solo se cumple si h inicial es menor que 0,155. CA-18 habla del erial, que empieza en 0. Arreglo: fijar la h inicial (0 sigue en 0) o el valor esperado (0,065 desde 1).
3. **012: no puede quedar en verde sin la 013.** `GameSession` llama a `RequireSavable` (`SessionStates.cs`), que lanza si un estado del hash no es `ISavableState`. Al meter la tabla en el hash sin guardado, no se monta ninguna partida. Ir en la misma rama no basta, porque la 013 depende de la 012. Arreglo: hacer antes el guardado de la tabla (códec, ida y vuelta) y dejar para después del montaje el registro de `species` en `SessionLoad` y CA-35. Recontar.
4. **010: faltan archivos.** El criterio pide que ninguna planta de arranque ni nopal tenga otra planta a menos de su distancia. `RiparianVegetation` y `ScatteredVegetation` se colocan después y solo evitan la misma celda (`ground.Taken`). «Comprobarlo primero» ya tiene respuesta: no respetan la distancia. Con ellos son 7 archivos. Arreglo: partirla (fertilidad / distancia) o poner la comprobación en un punto común y recontar.
5. **016: pasa de 5 archivos y el canal no admite plantas.** `ChunkDeltaSet.Put` rechaza todo lo que no sean 256 valores, así que la duda de la ficha ya está resuelta. Además falta registrar el publicador (`GameSession.cs` o `SessionProcesses.cs`): 6 archivos, sin contar `StepPublication` y `FullSnapshot`. Arreglo: partirla ya en canal de longitud variable y publicador de plantas.
6. **014: el resultado no cabe en el comando y faltan archivos.** Debe devolver madera, leña y residuo, pero `CommandOutcome.ResultValue` es un solo `long`. ADR-0003 (alternativas de D5) prevé un resultado tipado si hace falta; la ficha no cita ese ADR ni elige. También falta dónde se registra el manejador (`SessionVegetation.cs` y, si la 012 no deja el enganche, `GameSession.cs`). Arreglo: citar ADR-0003, fijar el contrato (terraformación 024 depende de él) y recontar.
7. **009: dos criterios que chocan con el código.**
   - Rechazar toda columna o fila con referencias rompe tablas que las usan: `Segments`, `Stockpiles`, `Walls` y `RoadNetwork` (`ImmutableArray`, `ReadOnlyMemory`). ADR-0006 solo lo exige a plantas y montones. Además `AddColumn` está en `RowTable.cs`, no en `EntityTable.cs`. Arreglo: comprobarlo solo en las columnas de `PlantTable`, sin tocar `Entities/`, y decir qué pasa con cada TD.
   - «≤ 50 bytes por planta» no sale: id (8), especie y celda (8), cuatro `double` (32) y la marca de baja (1) son 49, sin edad, edad máxima ni estado. ADR-0006, criterio 8, solo pide medir. Arreglo: anotar la cifra sin tope.
8. **011: dos criterios no se pueden comprobar ahí.** «Una partida nueva tiene en su tabla…» y CA-H040M-1 necesitan la tabla montada en `GameSession`, que llega con la 012. Arreglo: la 011 comprueba que `InitialTerrain` lleva las plantas y que `InitialPlants` llena una tabla; los dos criterios pasan a la 012.

## Menores (no bloquean; conviene arreglarlos en la misma pasada)
- 026: «Depende de: Ninguna», pero usa `germina_en_agua`, que crea la 001.
- 021 dice que desbloquea la 022, que está `Lista` y no la espera; desbloquea 024 y 028. La nota de H_ef de la 011 cita la 022 y es la 024.
- Épica: 003 y 010 tampoco necesitan P-V. «Todas ≤ 5 archivos contados» deja de ser cierto con 4, 5 y 6.
- Épica, «Después del MVP»: aplaza la plantación mínima, que la regla 29 pone en el MVP. Citar la meta del usuario (2026-12-22) o añadirlo a las preguntas.

## Comprobado y conforme
- Son 19 `Lista` y 20 bloqueadas, igual en tabla y fichas. Los ADR citados están aprobados. `validar-docs.ps1` en el worktree de r760: 0 errores. Árbol limpio.
- Sin defectos que bloqueen en las otras 12 `Lista`: 001 a 006, 008, 013 (salvo el orden del punto 3), 022, 023, 026 y 036. Sus números coinciden con `pruebas.md` y el catálogo, y `DetMath` tiene lo que piden.
- Recorte: cubre zanja, presa, verano seco y plantas resistentes. Retirar plantas entra con motivo (la zanja cruza el soto). Dejar fuera tala, heladas y cultivos no rompe la meta.
- Otras «recomendadas»: la fertilidad fija usa los valores iniciales de la especificación; la muerta en pie sin pudrirse aplaza F10 sin perder masa. No contradicen.
- Los valores de sequía del estudio no se aplican antes del spike, como decidió el usuario.

## Para la principal
- Se pueden repartir ya, con P-V donde lo piden y sin esperar a los arreglos de otras fichas: 001, 002 y 008 (002 y 008 chocan con r748 y r323); después 003 a 006.
- La 010 y la 012 cambian vectores dorados y línea base: piden el OK del usuario al llegar.
