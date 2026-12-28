# Revisión previa: sesion/r1043-051b (historia herramientas 051b, quiebros rectos de un trazo con arcos)

> **Fecha**: 2026-12-28 · **Revisor**: sesión r1051-previa-r1043 (solo lectura, Opus) · **Diff**: `main...sesion/r1043-051b` (`fd1d0b5c3` test → `68175f015` feat → `1e5ebf5de` docs)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 0

El redondeo es correcto y los arcos no se mueven. Falla el corte en nodos: el clic donde una recta se une a un arco puede dejar de ser nodo.

## Filtro sin modelo
- `comprobar-premisas.ps1` (`src/Presentation/Tools`), `comprobar-historia.ps1 -Rama` y `comprobar-deuda.ps1 -Rama`: sin hallazgos. Árbol limpio y fusión con `main` sin conflictos (`git merge-tree`).
- No he compilado ni pasado tests: el verde es el de la ficha. Los hallazgos salen de leer el código, con las cuentas hechas a mano.

## Hallazgos
1. **[MEDIO] El clic entre una recta y un arco pierde su nodo si el redondeo acaba a menos de 2 m de él.**
   - **Dónde**: `RoadPlanAssembler.cs:146-149` (`IsBetweenLines` impide cortar ahí) con `StrokeNodes.cs`, `AddFrontiers` y `Frontier`.
   - **Escenario**: clics rectos en (0, 0), (20, 0) y (20, 4) m; tecla M y curva tangente hasta (30, 14). El redondeo del quiebro acaba en E = (20; 3,001), a 0,999 m del clic B = (20, 4). `StrokeNodes` ve dos curvas con un recto corto entre ellas y deja un solo nodo, el menor en (X, Z): E. B desaparece y el tramo siguiente es recta de 0,999 m más arco. Trazado hacia el otro lado, el que queda es B: el resultado depende de la orientación en el mapa.
   - **Cuándo**: tramo recto entre quiebro y arco más corto que el alcance del redondeo + 2 m. Con 90° y radio de 3 m, entre 3 y 5 m. También con el arco delante de las rectas.
   - **Incumple** la regla 11 («cada clic añade un nodo»; entre el nodo de un clic y una curva, el recto corto «se funde en la curva»; «mandan los clics»). `StrokeNodes` solo cuenta como clic el punto entre dos rectas o el extremo del trazo, y B no es ninguno.
   - **Consecuencias**, además del nodo que falta:
     - B anclado a un nodo construido: su ancla queda dentro de un tramo, donde no se resuelve (solo se miran los extremos). E pasa a ser un nodo nuevo a menos de 2 m del construido, que `RoadPlanEvaluator.NodeSpacing` está para rechazar (`node_spacing`). No he ejecutado el caso.
     - Arco no tangente en B (tres puntos): el giro queda dentro de un tramo y `ArcJointReasonsOf` lo rechaza por `min_radius`; con nodo en B, un giro no suave es una esquina de unión.
   - **No empeora `main`**: allí el quiebro sin redondear ya hacía el plano no construible. Es un defecto de lo que esta historia hace construible.
   - **Arreglo**: cortar el lado también en todo punto donde se tocan una recta y un arco, y en todo punto anclado o compartido sin mirar qué tiene al lado. Así B es extremo, y por tanto clic, y el nodo generado E cede. Mismo archivo; los tests actuales deberían seguir valiendo.
   - **Tests antes**: el escenario de arriba, en los dos sentidos y girado 180°; B anclado a un nodo, resuelto con `RoadPlanTopology.Resolve` (como `RightAngleEngagedToANode_BothSidesJoinTheNode`); B sobre un punto de otro trazo del plano.
2. **[MENOR, test] La tangencia tras redondear solo se prueba con tramos paralelos a los ejes**, donde el fin del redondeo cae exacto en la rejilla. `RoadPlanAssemblerArcKinkTests.cs`: añadir un tramo oblicuo con resto de pocos milímetros y otro de metros antes de un arco tangente, y comprobar con `RoadPlanLimits` que no sale `min_radius`. Por lectura debe pasar (ver abajo).
3. **[MENOR, ficha] «En tangente no existe; solo al pasar de recta a tres puntos» no es cierto.** También sale al volver a recto tras un arco: el clic recto va en cualquier dirección. Corregir la frase de la `[PREGUNTA]` en la ficha y, con el arreglo 1, la primera decisión propia y el comentario «A point beside an arc … does not split».

