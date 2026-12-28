# Revisión previa: `sesion/r1084-acopio-pasarela` (montaje 048)

Revisión independiente de solo lectura (r1086), 2026-12-28. Diff `main...sesion/r1084-acopio-pasarela`, `1a35c5b4f..17dd23cf4` (4 commits, 5 archivos, 3 de producción).
No se ha compilado la rama ni se han pasado sus pruebas: los resultados y el hash son los que anota la ficha. El coste sí está medido, con la DLL Release que dejó la sesión.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

Repaso del 2026-12-28 sobre `17dd23cf4..e327e70a5`: H1, H2, H3 y la deuda anterior están bien arreglados. Queda abierto H4 (medio), que es también la deuda pendiente (la misma, contada en las dos líneas).

## Repaso (`17dd23cf4..e327e70a5`, 4 commits)
Sin compilar ni pasar pruebas: los resultados y el hash (`d0dd847bbbbb5eac`) son los de la ficha. `comprobar-historia.ps1`: sin problemas; `comprobar-deuda.ps1`: ninguna EXACTA.
- **H1, cerrado.** El margen (`(ancho máximo + celda + 1) / 2`) cubre las dos formas de contar una celda: su centro bajo el ancho y el eje que la cruza. El índice no guarda tramos terminados, así que quitar `HasLiveSection` no cambia la regla. El test de coste falló antes con aserción (esperado 0, salió 1) y el del trozo vecino protege el margen.
- **H2, cerrado:** casos en obra y `Blocked`. **H3, cerrado:** `Covers` desaparece y la ficha lleva la medida.
- **Deuda anterior, cerrada:** `FootbridgePlan` y `RoadFootprints` llaman a `StripCells`, mismas celdas y mismo orden, en un `refactor` aparte.

### H4 (medio): la búsqueda de celda recorre el mapa entero y pregunta por miles de celdas que sobran
`src/Simulation/Session/SessionTerraformingPorts.cs:23-42` (`GridNearestFreeCell.TryFind`). Es anterior a la rama, pero **se puede quitar ahora con poco cambio**: un método de un archivo.
- **Causa.** Los 7,5 ms son 31.305 preguntas de 0,24 µs. Salen del orden del recorrido: empieza en la esquina del mapa y pregunta por cada celda que mejora a la anterior, aunque la buena sea la del propio punto. Abaratar la pregunta no lo arregla.
- **Hay más coste que esos 7,5 ms.** El recorrido de los 4 millones de celdas, con una condición que no cuesta nada, tarda **12-17 ms** (medianas de 15 búsquedas a 1/4, 1/2 y 3/4 del mapa de 2000 × 2000; DLL Release de la sesión, máquina sin aislar). En total, unos 20 ms o más por acopio automático, con o sin pasarelas, frente a un presupuesto del paso de 4 ms p99.
- **Arreglo:** recorrer anillos cuadrados desde la celda del punto (ajustada al mapa) y parar cuando ningún anillo siguiente pueda mejorar:
```csharp
// Every cell of ring r is at least this far from the point.
var gap = Math.Max(0L, ((long)ring * GridResolve.CellSizeMm) - (GridResolve.CellSizeMm / 2));
if (gap * gap > nearest) break;   // «>», not «>=»: a tie may still hold a lower cell
// in the ring: ask only if distance < nearest || (distance == nearest && candidate.Value < cell.Value)
```
- **Mismo resultado:** la más cercana y, en empate, la de índice menor; el hash no debe cambiar. Comprobado con un modelo en Python de los dos recorridos: 40.000 mapas al azar (de 1 a 14 celdas de lado, ocupación variada, puntos dentro y fuera), 0 diferencias. Con todo libre hace 1 pregunta. Solo si no hay ninguna celda libre recorre todo el mapa, como hoy.
- **Tests:** (a) con todo libre y el punto en el centro de un mapa grande, `isFree` se llama como mucho 9 veces (falla hoy); (b) igual que una búsqueda exhaustiva en mapas con semilla fija, con empates y puntos fuera del mapa. Los cinco casos de empate de `SessionTerraformingPortsTests` siguen valiendo.
- **Alcance:** es el sexto archivo de producción: no pasa del tope de `CLAUDE.md` (6), pero sí de los 5 de `sesiones.md`. Según «Antes de integrar, todo lo solucionable» (punto 3), va como historia corta de arreglo en esta misma rama. Después, hash con río y repaso de este revisor; se actualiza el coste de la ficha.
- El índice espacial de ADR-0015 no es motivo para esperar: el propio comentario del código dice que aún no existe, y el arreglo no lo estorba.

# Primera revisión (`1a35c5b4f..17dd23cf4`)
Lo que sigue es el informe original; H1, H2, H3 y su deuda están cerrados.

## Filtro sin modelo
- `comprobar-premisas.ps1` (Session): sin hallazgos. `comprobar-historia.ps1 -Rama`: sin problemas.
- `comprobar-deuda.ps1 -Rama`: ninguna EXACTA; 9 de CARPETA (carga, mods, puertos), sin disparador cumplido.
- Test antes que implementación, con aserciones como fallo inicial. Árbol limpio.

## Hallazgos

