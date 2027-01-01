# Historia 033: La acequia infiltra por su superficie mojada

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), «Previsto a petición del usuario (2026-12-29)»
> **Estado**: Lista (2027-01-01: 037 y 046 Hechas)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1141: nota aprobada y aplicada; extremo abierto; r1137: boca y 0,2 m; r1133: creada)

## Contexto
**Origen**: petición del usuario (2026-12-29). Hoy el agua de una acequia infiltraría como si mojara los 4 m² de su celda: con media zanja de 0,5 m, 2,5 veces más de lo debido. En el juego aún no se nota, porque el suelo no está montado (hidrología 033a). Se arregla antes de montarlo, para no renovar dos veces la línea base. Historia de núcleo: `qa-tester` revisa los criterios antes de `Lista`.
**Especificación**: `agua/hidrologia` (aprobada), regla 7 y F2 (infiltración de la lámina que ya hay); `agua/obras-hidraulicas` (aprobada), regla 9.
**Pruebas**: CA-48, CA-42 y CA-02b de hidrología.
**Requisitos**: TR-agua-017, TR-agua-015.
**ADR**: ADR-0013 (aprobado), D4 y nota del 2026-12-29; ADR-0020 (aprobado), D1 (zanja de una celda) y D9 (enteros).
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Texto aprobado (usuario, 2026-12-29: se calcula solo por la superficie que moja). Está en hidrología F2 y en la nota de ADR-0013
> En una celda con acequia, mientras el agua cabe en la zanja, la capacidad se multiplica por `superficie mojada / superficie de la celda`. La superficie mojada es el fondo más las dos paredes hasta la altura del agua, y nunca cuenta más que la celda. Cuando la zanja rebosa, infiltra la celda entera. El hueco sigue siendo el de la celda. La infiltración de la tormenta no cambia.

### Qué hay hoy (leído en el código, `0e4c5245a`)
- `Infiltration.TakeSheet` (`src/Simulation/Water/Infiltration.cs`) toma `min(lámina, capacidad × días, hueco)` con la capacidad de la celda entera. No conoce las zanjas.
- `SoilStep.Run` lo llama en cada subpaso de humedad, por filas; `SoilStep` lo crea `CpuWaterSolver`, que es quien tiene las zanjas (`_ditches`) y las cotas (`_bed`).
- `DitchCell` guarda fondo y superficie en planta, pero **no el largo de las paredes**, y de la superficie sola no sale: hacen falta los largos de las caras, que `DitchCells.Update` ya recorre.
- `DitchLevel.Surface` da la superficie libre y sabe cuándo rebosa. `DitchCells.IsMarked` dice si un trozo tiene zanjas cerca.

## Regla
- Largo de pared de una celda: Σ de los largos de sus caras con canal (½ por cada cara, por dos paredes); con una sola cara, el doble de su largo. Es el mismo reparto que la superficie en planta de ADR-0020 D1.
- `mojada = mín(planta + pared × altura del agua sobre el fondo, celda)`, en enteros.
- El tope en la superficie de la celda evita que una zanja muy honda infiltre más llena que rebosando; solo actúa con más de 0,75 m de agua en la de 0,5 m, y más de 0,5 m en la de 1 m.
- Al rebosar infiltra la celda (4 m²), sin sumarle las paredes: en una zanja de 0,5 × 0,3 m la capacidad salta de 2,2 a 4 m².
- **Extremo abierto** (046): la cara abierta no suma ni largo de pared ni superficie. La celda de fuera, si no tiene acequia propia, infiltra entera.

- **En una boca** (037), la celda del hueco no es una acequia por dentro: su zanja tiene capacidad 0, así que infiltra la celda entera, sin paredes. La de tierra, como cualquier otra.

## Criterios de aceptación
Limo, 50 mm por día natural (2.000 unidades por celda y día), suelo seco, caras de 2 m y zanja de 0,5 × 0,3 m salvo que se diga otra cosa; un subpaso de un día natural.
- [ ] Test antes (aserción que falla, hoy 1.500): celda de una cadena recta con 1.500 unidades (0,15 m de agua): el suelo recibe **800** (1,6 de 4 m²) y quedan 700 en la zanja.
- [ ] Los demás casos, en el mismo test con datos:

