# Revisión previa: r818-veg-cercania (`main...sesion/r818-veg-cercania`, `9493ac71`)

> **Fecha**: 2026-12-25 · **Sesión**: r819 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 1.ª

Veredicto: CON DEFECTOS
Hallazgos abiertos: 6
Deuda solucionable pendiente: 6

La base es correcta: la simulación ve el agua también en la partida con ventana y la 040 cumple el bloque «Provisional» de F1. Falla la hora a la que corre la hierba (hallazgo 1). Los otros cinco son menores. Todos se arreglan en las fichas, en esta rama.

## Hallazgos

1. **Medio. La 029 difiere el paso diario de la hierba, en contra de tres documentos aprobados y sin marcarlo.** `historia-029`, tercer criterio y nota «Con cadencia `DayClose` leería el agua de ayer».
   - `partida/tiempo`, regla 12: solo es diferido el paso que lo declara en su especificación; «el resto corre en la fase 3 del paso que cierra el día».
   - Vegetación, regla 24: su paso corre «en el paso que cierra el día».
   - ADR-0002 D5: quien lee esos estados en el cierre lee los del día d − 1. Lo que la nota evita es lo que está decidido. La 012 (línea 40) y el resumen del ADR en la 028 ya dicen `DayClose`.
   - Escenario: quien haga la 029 monta un orden que contradice la especificación. Además, ADR-0002 no admite orden declarado entre un proceso diferido y uno de cierre, y la H de verdad (ADR-0013, A1) llega para el cierre.
   - Arreglo recomendado: `DayClose`, leyendo los estados del día anterior. Un día de retraso no se nota con 10 días naturales de memoria. Hay que ajustar el criterio, la nota y el caso de CA-33. La alternativa, seguir diferida, exige `[PREGUNTA]` y cambiar antes regla 12, regla 24 y D5.

2. **Menor. La memoria se pasa del tope entre la 021 y la 041.** La 040 usa hasta 8 MB en el sitio reservado a la foto de H (ADR-0008 D9). Desde la 021 existen los dos: 136 MB frente a 128.
   - Arreglo: criterio en la 021 para que la cercanía no reserve memoria si hay foto de H, o calcularla por franjas sin capa. En la 040, decir que la principal lo anote en la tabla de D9 si queda como capa densa.

3. **Menor. La 040 y la 041b cambian el esquema de `vegetation.jsonc` y no dicen nada de su versión.** `.claude/rules/data.md` exige migración y anotarla. Hoy es `schema_version` 1 con `SchemaMigrations(1)` (`src/Content/VegetationBinding.cs:24`).
   - Escenario: un archivo de versión 1 sin `provisional_moisture` se rechaza por falta de clave, sin migración.
   - Arreglo: un criterio en cada ficha (versión nueva y su migración). Cabe en los archivos ya listados.

4. **Menor. La 021b no cubre la partida sin río.** `SettlementStep` (`src/Simulation/Session/SessionCreationSteps.cs:36`) no llama a `SettleWater` con `River = false` (SimCli `--no-river`). Enganchada ahí, la hierba empezaría con H_ef = 0 en vez del 10 % del suelo seco, contra el primer criterio.
   - Arreglo: decir qué pasa en ese caso y añadir su test.

5. **Menor. Restos sin actualizar.**
   - `hidrologia/historia-039e`, «Dependencias»: sigue diciendo «Desbloquea: vegetación 039». Ahora es la 041.
   - `historia-021b`, estado: «3 archivos […] más los que crean la 027 y la 029». Son 3 en total, y dos de ellos son justo los que crean esas historias.

6. **Menor. Es probable que la orilla del río no pierda nada de verde en verano, y la épica no lo dice.** La pregunta 17 y la 038 dicen que se agosta «la franja de fuera, tan ancha como lo que se retire la lámina».
   - Estimación mía con Manning, sin medir: cauce de 3 × 0,5 m, pendiente ~0,0006 deducida de los calados de `previa-r679-diagnostico-agua.md`, caudal × 6,0875. Salen unos 35 cm en primavera y 9 cm en verano. En los dos casos el agua cabe en el cauce y es visible (≥ 5 cm), así que su orilla no se mueve. Solo se retiraría lo que desborde en el pico de 3 días.
   - Escenario: el usuario responde a la 17 creyendo que algo se secará, y lo descubre en la 038, después de unas diez historias.
   - Arreglo: poner la estimación en la pregunta 17 y en «Consecuencias» de la 038, marcada como no medida.

## Comprobado y conforme

- **La simulación ve el agua con ventana.** `HostedGame.cs:70` mete el solver de la tarjeta en la misma raíz. `PublishProcess` pide la lámina al cerrar el día (`WaterProcesses.cs:633`); `GpuWaterSolver.CaptureSheet` copia el agua de todas las celdas; `WaterPublication` la publica en p + R y espera si no ha llegado. `CellStatesProcess` la convierte en estados. Cuándo llega no cambia el hash.
- **Río y estanque incluidos.** El estado sale de la lámina de cada celda, venga de donde venga. Al crear la partida, `RaiseToVisible` deja cauce y estanque con al menos la lámina visible y `SessionWaterSettlement` evalúa los estados en la CPU. La zanja cavada cuenta cuando su agua llega a 5 cm.
- **Zanjas en la tarjeta.** `GpuWaterSolver` rechaza los canales de obras hidráulicas (`GpuWaterSolver.cs:145`), pero hoy ninguna orden del jugador los crea: la zanja del MVP es terreno cavado.
- **F1 «Provisional».** 60 % hasta 4 m, recta hasta 10 % a 12 m, 10 % más allá, valores en `data/`, el agua no se consume. Repasados: 47,5 / 35 / 22,5 % y 49,64 % en diagonal. También los 11,2 m de verdor pleno, los ~4 días de juego de retraso y el ~17 % diario de pérdida.
- **Guardado.** La cercanía sale de `CellWaterStates`, que ya está en hash y guardado: la 040 no añade estado. Cargar no pasa por `SettleWater`.
- **Archivos contados.** 040: 5 (4 existen, 1 nuevo). 029: 5; `src/Simulation/Session` y `Vegetation` no han cambiado desde `4366270e`. 021b: 3. 041: 2, a recontar. 041b: 4. `BaseGameContent.cs` ya registra la tabla.
- **Dependencias.** 040 → 029 → 021b → 038 → 039 sin ciclos, y ninguna del MVP espera ya a hidrología. La cadena 034b → 021 → 039e → 041 → 041b cuadra. Recuento de la épica: 16 (3 hechas, 3 listas, 10 bloqueadas) + 32 = 48.
- **Retirada en la 041 y no en la 033a.** Se aparta de la letra de F1, pero está marcado `[PREGUNTA]` y el motivo es cierto: al cerrar la 033a no hay foto de H ni suelo en la tarjeta.
- **Filtros en el worktree de r818.** `validar-docs`: 0 errores. `comprobar-epicas`: sin desfases. Árbol limpio.

## Para la principal (no es de la rama)
- `production/epics/indice.md`, líneas 36 y 70: recuento de vegetación y espera a hidrología, desfasados al integrar.
- Al cambiar la retirada a la 041, F1 debería citar esa historia en vez de hidrología 033a (documento aprobado: con OK del usuario).
