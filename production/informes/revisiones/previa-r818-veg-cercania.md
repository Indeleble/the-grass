# Revisión previa: r818-veg-cercania (`main...sesion/r818-veg-cercania`, `28e0ce0e`)

> **Fecha**: 2026-12-25 · **Sesión**: r819 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 3.ª (1.ª sobre `9493ac71`, 2.ª sobre `ecf007c8`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

El resto del hallazgo 2 (2b) está resuelto. Sin hallazgos nuevos que cuenten.

## Hallazgo 2b, repasado
`28e0ce0e` pasa de la 021 a la 021b el soltar la cercanía tras la hierba inicial.
- La 021b lo pide como criterio con test. Quien retiene la cercanía es `SessionVegetation.cs`, que la 021b ya lista: sigue en 4 archivos.
- La 021 solo conserva que la 029 no la cree si hay foto de H, y sus 5 archivos bastan para eso.
- Como la 021b va antes que la 021, «con foto de H» se prueba con un doble del puerto. Es posible: `SessionPorts.CellMoisture` ya es sustituible.

## Hallazgos de las pasadas anteriores
| N.º | Gravedad | Qué era | Estado |
|---|---|---|---|
| 1 | Medio | La 029 difería el paso de la hierba, contra las reglas 12 y 24 y ADR-0002 D5 | Resuelto (2.ª) |
| 2 | Menor | Cercanía y foto de H juntas pasan del tope de memoria | Resuelto (029, 040, 021b) |
| 3 | Menor | Cambio de esquema sin versión ni migración | Resuelto (2.ª) |
| 4 | Menor | La 021b no cubría la partida sin río | Resuelto (2.ª) |
| 5 | Menor | Restos en la 039e y la 021b | Resuelto (2.ª) |
| 6 | Menor | El verano quizá no se note en el río | Resuelto como pregunta 17 (2.ª) |

## Comprobado contra el código en esta pasada
- **La simulación ve el agua con ventana.** `HostedGame.cs:70` da a la raíz el solver de la tarjeta. `PublishProcess` pide la lámina en el paso que cierra el día (`WaterProcesses.cs:631-639`); `GpuWaterSolver.CaptureSheet` copia el agua de todas las celdas (`GpuWaterSolver.cs:342-347`); `CellStatesProcess` la evalúa R pasos después y falla si no ha llegado (`WaterProcesses.cs:650-660`).
- **Río y estanque.** `CellWaterStates.Evaluate` marca `Wet` o `Flooded` por la lámina de cada celda, venga de donde venga. Al crear la partida, `SessionWaterSettlement.Settle` evalúa los estados en la CPU con el cauce y el estanque asentados (`WaterSettlingStart.cs:54`).
- **Sin río.** `SettlementStep` solo llama a `SettleWater` si hay río (`SessionCreationSteps.cs:36-39`): el enganche de la 021b fuera de ese `if` es correcto.
- **Estado de partida de la 040.** `vegetation.jsonc` está en `schema_version` 1. `ICellMoisture` solo tiene `PercentAt`; el «hay foto» lo añade la 021, que lista `CellWaterStates.cs`.
- **Código sin cambios que invaliden los recuentos.** Desde `4b05e942`, lo que ha entrado en `main` en `src/` es de r815 (herramientas de caminos).
- **Filtros en el worktree de r818.** `validar-docs`: 0 errores y 0 avisos. `comprobar-epicas`: sin desfases. Árbol limpio. La rama no cambia código ni `data/`.

## Comprobado en la 2.ª pasada sobre fichas que no han cambiado
- F1 «Provisional»: 60 % hasta 4 m, recta hasta 10 % a 12 m y 10 % más allá, valores en `data/`, el agua no se consume.
- Archivos contados: 040: 5; 029: 5; 021b: 4; 021: 5; 041: 2 (a recontar); 041b: 4.
- Dependencias sin ciclos: 040 → 029 → 021b → 038 → 039, y 034b → 021 → 039e → 041 → 041b. Ninguna del MVP espera a hidrología.
- Cargar un guardado no repite la hierba inicial, y la 040 no añade estado.

## Para la principal (no es de la rama)
- `production/epics/indice.md`: el recuento de vegetación y la espera a hidrología quedan desfasados al integrar.
- F1 dice que la regla se sustituye en hidrología 033a; las fichas la retiran en la 041 (`[PREGUNTA]` 20, motivo cierto). Cambiar la cita pide OK del usuario: documento aprobado.
- Al pasar la 021 a `Lista`, comprobar cómo elige la 029 entre cercanía y H. Si esa elección no puede preguntar «hay foto» por el puerto, `SessionVegetation.cs` sería su sexto archivo. No se puede decidir hasta que exista la 029; lo recoge el recuento obligatorio de las aplazadas (épica, «Historias aplazadas»).
