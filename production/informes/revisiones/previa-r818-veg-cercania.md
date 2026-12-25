# Revisión previa: r818-veg-cercania (`main...sesion/r818-veg-cercania`, `ecf007c8`)

> **Fecha**: 2026-12-25 · **Sesión**: r819 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 2.ª (la 1.ª, sobre `9493ac71`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

Los seis hallazgos de la 1.ª pasada están resueltos, salvo un resto del 2: el arreglo añadió a la 021 un criterio que no cabe en sus archivos. Se corrige moviendo una frase de ficha.

## Hallazgo abierto

2b. **Menor. La 021 pide un cambio en un archivo que no lista, y sería el sexto.** `historia-021`, tercer criterio: si la 021b usa la cercanía para la hierba inicial, «se suelta después».
   - Quien crea y retiene la cercanía es `SessionVegetation.cs` (029 y 021b). La 021 no lo lista y ya tiene 5 archivos. Ni la 021b ni la 029 piden soltarla.
   - Escenario: quien haga la 021 cumple el criterio con 6 archivos, o lo deja sin cumplir y la partida ocupa 136 MB de 128.
   - Arreglo: pasar esa parte a la 021b, que ya toca `SessionVegetation.cs`: «si el puerto trae humedad de verdad, la cercanía usada para la hierba inicial se suelta al terminar», con un doble del puerto en el test. En la 021 queda solo comprobar que no se retiene.

## Hallazgos de la 1.ª pasada

| N.º | Gravedad | Qué era | Estado en `ecf007c8` |
|---|---|---|---|
| 1 | Medio | La 029 difería el paso de la hierba, contra las reglas 12 y 24 y ADR-0002 D5 | Resuelto: `DayClose` con los estados del día anterior; criterio, nota, CA-33 y «reverdece en d + 1» cuadran entre sí y con D5 |
| 2 | Menor | Cercanía y foto de H juntas pasan del tope de memoria | Resuelto en la 029 (no la crea si hay H) y la 040 (nota de D9); queda 2b |
| 3 | Menor | Cambio de esquema sin versión ni migración | Resuelto en la 040 y la 041b, con el mismo patrón que `TerrainViewBinding.cs:84` |
| 4 | Menor | La 021b no cubría la partida sin río | Resuelto: criterio con test y enganche en `SettlementStep`, fuera del `if (river)`; 4 archivos |
| 5 | Menor | Restos en la 039e y la 021b | Resuelto |
| 6 | Menor | El verano quizá no se note en el río | Resuelto: pregunta 17 y «Consecuencias» de la 038, marcado sin medir |

## Comprobado y conforme

- **La simulación ve el agua con ventana.** `HostedGame.cs:70` mete el solver de la tarjeta en la misma raíz. `PublishProcess` pide la lámina al cerrar el día (`WaterProcesses.cs:633`); `GpuWaterSolver.CaptureSheet` copia el agua de todas las celdas; `WaterPublication` la publica en p + R y espera si no ha llegado. `CellStatesProcess` la convierte en estados. Cuándo llega no cambia el hash.
- **Río y estanque incluidos.** El estado sale de la lámina de cada celda, venga de donde venga. Al crear la partida, `RaiseToVisible` deja cauce y estanque con al menos la lámina visible y `SessionWaterSettlement` evalúa los estados en la CPU. La zanja cavada cuenta cuando su agua llega a 5 cm.
- **Zanjas en la tarjeta.** `GpuWaterSolver` rechaza los canales de obras hidráulicas (`GpuWaterSolver.cs:145`), pero hoy ninguna orden del jugador los crea: la zanja del MVP es terreno cavado.
- **F1 «Provisional».** 60 % hasta 4 m, recta hasta 10 % a 12 m, 10 % más allá, valores en `data/`, el agua no se consume. Repasados: 47,5 / 35 / 22,5 % y 49,64 % en diagonal. También los 11,2 m de verdor pleno, los ~4 días de juego de retraso y el ~17 % diario de pérdida.
- **Guardado.** La cercanía sale de `CellWaterStates`, que ya está en hash y guardado: la 040 no añade estado. Cargar (`SessionLoad.cs`) monta la partida sin los pasos de creación: ni `SettleWater` ni `SettlementStep`, así que la hierba inicial no se repite.
- **Archivos contados.** 040: 5 (4 existen, 1 nuevo). 029: 5; `src/Simulation/Session` y `Vegetation` no han cambiado desde `4366270e`. 021b: 4 (2 los crean la 027 y la 029). 021: 5 listados, ver 2b. 041: 2, a recontar. 041b: 4. `BaseGameContent.cs` ya registra la tabla.
- **Dependencias.** 040 → 029 → 021b → 038 → 039 sin ciclos, y ninguna del MVP espera ya a hidrología. La cadena 034b → 021 → 039e → 041 → 041b cuadra. Recuento de la épica: 16 (3 hechas, 3 listas, 10 bloqueadas) + 32 = 48.
- **Retirada en la 041 y no en la 033a.** Se aparta de la letra de F1, pero está marcado `[PREGUNTA]` y el motivo es cierto: al cerrar la 033a no hay foto de H ni suelo en la tarjeta.
- **Filtros en el worktree de r818, repetidos en esta pasada.** `validar-docs`: 0 errores. `comprobar-epicas`: sin desfases. Árbol limpio.

## Para la principal (no es de la rama)
- `production/epics/indice.md`, líneas 36 y 70: recuento de vegetación y espera a hidrología, desfasados al integrar.
- Al cambiar la retirada a la 041, F1 debería citar esa historia en vez de hidrología 033a (documento aprobado: con OK del usuario).
