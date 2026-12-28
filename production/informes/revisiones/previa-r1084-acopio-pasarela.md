# Revisión previa: `sesion/r1084-acopio-pasarela` (montaje 048)

Revisión independiente de solo lectura (r1086), 2026-12-28. Diff `main...sesion/r1084-acopio-pasarela`, `1a35c5b4f..17dd23cf4` (4 commits, 5 archivos, 3 de producción).
No se ha compilado la rama ni se han pasado sus pruebas: los resultados y el hash son los que anota la ficha. El coste sí está medido, con la DLL Release que dejó la sesión.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Segundo repaso (`e327e70a5..81ecf73c0`, 3 commits; 2026-12-28)
Solo H4. Sin compilar ni pasar pruebas: los resultados son los de la ficha. `comprobar-historia.ps1`: sin problemas; `comprobar-deuda.ps1`: ninguna EXACTA. Árbol de la rama limpio.
- **H4, cerrado** (`1cdfe82f7`, `SessionTerraformingPorts.cs:19-95`). Mismo resultado que el recorrido entero, comprobado leyendo el código:
  - Cada anillo ofrece todas sus celdas una sola vez, también el anillo 0 y los cortados por el borde; el último llega a la esquina más lejana.
  - La distancia mínima de un anillo (`r × celda − media celda`) es correcta con el punto en cualquier sitio de su celda y también fuera del mapa.
  - Se sigue con distancia igual (`<=`), así que un empate en el anillo siguiente aún puede dar la celda de índice menor.
  - Cambia el orden y el número de preguntas, y no importa: `StockpileSurplus.IsFree` solo lee.
- **Tests** (`b40b2ff2e`, antes del arreglo): el de coste falló con aserción (4242 preguntas, tope 9). El otro compara 2.000 mapas con semilla fija contra una búsqueda exhaustiva, con empates y puntos fuera.
- **Sin deuda nueva.** Sin ninguna celda libre se recorre todo el mapa, como antes: ese caso acaba en excepción y no se puede acortar.

### Lo que trae `main` (hidrología 059): no invalida nada del código
- `git merge-tree` fusiona sin conflictos (`main` en `5a4e93cd1`) y ningún archivo de la rama ha cambiado en `main`. La 059 toca la difusión del agua (`FaceMoves`, GPU) y su dibujo; no toca `PublishedStockpileWater`, los acopios ni los caminos.
- `BaseGameContent.WaterView` cambia de tipo y `WaterView` desaparece; la rama no los usa. Sus tests de pasarela no usan agua ni guardan huellas.
- **Sí caduca el hash de la ficha.** `d0dd847bbbbb5eac` y `52eada2e84f6e527` valen para la rama sin fusionar. Tras integrar, los esperados (semilla 1, con río, según la ficha de la 059) son `b51f042d117a7f13` (día 1 12:00) y `6afe0a3b8f8d1725` (24:00). Si sale otro valor, hay que investigarlo antes de seguir.
- Las líneas base del soak (`baseline-s1-d10.json` y `-d30.json`) siguen con los hashes de antes de la 059: el soak divergirá por ella, no por esta rama, hasta que se renueven con el OK del usuario.

## Repaso (`17dd23cf4..e327e70a5`, 4 commits)
Sin compilar ni pasar pruebas: los resultados y el hash (`d0dd847bbbbb5eac`) son los de la ficha. `comprobar-historia.ps1`: sin problemas; `comprobar-deuda.ps1`: ninguna EXACTA.
- **H1, H2, H3 y la deuda anterior, cerrados.** El margen de la consulta cubre las dos formas de contar una celda, y `StripCells` da las mismas celdas en el mismo orden.
- **H4 (medio), abierto entonces:** `GridNearestFreeCell` recorría el mapa desde la esquina: 31.305 preguntas (7,5 ms) más 12-17 ms de recorrido por acopio automático, con un presupuesto del paso de 4 ms p99. Se pidió buscar por anillos desde el punto.

# Primera revisión (`1a35c5b4f..17dd23cf4`)
Lo que sigue es el informe original; todo está cerrado.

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

### H2 y H3 (menores)
- H2: ningún test ponía una pasarela en obra. H3: `Covers` repetía `RoadPlanSurface.StripCells`. Cerrados.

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
- El soak corto está pendiente (ver arriba el aviso de las líneas base). La ficha aún dice «pendiente el repaso de H4»: se actualiza al integrar. P1 de `hallazgos-abiertos.md` se cierra al integrar.
- `GridNearestFreeCell` recorre los 4 millones de celdas en cada búsqueda, también sin pasarelas: pasado a H4 y arreglado.
