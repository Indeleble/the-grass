# Historia 051: El material de un muro demolido va al acopio más cercano

> **Épica**: terraformacion (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda T19 de `plan-cierre-mvp-2026-12-25.md`; decisión del usuario del 2026-12-25 («El más cercano»)
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), reglas 5 y 9 («Demoler», Material); `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md`, reglas 4 y 7d; CA-94a, CA-94g y CA-05b · **ADR**: ADR-0001 y ADR-0016 (aprobados)

## Problema
`ApplySegmentHandler.TakeDown` → `Free` llama a `CommittedEarth.Return`, que solo quita la reserva: el material (piedra o madera) sigue en el sitio del que se reservó (acopio, lejano o no, o existencias de la colonia). La regla 9 lo lleva al acopio con sitio más cercano a la sección, y el acopio admite la madera de los muros (recursos, regla 4).

## Criterios de aceptación
Los criterios valen igual para un muro de piedra y para uno de madera. Cada caso usa un muro levantado con reserva y un encargo de demoler aplicado. «Cercano» es en línea recta del centro de la celda de la sección al centro del acopio (regla 5).

- [ ] CA-H051-1: con la reserva tomada de un acopio lejano (o de las existencias de la colonia) y otro con sitio más cerca, todo el material acaba libre en el cercano y el origen pierde esa cantidad. Fallo inicial: la aserción del contenido del acopio cercano.
- [ ] CA-H051-2: si el origen de la reserva es el acopio admisible más cercano, el material se queda en él, también si está lleno (ya la contiene).
- [ ] CA-H051-3 (sin sitio): con menos sitio en el más cercano que lo recuperado, se llena y el resto va al siguiente por cercanía; si no cabe en ninguno, a un acopio automático nuevo en la celda libre más cercana a la sección. No se pierde nada. El origen cuenta como sitio para lo que ya contiene, esté donde esté en el orden: con A (el más cercano, 1 m³ libre), B (el origen, el segundo, lleno) y C (más lejos, con sitio), 1 m³ pasa a A y el resto se queda en B; C no recibe nada y no nace ningún acopio automático.
- [ ] CA-H051-4 (empate): dos acopios a la misma distancia y con sitio: va al de menor identificador, también si el orden de colocación no coincide con el de posición.
- [ ] CA-H051-5: se saltan el acopio con agua, el que está bajo la huella de un encargo sin terminar (también la del propio encargo de demoler) y el que está sin preparar.
- [ ] CA-H051-6: la celda del que recibe queda cerrada al paso; un origen automático que se queda sin contenido ni reservas desaparece y sus celdas se abren; uno colocado por el jugador se queda.
- [ ] CA-H051-7 (conservación): el total de cada material (acopios y existencias) es el mismo antes y después, también demoliendo una parte y luego el resto, y tras dos ciclos de levantar y demoler (CA-05b). Solo se mueve lo demolido: la reserva de las secciones en pie y lo libre o comprometido que ya había en el origen no cambian.
- [ ] CA-H051-8 (determinismo): dos ejecuciones iguales, con varias fuentes y un empate, dan el mismo contenido por acopio y el mismo hash de estado. Sin demoliciones, el punto del día 1 12:00 no cambia.
- [ ] CA-H051-9 (madera): con un muro de madera cuya reserva salió de las existencias de la colonia, toda la madera acaba libre en el acopio con sitio más cercano, también en uno automático si no hay otro; las existencias pierden esa cantidad.
- [ ] CA-H051-10 (reserva que vino de un corte): con un muro cuya piedra salió de lo comprometido por un corte de su lote, y otro muro del lote aún sin material, demoler el primero deja la piedra libre en el acopio más cercano; lo comprometido por el corte (`Segments.CommittedOf`) no cambia y el otro muro puede reservarla. Fallo inicial: la aserción de la cantidad libre.
- [ ] CA-H051-11 (origen no admisible): si el acopio de origen está con agua o bajo la huella de un encargo sin terminar, el material recuperado sale igual hacia el más cercano admisible; el resto de su contenido no cambia.

Tests que fijan el comportamiento antiguo y se corrigen en `WallDemolitionTests`: `Run_AWallWithItsStoneReserved_FreesItAndStockpilesNoMore` y `Run_RepeatedCyclesOfReservedWalls_NeverIncreaseTheStone` (esperan la piedra en las existencias y 0 en acopios). Los casos de madera son nuevos.

## Decisiones aplicadas
- `[PREGUNTA: aplicada la recomendada: si el origen de la reserva está con agua o bajo una huella, el material recuperado sale igual hacia el más cercano admisible; sale del muro, no de ese acopio (la línea «no sale nada de él» de la regla 5 es del vaciado)]`
- `[PREGUNTA: aplicada la recomendada: la piedra recuperada queda libre aunque viniera comprometida de un corte; ya no se vuelve a anotar en el corte, aunque otro muro del mismo lote siga esperando piedra, que la reserva como libre]`

## Archivos
Producción: 3 (≤ 5), contados contra `adf85f63`.
- `src/Simulation/World/Terraforming/ApplySegmentHandler.cs` (`TakeDown`/`Free`: dejar libre lo reservado, también lo que vino de un corte, sin `CommittedEarth.Return`, que lo volvería a comprometer; pedir el traslado y aplicar la ocupación)
- `src/Simulation/World/Terraforming/StockpileSurplus.cs` (llevar una cantidad libre de un sitio a los receptores más cercanos; ya tiene el orden, el acopio automático y la ocupación)
- `src/Simulation/World/Terraforming/StockpileCommands.cs` (la retirada del automático vacío, `StockpileHandler.RetireIfSpent`, pasa de privada a `internal static`, como `KeepOccupancy`, para que el traslado la reutilice sin copiarla; en commit `refactor` aparte). La ocupación del origen se calcula antes de retirarlo y la retirada va después de mover todas sus fuentes.

`SessionTerraforming.cs` no cambia: el manejador ya recibe `StockpileSurplus` y las existencias. `IStorageSites.Move` ya sirve, también desde un almacén que no es un acopio.

## Fuera de alcance
- Bajar y recortar muros (historias 032-2 y 033) usan la misma regla: quien los ejecute reutiliza este traslado.
- La madera, la leña y el residuo vegetal de las plantas retiradas (terraformación, reglas 5 y 13).
- La previsión de acopios automáticos (D53) solo cuenta cortes. Si al desarrollar se ve que las horas publicadas de una demolición deben contar el acopio que pueda crear su material, se para y se consulta.

## Dependencias
Depende de 042 (implementada). Comparte `ApplySegmentHandler.cs` con la 044: no van a la vez. No comparte archivos con la 050b.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