## Las tres decisiones de la sesión
| Decisión | Juicio |
|---|---|
| El quiebro entre recta y arco no tangente no se redondea | Correcta: pide geometría nueva. Falta corregir cuándo aparece (hallazgo 3). |
| El enganche solo parte entre dos rectas | **No vale.** «Como hoy» era inocuo porque B siempre quedaba como nodo; con el redondeo al lado, ya no (hallazgo 1). |
| Todas las secciones de un trazo con arcos van en modo curva | Correcta: es el modo con que se dibujó, se guarda como dato y no cambia la geometría. |

## Lo mirado en particular
- **Los arcos no se mueven**: `StraightStroke.Round` no mueve los extremos de una serie, y `PartsOf` copia flecha, final y marca del arco.
- **Tangencia**: el recto que queda sigue la dirección original salvo el redondeo a milímetros. `AreTangent` admite la tolerancia más 2 mm y `HidesACorner` cubre los restos muy cortos. Si el redondeo gasta todo el tramo (3 001 mm), toca el arco en B y hay un solo nodo.
- **Anclas**: el extremo compartido sale una sola vez, con el ancla del trazo, tanto de serie a arco como de arco a serie. Un quiebro anclado entre rectas parte y conserva la suya. Falla lo del hallazgo 1.
- **Marca de ajustado**: sale de cada parte, también en un arco ya abierto; `OpeningsOf` la mide antes de cortar.
- **Quiebros muy juntos (068b)**: el reparto se hace dentro de cada serie, y el extremo junto al arco exige sitio completo. No encuentro conflicto con `TightKinks`, pero no he probado arcos de más de media vuelta detrás.
- **Vista previa y confirmación coinciden**: fantasma, corte del plano y `PlanConfirmation` usan el mismo ensamblador, tipo, ancho y límites. El hallazgo 1 sale igual en todos.
- **Trazo sin arcos**: mismo camino que antes. Una serie sin longitud ya no manda un tramo nulo.
- **TDD**: test antes que implementación y fallo inicial por aserción.

## 068c: alcanzable, debe pasar a Lista con los criterios puestos al día
**Sí, el jugador ya llega**, y no por esta rama: desde que la 048 está en `main`, con M y X.
- **Arco seguido de arco no tangente** (curva y después tres puntos con otra dirección): es el hueco real. `KinkReasonsOf` se salta los arcos, y `ArcJointReasonsOf` y `EndJointReasonsOf` solo miran recta con arco. Un giro suave entre dos arcos no da ningún motivo.
- **Recta con arco**: ya se rechaza dentro de un tramo, y entre dos tramos si el giro es suave. Los dos ejemplos de CA-H068c-1 dan `min_radius` por lectura, así que ese criterio ya no tendría test que falle.
- **Antes de `Lista`**: (a) repetir su barrido con el código actual, porque no está comprobado que las piezas lleguen a pisarse; (b) reescribir CA-H068c-1 para arco con arco, en un tramo y en dos, ya que la herramienta corta en los arcos; (c) quitar «antes de la 051», corregir «Causa leída» y «Quién llega»; (d) `/story-readiness`.
- No bloquea la 051b: toca `src/Simulation`, y esta rama solo ensambla.

## Queda apuntado, con destino
- **Clic entre dos arcos, sin ancla, junto a la unión de una curva de tres puntos de dos arcos**: puede perder su nodo por la misma regla del menor en (X, Z). Es anterior a la rama y no se arregla en el ensamblador: `PlanStroke` no distingue un clic de la unión interna de una curva. Destino propuesto: criterio nuevo en la 068c, o historia propia si el barrido confirma el caso.
- **Captura**: el cambio se ve en el valle; mirar un quiebro recto antes de una curva al cerrar la historia.

## Para la principal
- Arreglar los tres hallazgos en la rama; el 1 cambia comportamiento y no cabe en la vía corta sin su test. Después, repaso de lo cambiado.
- Épica: la 051b sigue en «Lista» (línea 95) y la 068c en «Borrador» (línea 222).