| Celda | Agua (unidades) | Altura | Mojada | Infiltra (unidades) |
|---|---|---|---|---|
| Recta, zanja justo llena | 3.000 | 0,3 m | 2,2 m² | 1.100 |
| Recta, rebosando por una unidad | 3.001 | — | 4 m² (la celda) | 2.000 |
| Extremo (una sola cara) | 1.500 | 0,15 m | 1,6 m² | 800 |
| Extremo con una cara abierta (046) | 1.500 | 0,15 m | 1,6 m² | 800 |
| A 45° (dos caras de 1,41 m) | 1.410 | 0,2 m | 1,269 m² | 634,5 (exacto, con su resto) |
| Unión de tres caras | 3.000 | 0,2 m | 2,7 m² | 1.350 |
| Recta de 0,2 × 0,2 m | 600 | 0,15 m | 1,0 m² | 500 |
| Celda del hueco en una boca | 5.000 | — | 4 m² (la celda) | 2.000 |
| Zanja de 1,2 m de hondo | 10.000 | 1 m | 5 → 4 m² (tope) | 2.000 |

- [ ] La lámina y el hueco siguen mandando: con 100 unidades en la zanja recta infiltran las 100; con el suelo lleno, ninguna; con el factor de camino a 0,5, la mitad de la tabla.
- [ ] Una celda sin acequia infiltra **exactamente** lo mismo que hoy, también en un trozo con acequias: `InfiltrationTests`, `SoilStepTests` y `SoilStormAndPercolationTests` en verde sin cambiar sus valores esperados.
- [ ] La tormenta no cambia: mismo resultado con y sin acequia en la celda (`RunStorm` cuenta la lluvia sobre los 4 m²).
- [ ] En el solver (`CpuWaterSolver`, con suelo y una cadena de 10 celdas a medio llenar): un paso con un subpaso de humedad da a cada celda lo de la tabla. Quitar la acequia (`ChannelEdit.Removal`) devuelve la celda a la regla de la celda entera en el paso siguiente.
- [ ] Balance **exacto** en unidades finas (lámina + suelo + restos + lluvia pendiente + pérdidas) tras 100 pasos con acequias, y mismo hash con 1 y 16 hilos y con el paso repartido en trozos.
- [ ] Sin desbordar 64 bits con los máximos de los datos (1.000 mm por día, zanja de 1 m): la capacidad se multiplica por los días y se reduce **antes** de aplicar la superficie. Test con esos valores.
- [ ] Coste: con el mapa sin acequias, el subpaso de humedad de la gemela a 4 km no sube más del 2 % `[PREGUNTA: aplicada la recomendada; es una comprobación por trozo, no por celda]`. Con la máquina ocupada, queda pendiente en reposo.

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/Water/DitchCells.cs (el largo de pared en `DitchCell`)
- src/Simulation/Water/DitchLevel.cs (superficie mojada, junto a la superficie libre)
- src/Simulation/Water/Infiltration.cs (la aplica a la capacidad de la lámina)
- src/Simulation/Water/SoilStep.cs (le pasa zanjas y cotas)
- src/Simulation/Water/CpuWaterSolver.cs (las da al suelo; hoy crea `SoilStep` antes que las zanjas)
Tests: `InfiltrationTests.cs`, `SoilStepTests.cs`, `DitchCellsTests.cs` y `DitchLevelTests.cs` (en `tests/Simulation.Tests/Water/`).

## Fuera de alcance
- Montar el suelo en la partida (hidrología 033a).
- La GPU: su infiltración aún no existe; la hace hidrología 039a con esta regla. El registro de la zanja tampoco lleva el largo de pared, pero sale de los largos de cara que sí lleva.
- **La evaporación de la lámina** (`OpenWaterEvaporation`), que tiene el mismo fallo: evapora 4 m² aunque el agua ocupe 1 m². Se propone como pendiente nuevo en el informe de la sesión r1133.
- Que las paredes toquen estratos distintos: cuenta la capa activa de la celda, como hoy.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
En la partida, nada todavía (sin suelo montado). El largo de pared es derivado: no entra en el hash ni en el guardado. La 033a, al montar el suelo, renueva la línea base con esta regla ya dentro.

## Dependencias
- Depende de: 007 y 009 (Implementadas); 037 (el caso de la boca); 046 (el del extremo abierto); hidrología 018 y 032a (Hechas).
- Desbloquea: hidrología 033a y 039a.
- En serie con: 010 (`DitchCells.cs`), y cualquier historia que toque `CpuWaterSolver.cs` o `SoilStep.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación; medida de coste o su pendiente.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
