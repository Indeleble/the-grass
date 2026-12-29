# Revisión previa: sesion/r1119-agua-acequia (obras-hidraulicas 009, el agua corre por la acequia en la gemela)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1121-rev-agua (solo lectura, Opus) · **Diff**: `main...sesion/r1119-agua-acequia` (`837524754` test → `6c9db10ed` feat → `e907fabf9` docs)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 4

La física es correcta. Lo que falta es arreglar el arnés de GPU, que la rama rompe, y tests que protejan lo escrito. La deuda son los mismos cuatro hallazgos: todos caben en la rama y ninguno toca más de un comentario de producción.

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1`: sin problemas. `comprobar-deuda.ps1`: solo TD-434, TD-452 y TD-485, por carpeta.
- Pasados aquí en Release: los 157 tests de canales y zanjas, en verde. No se han repetido la batería rápida, las lentas de `Session` ni el punto del día 1: se citan de la ficha.

## Hallazgos
1. **[MEDIO] La rama rompe 5 casos del arnés de GPU.**
   - **Dónde**: `tests/WaterGpu.Harness/ChannelCases.cs`, `FlowsAfter`, `FirstInputWithoutARow`, `FirstInputWithAShutFace` y `FlowsAfterTheBlocksMove`.
   - **Escenario**: `--case channel-flow-removed,channel-flow-shut,channel-flow-first-input,channel-flow-first-input-shut,channel-flow-moved`. Ejecutados: los 5 PASS en `main` y los 5 FAIL en la rama. La gemela ya pone a 0 el caudal de una cara seca y la GPU lo conserva hasta la 012 («(130, 3204448256, -5678), expected (130, 0, 0)»). La ficha no menciona el arnés.
   - **Arreglo**: hasta la 012, comparar la GPU con los valores esperados escritos en el caso, no con la gemela; anotar en la ficha la ejecución del arnés.
2. **[MEDIO] Partes de la fórmula y de los criterios no las protege ningún test.**
   - **Dónde**: `src/Simulation/Water/ChannelFlux.cs` y `CpuWaterSolver.cs`. Cambiando el código a propósito, uno a uno, los 157 tests (con `ChannelFidelityTests`) siguen en verde si:
     - se quita el tope de 1/4 sobre la suma de caudales, o el entero de `Capped` (cada uno por separado);
     - la pendiente del canal usa 2 m en vez de `L_k` (también a 45°);
     - la lámina ocupa el lado entero y no lado − ancho;
     - una cara de conducto lleva caudal;
     - `Load` pierde los restos de canal;
     - se quita `StillChannel`, `IsAboveFilmInItsDitch` o `FirstChunks`.
   - **Consecuencia**: el tope sobre la suma y `L_k` son texto del criterio 1, y la 012 copiará esta fórmula a la GPU.
   - **Arreglo**: casos de una sola cara sobre `ChannelFlux.Move` (tope, `L_k`, ancho, conducto) y un barrido pequeño de mapas aleatorios con ediciones, guardado a mitad y trozos activos frente a todos. Si alguna de las tres últimas piezas resulta redundante, decirlo o quitarla.
3. **[MENOR] Dos de los tests de la 008 vuelven más débiles.**
   - **Dónde**: `tests/Simulation.Tests/Water/WaterChannelFlowTests.cs`, `ShutGate_...` y `FirstStepAfterALoad_...`.
   - `ShutGate` ya no reabre la compuerta, que es lo que dice su comentario (ADR-0020 D1). `FirstStepAfterALoad` ya no mira que el caudal de la fila que sigue se conserve al cargar.
   - **Arreglo**: reabrir con agua y comparar con una cara que arranca de 0; cargar con agua en la acequia y comparar con la partida sin cortar.
4. **[MENOR] Comentarios que ya no son verdad.**
   - **Dónde**: `src/Simulation/Water/SurfaceFlux.cs:77-83`: «never negative, as no surface is below its bed» y «a face never carries flow between two cells that are both films». Con zanja, la superficie queda bajo la cota y una celda con menos agua que la película sí mueve.

## Lo que se pidió mirar
- **Conservación de masa**: bien. Lámina y canal se suman en un solo entero por cara, que sale de una celda y entra en la otra. Barrido propio de 25 mapas aleatorios de 48 × 48 (una de cada seis caras con canal, compuertas cerradas, conductos, filas borradas, 4 y 60 subpasos, 40 pasos): balance 0 y ninguna celda negativa.
- **Determinismo**: en el mismo barrido, estado idéntico con 1 y 16 hilos, con trozos activos o todos, y guardando y cargando cada 7 pasos. Cada partición escribe solo sus caras.
- **Partida sin acequias**: igual que `main`. El hash de `ChannelFreeGoldenTests` también sale con el código de agua de `main`; un trozo sin marca hace las mismas operaciones.
- **Restos**: no se pierde agua, porque el resto es una fracción de unidad aún no movida. Se ponen a 0 en seco, al cerrar, al borrar la fila y al actuar `Capped`, como en la superficie.
- **Tests de la 008**: están todos. Guardado, hash y sección de `main` son idénticos a los de `main`; los otros tres cambian porque el caudal ahora se calcula (ver el hallazgo 3).
- **Fórmula**: la lámina sobre lado − ancho es la del prototipo S-7c (`flux += qo * (G.Dx - wch)`), y `agua-nucleo.md` dice que, si difieren, manda el prototipo. ADR-0020 no la contradice, pero ni él ni `agua-nucleo.md` §3 y §6 la escriben. Los dos restos cuadran con la nota de ADR-0020 (caudal de canal «y su resto»).

## La oscilación que queda para la 010
Es admisible integrar sin la 010 y no hace falta nada ahora.
- **Cuándo pasa**: el planificador solo ve la lámina media de la celda. Por cálculo, el Courant del canal pasa de 1 si la lámina de la zanja supera unas 1,4 veces el agua más honda del mapa con caras de 1,41 m, o 2,8 veces con caras de 2 m: sin río, o con el río casi seco y una zanja honda con agua.
- **Medido con el planificador de hoy** (acequia de 60 caras, 600 pasos de 60 s; se comparan los 300 últimos con 12 veces más subpasos):

| Caso | Subpasos | Courant | Lámina con el planificador | Con 12 veces más |
|---|---|---|---|---|
| Aporte de 5 L/s, caras de 1,41 m, sin río | 23 | 1,20 | oscila entre 19 y 42 mm | 31-32 mm |
| 0,5 m de ancho, 0,3 m de hondo, llena a medias | 29 | 2,00 | el caudal cambia de signo en cada paso | vaivén normal |
| Zanja de 1,2 m con otra agua de 0,3 m en el mapa | 85 | 1,36 | igual | vaivén normal |
| La misma con otra agua de 0,6 m | 120 | 0,94 | vaivén normal | vaivén normal |

- **Daño**: ninguno permanente. Balance 0, sin negativos y, en los casos con aporte, sin agua fuera de la zanja. Falla la lámina, no la masa.
- **Alcance**: hoy no llega al jugador. No hay herramienta de acequias (la 016 espera a la 012, la 012a y la 012b) y el juego usa la GPU, que aún no calcula canales. Solo se ve en la gemela, con tests u órdenes de construir acequia.
- **Destino**: la 010, `Lista`, ya exige Courant ≤ 1 en el escenario sin río. Conviene añadirle el primer caso de la tabla.

## Queda apuntado (no se puede cerrar en la rama)
- Coste ≤ 5 % (ADR-0020, criterio 1): medida en reposo, pendiente en la ficha. El soak lo pasa la principal.
- Para la principal: escribir en la 012 que la lámina ocupa lado − ancho y que hay dos restos, y proponer la misma línea para `agua-nucleo.md` §6 (aprobado).