### H1 (medio): cada acopio automático para la partida más de 100 ms por pasarela
`src/Simulation/Session/FootbridgeStockpileObstacles.cs:31-44`, llamado desde `StockpileSurplus.cs:213-227` y `SessionTerraformingPorts.cs:21-42`
- **Dónde pesa.** Al hacer un acopio automático, `GridNearestFreeCell` recorre el mapa y pregunta por cada celda más cercana que la mejor hasta entonces. En el mapa de 2000 × 2000 celdas, con todo libre, son 11.285, 31.305 y 57.010 preguntas para una excavación a 1/4, 1/2 y 3/4 del mapa. Cada una recorre todos los tramos de la red y recalcula la franja de cada pasarela viva, esté donde esté.
- **Medida** (`RoadPlanSurface.StripCells`, el mismo cálculo; ancho 1,5 m; mediana de 5 tandas de 31.305 preguntas; sin contar el recorrido de la red):

| Pasarela | Por pregunta | Por acopio automático, excavando en el centro |
|---|---|---|
| 16 m | 4,2 µs, 3,8 KB | 130 ms, unos 118 MB reservados |
| 30 m | 5,7 µs, 4,9 KB | 180 ms, unos 155 MB reservados |

- **Escenario:** 5 pasarelas de 30 m y una zanja en el centro. El paso que hace el acopio tarda unos 0,9 s más, y cerca de 1,6 s a 3/4 del mapa (extrapolado). Pasa con el primer corte sin acopio que lo reciba y cada vez que se llenan los que hay (2.000 m³ cada uno). El presupuesto del paso es de 4 ms p99.
- **Arreglo, sin caché ni estado:** preguntar solo a los tramos cercanos con `RoadNetwork.SectionsNear`, con margen (hecho en `7bcec146e`).
- **No se recomienda** guardar las celdas por `Revision`, como `RoadSurfaceCells`: el contrato del puerto lo prohíbe (`StockpilePorts.cs:27-28`). Hoy no fallaría, porque la hierba no recibe este objeto, pero sería una trampa si algún día lo recibe.

### H2 (menor): ningún test pone una pasarela en obra
`tests/Simulation.Tests/Session/SessionFootbridgeStockpileTests.cs:78-101`
- La decisión aplicada nombra tres casos: hecha, sin empezar y en obra. Hay test de los dos primeros y de la cancelada, no del tercero.
- Escenario: alguien cambia `HasLiveSection` por «hecha o sin empezar»; todo sigue en verde y se puede poner un acopio bajo una obra.
- Arreglo: pasar a `UnderConstruction` el tramo de `AddDeckNotBegun` con `Transition` y esperar el rechazo. Conviene añadir `Blocked`, que también está vivo.

### H3 (menor): `Covers` repite un método que ya existe
`src/Simulation/Session/FootbridgeStockpileObstacles.cs:37-44`
- `RoadPlanSurface.StripCells` da esas mismas celdas. El arreglo de H1 ya lo usa y `Covers` desaparece.
- En la ficha, «Coste: … Sin medir» se cambia por la medida posterior al arreglo.

## Deuda solucionable (cerrada en `479382671`)
- La misma repetición, anterior a la rama, en `src/Simulation/Roads/FootbridgePlan.cs:208-210` y `src/Simulation/Roads/RoadFootprints.cs:131-138`: ambos pueden llamar a `StripCells`. Son dos archivos más (5 en total) en un commit `refactor(...)` aparte, sin cambio de comportamiento.

## Lo que se pedía mirar
1. **Determinismo: correcto.** Sin azar, reloj ni estado. La respuesta es un sí o no y no depende del orden de los tramos.
2. **Carga: correcta.** `Read` recibe la red ya montada, y la carga importa sobre ese mismo objeto. Las celdas se calculan en cada pregunta, así que no hay nada que rehacer. El test guarda, carga, rechaza en las dos partidas y compara el hash.
3. **Pasarela sin empezar o en obra: se rechaza.** `HasLiveSection` solo deja fuera Cancelled, Split, Dismantled y Replaced; cuentan también Blocked, Cut y En reemplazo. Es coherente con la regla 5, que lo pide simétrico a que la pasarela no pase sobre acopios. Falta el test (H2).
4. **Cierres e hierba: no pagan este coste.** Reciben el puerto del anfitrión, no el compuesto (`SessionTerraforming.cs:185`, `SessionVegetation.cs:37`). El compuesto solo llega a `StockpilePlacement`. También es lo correcto: bajo un tablero crece hierba y el terreno puede cambiar (regla 11).
5. **Orden del jugador:** pregunta solo por las celdas del acopio; coste despreciable.

## Comprobado sin defecto
- El anfitrión responde primero, y entre varias celdas gana el motivo menor: edificio y almacén conservan el suyo.
- Las celdas son las mismas que usa la pasarela al trazarse (`FootbridgePlan.CellsUnder`): las dos reglas no se contradicen.
- `AddAutomatic` solo se llama tras `WhyNot`: no hay otro camino que ponga un acopio automático bajo un tablero.
- Entre montar la terraformación y llamar a `Read` no se coloca ningún acopio.

## Para la principal
- H1 toca lógica de `src/Simulation`: vía normal, con repaso de este revisor, no la vía corta.
- El soak corto está pendiente. P1 de `hallazgos-abiertos.md` se cierra al integrar.
- `GridNearestFreeCell` recorre los 4 millones de celdas en cada búsqueda, también sin pasarelas: medido en el repaso y pasado a H4.
