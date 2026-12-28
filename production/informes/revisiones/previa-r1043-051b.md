# Revisión previa: sesion/r1043-051b (historia herramientas 051b, quiebros rectos de un trazo con arcos)

> **Fecha**: 2026-12-28 · **Revisor**: sesión r1051-previa-r1043 (solo lectura, Opus) · **Diff**: `main...sesion/r1043-051b` · **Repasos**: r1054-repaso-r1043 (`1e5ebf5de..9ff0b0c75`) y r1057-repaso-r1043 (`9ff0b0c75..a4f35f436`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal (2026-12-28), `a4f35f436..10cb0241f`:** la deuda está pagada: `RoundedRun` no redondea sobre la unión de dos mitades rectas. Test antes (`958bdddbe`), al derecho y al revés; leído el diff, el verde (1385 de `Tools`) es el de la sesión. Lo de abajo es el repaso anterior.

El hallazgo 4 y la deuda del clic entre dos arcos están cerrados, y la marca `Join` se conserva en todo el recorrido del trazo. Queda un caso raro del mismo tipo, anterior a la rama, que la marca nueva permite arreglar en un archivo.

## Tercera vuelta (`baff7d5a5` test → `c56f3c52c` fix → `a4f35f436` docs)
Solo lectura: no he compilado ni pasado tests; el verde es el de la ficha. `comprobar-premisas.ps1` y `comprobar-deuda.ps1` sin hallazgos, árbol limpio, fusión con `main` sin conflictos.

| Pendiente | Estado |
|---|---|
| 4 [MENOR] La unión interna de una curva con una mitad recta cuenta como clic | **Cerrado.** `RoadPlanAssembler.cs:162` no corta en la unión marcada. Test al derecho y al revés, con fallo inicial por aserción. |
| Deuda: el clic entre dos arcos pierde su nodo | **Cerrada.** Todo clic que toca un arco corta. Test al derecho, al revés y girado 180°. |

**La marca `Join`, operación por operación** (por lectura):
- **Colocar**: `PlaceCurve` pone `AtEnd` y `AtStart`; con una sola parte, `None`. El fantasma (`ArcsFrom`) hace lo mismo, y `CutWith` copia los tramos.
- **Invertir**: `PlanSpan.Reversed` intercambia los extremos, y la condición, que mira el tramo anterior, vale en los dos sentidos.
- **Cargar, cambiar nivel, terminar, reabrir**: `Load`, `WithLevel`, `CurrentStroke` y `StrokeReopened` copian los tramos enteros.
- **Deshacer y rehacer**: los pasos guardan el tramo o el trazo inmutable. `TwoArcsPlaced` pone y quita las dos mitades juntas, así que nunca queda una marca suelta.
- **Cortar por cambio de tamaño** (`StrokeCut`): corta en el clic anterior a la curva; las dos mitades van al trazo nuevo con su marca.
- **Plano retirado o rechazado**: vuelven los mismos `PlanStroke`.
- **Editar puntos y guardar**: no hay operación que edite puntos de un trazo del plan, ni he encontrado código que guarde el plano.
- **Anclada o compartida**: la unión corta igual, como debe.

## Deuda solucionable (1)
- **[MENOR] Si las dos mitades de la curva salen rectas, su unión sigue contando como clic** (`RoadPlanAssembler.cs`, `RoundedRun`). Es anterior a la rama y del mismo tipo que el hallazgo 4.
  - **Por qué**: sin arco al lado, la unión entra en la serie de rectas como un punto más. `StraightStroke.Round` la deja (giro suave) y `StrokeNodes.ClicksOf` la toma por clic, que no cede ante nadie.
  - **Escenario** (mm, relativo al inicio): inicio (0, 0), control (10 000, 3), final (11 000, 0). La unión cae en (10 000, 1 o 2), con flecha 0 en las dos mitades. Son dos nodos a 1 m, que `RoadPlanEvaluator.NodeSpacing` rechaza (`node_spacing`). Cuentas hechas con un script que copia las fórmulas, no con el juego.
  - **Alcance**: muy raro. El control debe quedar a menos de 2 m de un extremo y a pocos milímetros de la recta entre ambos (1 a 8). Con los dos clics alineados en un rumbo oblicuo, el redondeo a milímetros lo da en torno al 0,3 % de los casos con el control así de cerca. El plano se rechaza con motivo; no se corrompe nada.
  - **Arreglo (1 archivo)**: que `RoundedRun` no pase a `Round` los puntos interiores cuyo tramo anterior lleve `CurveJoin.AtEnd`. Solo las uniones sin ancla ni otro trazo son interiores, porque las demás ya cortan. El eje se mueve unos milímetros.
  - **Test antes**: ese escenario con `PlaceCurve`, al derecho y al revés: dos nodos, inicio y final.

## Lo mirado en la primera revisión, que sigue valiendo
- **Los arcos no se mueven**: `StraightStroke.Round` no mueve los extremos de una serie, y `PartsOf` copia flecha, final y marca del arco.
- **Tangencia**: el recto que queda sigue la dirección original salvo el redondeo a milímetros. `AreTangent` admite la tolerancia más 2 mm y `HidesACorner` cubre los restos muy cortos. Si el redondeo gasta todo el tramo (3 001 mm), toca el arco en B y hay un solo nodo.
- **Anclas**: el extremo compartido sale una sola vez, con el ancla del trazo, tanto de serie a arco como de arco a serie. Un quiebro anclado entre rectas parte y conserva la suya.
- **Marca de ajustado**: sale de cada parte, también en un arco ya abierto; `OpeningsOf` la mide antes de cortar.
- **Quiebros muy juntos (068b)**: el reparto se hace dentro de cada serie, y el extremo junto al arco exige sitio completo. No encuentro conflicto con `TightKinks`, pero no he probado arcos de más de media vuelta detrás.
- **Vista previa y confirmación coinciden**: fantasma, corte del plano y `PlanConfirmation` usan el mismo ensamblador, tipo, ancho y límites.
- **Trazo sin arcos**: mismo camino que antes. Una serie sin longitud ya no manda un tramo nulo.
- **TDD**: test antes que implementación y fallo inicial por aserción.

## 068c: alcanzable, debe pasar a Lista con los criterios puestos al día
**Sí, el jugador ya llega**, y no por esta rama: desde que la 048 está en `main`, con M y X.
- **Arco seguido de arco no tangente** (curva y después tres puntos con otra dirección): es el hueco real. `KinkReasonsOf` se salta los arcos, y `ArcJointReasonsOf` y `EndJointReasonsOf` solo miran recta con arco. Un giro suave entre dos arcos no da ningún motivo.
- **Recta con arco**: ya se rechaza dentro de un tramo, y entre dos tramos si el giro es suave. Los dos ejemplos de CA-H068c-1 dan `min_radius` por lectura, así que ese criterio ya no tendría test que falle.
- **Antes de `Lista`**: (a) repetir su barrido con el código actual, porque no está comprobado que las piezas lleguen a pisarse; (b) reescribir CA-H068c-1 para arco con arco, en un tramo y en dos, ya que la herramienta corta en los arcos; (c) quitar «antes de la 051», corregir «Causa leída» y «Quién llega»; (d) `/story-readiness`.
- No bloquea la 051b: toca `src/Simulation`, y esta rama solo ensambla.

## Queda apuntado, con destino
- **Captura**: mirar en el valle un quiebro recto antes de una curva al cerrar la historia (solo la ve el usuario).

## Para la principal
- Arreglar la deuda en la rama. Es un filtro de unas 5 líneas en `src/Presentation`, con su test antes; basta repasar ese diff.
- Épica: la 051b sigue en «Lista» (línea 95) y la 068c en «Borrador» (línea 222).
