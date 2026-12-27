# Revisión previa de `sesion/r903-143` (herramientas 143)

Fecha: 2026-12-27 · Sesión: r909-previa-r903 · Alcance: `git diff main...sesion/r903-143` (`ba76439ce`..`7efddce04`, 6 commits)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 0

El caso normal (T en un recto o en una curva, un comando) está bien. Los dos medios son casos límite de la geometría de `NodeMerge.cs`; el menor es de la ficha.

## Filtro sin modelo
- `comprobar-premisas.ps1` (en su worktree) y `comprobar-historia.ps1 -Rama`: sin hallazgos. `git merge-tree` con `main`: sin conflictos. Árbol limpio.
- No he compilado ni pasado tests (lo pide el encargo). M1 y M2 salen de leer el código y de calcular aparte, en Python, una copia de `JointOf`, `NodeSide`, `AxisBranch.Of` y `SharedArc.Holds`. Falta verlos fallar en un test de C#.

## Hallazgos

### M1 · medio · en una curva, el orden de dos borrados decide si queda un nodo de más
- `src/Simulation/Roads/NodeMerge.cs:31-40` (`MergeAt`): solo se repasan los nodos del comando, no los extremos del tramo recién unido.
- Escenario: la curva de `TwoTeesOnACurve_InOneCommand_…` (1 km de radio, 8 cuerdas de 8 m), con una T en `axis[7]` y otra a media cuerda entre 6 y 7, borradas en **dos** comandos:
  - primero la de `axis[7]`: sus dos lados tienen dos vértices y N queda a unos 21 mm de la recta: el nodo se queda. Después la otra: se une, pero nadie vuelve a mirar `axis[7]`. Quedan **dos** tramos;
  - en el orden contrario queda **uno**.
- Incumple CA-7 («en dos comandos, en los dos órdenes, coinciden […] nodos extremos») y desmiente la `[PREGUNTA]` 1, que dice que «el eje y los nodos no» dependen del orden. El nodo sobra para siempre: ningún borrado posterior lo mira, salvo que otra rama llegue a él y se borre.
- Los tests no lo ven: el de dos órdenes en curva usa cortes separados por varias cuerdas; el de cortes contiguos usa un solo comando.
- Arreglo: tras una unión **como partes de un mismo arco**, añadir a los pendientes los dos extremos del tramo unido, y unir allí solo si también son partes del mismo arco. Así no se quitan nodos de clic de un recto que nadie ha tocado. Test antes: ese escenario en los dos órdenes.

### M2 · medio · una esquina puede unirse como si fuera un arco
- `NodeMerge.cs:110-114` (`JointOf`) y `SharedArc.Holds` (`KeepTo`): con dos ramas rectas que hacen esquina, si una tiene un vértice intermedio redondeado (`AxisBranch.Of` le lee una flecha de 1 mm), no se para en «esquina» y prueba el arco. `Holds` mira los vértices, pero no que las **cuerdas** sigan al arco.
- Escenario calculado: T=(500000, 500000), P=(498482, 501315), N=(496962, 502630), X=(365659, 575153). Tramo T-P-N de 4 m (P lo dejó una T ya borrada) y tramo N-X de 150 m, con una esquina de unos 12° en N. Al borrar la rama de N, `Holds` acepta un arco de 375 m de radio y los une. Una cuerda de 150 m se separa unos 7,5 m de ese arco; el muestreo admite 10 mm.
- En un sorteo de lados cortos de 4 a 5 m y esquinas de 4° a 25° salieron uniones falsas con el otro lado de 150 m (hasta 12°) y de 300 m (hasta 24°); con 60 y 100 m, ninguna. Es raro, pero posible en el juego.
- Incumple CA-4, paso 2 («se queda si hacen esquina»). La esquina queda dentro de un tramo: `RoadPlanLimits.KinkReasonsOf` la da por `min_radius`, así que mover después un extremo de ese tramo se rechaza siempre, y ya no se puede borrar un solo lado.
- Arreglo: que `KeepTo` exija además que cada cuerda se separe del arco `ArcSampling.ToleranceMm` como mucho (cuerda² / 8R, con el margen del redondeo). Test antes con esas coordenadas; los de T en curva deben seguir en verde.

