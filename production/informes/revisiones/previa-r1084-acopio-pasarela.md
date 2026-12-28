# Revisión previa: `sesion/r1084-acopio-pasarela` (montaje 048)

Revisión independiente de solo lectura (r1086), 2026-12-28. Diff `main...sesion/r1084-acopio-pasarela`, `1a35c5b4f..17dd23cf4` (4 commits, 5 archivos, 3 de producción).
No se ha compilado la rama ni se han pasado sus pruebas: los resultados y el hash son los que anota la ficha. El coste sí está medido, con la DLL Release que dejó la sesión.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 1

La regla es correcta: rechaza lo que debe, también tras cargar. El defecto es de coste (H1, medio). H2 y H3 son menores.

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
- **Arreglo, sin caché ni estado:** preguntar solo a los tramos cercanos con `RoadNetwork.SectionsNear`, que ya excluye los terminados. El índice guarda solo el eje, así que hace falta margen:
```csharp
// margin: (rules.MaxRoadWidthMm + GridResolve.CellSizeMm + 1) / 2, given in Read; centre: that of the cell
network.SectionsNear(new(centre.X - margin, centre.Z - margin), new(centre.X + margin, centre.Z + margin))
    .Any(id => _decks!.IsFootbridge(id)
        && RoadPlanSurface.StripCells(shape, network.Axis(id), network.Section(id).WidthMm).Contains(cell));
```
- **Tests:**
  - con un `IRoadDecks` que cuente, una celda lejana no pregunta por ninguna pasarela (falla hoy);
  - un tablero de 4 m con el eje en z = 32.500 mm rechaza la fila 15, que está en el trozo vecino (protege el margen; hoy ya pasa).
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

## Deuda solucionable (1)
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
- `GridNearestFreeCell` recorre los 4 millones de celdas en cada búsqueda, también sin pasarelas. Es anterior a la rama y su comentario ya lo destina al índice espacial de ADR-0015; no se ha medido aquí.
