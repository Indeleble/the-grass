# Revisión previa: r867-terra-045b (`main...sesion/r867-terra-045b`, `c6e444bb`)

> **Fecha**: 2026-12-26 · **Sesión**: r869 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 2.ª, sobre `110f458a..c6e444bb`
> **Historias**: terraformación 045b (umbral del agua y carga de muros) y 049 (el corte de roca va antes que el muro que espera su piedra)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

H1 y H2 están cerrados. El arreglo de H2 trae dos hallazgos nuevos, H3 (medio) y H4 (menor), que son la deuda solucionable pendiente. Los dos se arreglan en `WorkOrders.ServiceOrder.cs`.

## Filtro sin modelo (worktree de la rama)
- `comprobar-premisas.ps1`, sin hallazgos; `comprobar-historia.ps1 -Rama`, 2 historias sin problemas.
- `git merge-tree` con `main`: sin conflictos.
- Build y tests: **no los he ejecutado**. La ficha da 961 de terraformación y 12 691 rápidas, 0 con error.

## Cerrados en esta pasada
- **H1 (tramo repetido o de otra celda en la carga): cerrado.** `WorkOrders.Saving.cs:88-90` exige una sola celda, la de la sección, y que ningún otro muro o sección use el tramo. La comprobación va antes de `Restore`. Los dos tests nuevos cubren cada caso por separado y comprueban el hash del destino.
- **H2 (muros con piedra detrás del corte en `AppendInServiceOrder`): cerrado.** Encargo y lote sirven muros con piedra, cortes que dan roca, muros que esperan y el resto, sin repetidos ni ausencias. Sin muros que esperen, la secuencia es la de antes. Test con encargo suelto y con lote.

## Hallazgos nuevos

### H3 · medio · abierto: el orden de servicio pasa a ser cuadrático en el número de encargos, en cada paso
- `src/Simulation/World/Terraforming/WorkOrders.ServiceOrder.cs:25-28` llama a `AppendFirstOfGroup` para **cada** encargo suelto, y su `AnyWhere` (`:66-85`) recorre toda la tabla para quedarse con esa única fila. Antes, un encargo suelto costaba solo sus tramos.
- **Escenario:** `UnderwaterProcess.Run` llama a la sobrecarga sin predicados en cada paso (`StepPhase.PerStep`, montado en `SessionTerraforming.cs:141`); también la usan `ValidationModeExecutor` y `StandingWalls.Finished`. No he encontrado ningún sitio que quite encargos de la tabla, así que los terminados se acumulan, y los caminos crean encargos. Con 1 000 encargos son un millón de filas miradas por llamada, aunque no haya muros ni lotes. No lo he medido.
- **Arreglo:** para un encargo suelto, mirar solo su fila (el grupo como lista de filas, o los miembros de cada lote reunidos en una pasada), también en las tres llamadas a `AppendWhere` cuando hay muros que esperan. No cambia el orden: lo cubren `RockStoneTests` y los tests del orden existentes; no hace falta test de tiempos. Commit aparte del de H4.

### H4 · menor · abierto: con un muro que espera piedra, los muros se adelantan a los vaciados
- `WorkOrders.ServiceOrder.cs:53-59` pone muros y cortes de roca delante de todo lo demás del grupo, incluidos los tramos `SegmentTask.Emptying`. Los vaciados se definen primero (`WorkOrderValidation.cs:167`), así que en un encargo suelto el orden por id los servía antes que los muros. CA-H049-3 y la regla 3, punto 1, piden que sigan primero, como hace `SegmentOrder`.
- **Escenario:** encargo sobre un montón con vaciado V, muro A con piedra, muro B que la espera y corte de roca C: sale A, C, B, V en vez de V, A, C, B. `ApplySegmentHandler.WaitsForEmptying` impide ejecutarlos antes de tiempo, y hoy ninguna variante con predicados tiene llamador de producción.
- En los lotes los muros ya iban antes que los vaciados (anterior a la rama, también sin predicados), y los cortes de roca antes que los vaciados con la sobrecarga de la 013b. Está en el mismo archivo.
- **Arreglo:** servir primero los vaciados del encargo o del lote y excluirlos del resto. Test antes en `RockStoneTests`: vaciado, muro con piedra, muro que espera y corte de roca, suelto y en lote.

## Comprobado, sin hallazgo
- **Carga sana:** cada sección recibe un tramo propio de una celda y demoler quita la sección; la nueva exigencia no rechaza ningún guardado correcto.
- **Determinismo:** el diccionario de lotes solo se consulta por clave; el orden sigue el de filas e ids.
- **TDD:** `60f53bc8` (tests) va antes de `75385d0c`; los fallos anotados son de aserción.
- **Fichas:** decisiones y fallos iniciales al día; la 049 pasa a 2 archivos, dentro del límite.
- Lo comprobado en la 1.ª pasada sobre el umbral del agua y `SegmentOrder` no ha cambiado.

## Apuntado, no solucionable en esta rama
- `SegmentOrder` no pone al final los tramos de conexión con el agua (regla 3, punto 4): falta saber qué tramos lo son. Destino: terraformación 018 (`Lista`), que ya tiene `SegmentOrder.cs` entre sus archivos y CA-26, CA-39 y CA-40a.

## Para la principal
- H3 y H4 no necesitan archivos nuevos si siguen reclamados `WorkOrders.ServiceOrder.cs` y `RockStoneTests.cs`.
- Al integrar: cerrar TD-457 en `deuda-tecnica.md`, y M2 y M3 (r353) en `hallazgos-abiertos.md`; poner la 045b y la 049 al día en la tabla de la épica.