### m3 · menor · la ficha da por cumplido lo que las `[PREGUNTA]` exceptúan
- CA-4 está marcado con «dos arcos tangentes distintos, en S […] ya cortados […] (se quedan los cuatro casos)», y la `[PREGUNTA]` 2 admite que algunos se unen. No es solo «radio parecido»: con una cuerda de unos 10 mm de flecha a cada lado, se unen hasta una relación de radios de unas 2,8 veces (sale igual de la fórmula y del cálculo).
- CA-7 está marcado con «coinciden […] sentido […] modo en planta», y la `[PREGUNTA]` 1 lo exceptúa.
- Arreglo: escribir las dos excepciones dentro de CA-4 y CA-7, corregir «radio parecido» y, tras M1, revisar la frase sobre los nodos.

## Las cinco `[PREGUNTA]`
1. **CA-7, modo y sentido:** aceptable. El resultado es determinista y el modo en planta no cambia la geometría. Lo que dice de los nodos es falso hoy (M1).
2. **Curvas en S:** aceptable con el límite bien escrito (m3). Con radios iguales los tres puntos están alineados: esos dos tramos solos no permiten distinguirla de un recto. Hace falta una T a una cuerda de N a **cada** lado y otra en N. El trazado no cambia; se pierde poder borrar cada curva sola en ese punto.
3. **«Los otros dos extremos» son los de las ramas:** correcta; con los de los tramos, un arco lejano impediría unir un recto, contra CA-2.
4. **Recto en diagonal a 3 mm:** correcta para el recto, pero no se aplica a la esquina: es la entrada de M2.
5. **Repasar mientras alguno se una:** correcta y termina siempre (cada vuelta quita al menos un nodo). Se queda corta entre comandos (M1).

## Determinismo, guardado y hash
- **Determinismo:** nodos por id ascendente; `ToLookup` y conjuntos solo se consultan; raíz por `DetMath`, distancias a la recta en `Int128`. Sin azar ni reloj.
- **Guardado:** no hay columnas ni formato nuevos. El unido usa `AddSection`, `Replace` y `Transition`; los viejos quedan `Replaced` y sin reemplazo apuntado. `AMerge_RepeatedOrSavedAndLoaded_…` guarda antes y después de unir.
- **Hash:** cambia solo tras borrar o cancelar, como se espera. SimCli no envía esos comandos: el del día 1 a las 12:00 sigue en `1622e6deff71784a` según la ficha. No hace falta renovar la línea base.
- **Orden de `Apply`:** la unión va antes de `LayNeighbours`, y `Leaving` se calcula antes de tocar la red. El unido nace `Built`, así que no pide encargo.

## Choque con `main` (079, 079c, 041b)
- **De texto, ninguno. De comportamiento, no veo ninguno,** pero hay que comprobarlo. La 079 hace que el plano mande un tramo por cada par de nodos: sus nodos de curva conservan la flecha en el trazo y el paso 1 de CA-4 los respeta. Un nodo de clic en un recto se une al borrar su rama, como pide CA-1.
- La rama no usa lo que cambió la 079 en `RoadPlanTopology` y `RoadPlanJunctions`, salvo a través de `LayNeighbours`. La 041b es solo de presentación.
- **Sí hay que hacer `git merge main` en la rama y probar, antes de integrar:** `CurveNodeBesideACrossingTests.LooseEnds.cs` (cambiado aquí) pasa por el evaluador nuevo de `main`, y su verde es del código anterior. Pasar `Roads` (rápidas, y lentas en Release) y las rápidas de la solución.
- Conviene un test nuevo con el plano de la 079: recto, curva y recto, una T en la curva y otra en su nodo inicial; al borrar las dos, quedan tres tramos.

## Deuda
- TD-465 (EXACTA, filas muertas) no se puede pagar aquí: su destino es caminos 035, bloqueada por la 032. Esta historia añade dos filas muertas por unión; subir su prioridad al desbloquearla.
- TD-495 (CARPETA, cuerdas en vez de arcos) es la causa de fondo de M1, M2 y la S. La rama no la introduce; añadir esta consecuencia a su entrada.

## Para la principal
- Editar todavía no borra en pantalla (133 pendiente): el jugador no llega hoy a estos casos. En la 133, una unión cambia el id de tramos que el jugador no marcó; CA-H133-11 ya cubre sus marcas.
- La 138 depende de esta: que espere a que quede limpia.
