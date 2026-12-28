# Revisión previa: sesion/r1043-051b (historia herramientas 051b, quiebros rectos de un trazo con arcos)

> **Fecha**: 2026-12-28 · **Revisor**: sesión r1051-previa-r1043 (solo lectura, Opus) · **Diff**: `main...sesion/r1043-051b` (`fd1d0b5c3` test → `68175f015` feat → `1e5ebf5de` docs) · **Repaso**: sesión r1054-repaso-r1043, `1e5ebf5de..9ff0b0c75`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

Los tres hallazgos de la primera revisión están cerrados. El caso teórico que apunta la sesión se alcanza, y una misma marca lo arregla junto con el clic entre dos arcos, que la primera revisión dejó apuntado.

## Repaso de los arreglos (`d816fc07f` test → `98dc4c546` fix → `9ff0b0c75` docs)
Solo lectura: no he compilado ni pasado tests; el verde es el de la ficha. `comprobar-premisas.ps1` sin hallazgos, árbol limpio, fusión con `main` sin conflictos.

| Hallazgo | Estado |
|---|---|
| 1 [MEDIO] El clic entre recta y arco pierde su nodo | **Cerrado.** `RoadPlanAssembler.cs:146-149` corta en todo punto anclado, compartido o entre recta y arco: el clic es extremo y el nodo del redondeo cede. Tests en los dos sentidos, girado, anclado a un nodo y sobre otro trazo, con fallo inicial por aserción. |
| 2 [MENOR, test] Tangencia con tramo oblicuo | **Cerrado.** `RoadPlanAssemblerArcTangencyTests`, con restos de 4 mm y de 3,5 m. |
| 3 [MENOR, ficha] Cuándo sale el quiebro no tangente | **Cerrado.** `[PREGUNTA]`, decisión propia y comentario corregidos. |

**Nodos de más en trazos sin quiebros: ninguno, salvo el hallazgo 4.** Entre recta y arco ya había nodo (inicio o fin del arco), en el mismo punto. La serie de rectas ya acababa en el arco, así que el redondeo no cambia. Un trazo sin arcos no pasa por la condición nueva.

## Hallazgo abierto
4. **[MENOR] La unión interna de una curva de tres puntos cuenta como clic si una de sus mitades sale recta** (`RoadPlanAssembler.cs:149`).
   - **Por qué**: la flecha se trunca a milímetros (`ArcFromTangent.Sagitta`) y una mitad puede quedar en 0. `ToolPlan.PlaceCurve` solo exige 2 m al final de la curva, no a su unión interna.
   - **Escenario** (mm, relativo al inicio; cuentas a mano y en coma flotante, sin ejecutar el juego): inicio (0, 0), control (20 000, 0), final (1 900, 5). La unión cae en (1 900, 2 o 3). La primera mitad tiene flecha 0,6, o sea 0: recta de 1,9 m. La segunda se abre a media vuelta de 3 m de radio y el final se va a unos 6 m, así que el clic se admite.
   - **Efecto**: dos nodos nuevos a 1,9 m, que `RoadPlanEvaluator.NodeSpacing` rechaza (`node_spacing`). Con el código anterior la unión cedía ante el clic y quedaba un solo tramo. **Lo introduce el arreglo 1.**
   - **Alcance**: muy raro. El final pedido debe quedar a menos de 2 m del inicio y a 1-7 mm de la recta hacia el control. Alinear los dos clics en un rumbo oblicuo también puede darlo, por el redondeo a milímetros. El plano se rechaza con motivo; no se corrompe nada.
   - **Merece guarda**: es una regresión y se arregla con la deuda de abajo. **No vale** saltarse el corte cuando la recta mide menos de 2 m: con un arco a cada lado no se sabe qué extremo es el clic y se volvería a perder.

## Deuda solucionable (1)
- **El clic entre dos arcos pierde su nodo junto a la unión interna de una curva.** La primera revisión lo apuntó a la 068c, en Borrador, porque «`PlanStroke` no distingue un clic de la unión interna». Se puede distinguir: `PlaceCurve` lo sabe al colocar.
  - **Escenario corriente**: inicio (0, 0), control (20 000, 0), final B (21 400, 600) y después una curva tangente. La unión cae en (19 943, 280), a 1,49 m de B, con radio de 4 m y sin abrir. Son dos nodos generados a menos de 2 m: `StrokeNodes.Thinned` deja el menor en (X, Z), la unión, y B desaparece. Girado 180°, queda B. Incumple la regla 11 («cada clic añade un nodo»). Es anterior a la rama.

## Arreglo propuesto para los dos
Marcar en el trazo la unión interna, y en `RoundedSides` cortar en todo punto que toque un arco y no sea unión interna; anclado o compartido corta siempre.
- **Archivos (4)**: `PlanStroke.cs` (la marca, también en `Reversed`, `Load` y `WithLevel`), `ToolPlan.cs` (`PlaceCurve`), `PlanGhost.cs` (`ArcsFrom` y `CutWith`, para que fantasma y plano coincidan) y `RoadPlanAssembler.cs`.
- **Tests antes**: los dos escenarios, colocados con `PlaceCurve`, al derecho y al revés y el segundo girado 180°; un trazo reabierto por el inicio conserva la marca; fantasma y plano dan los mismos tramos.
- **Ficha**: anotar la marca en «Decisiones propias» y «Archivos».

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
- Arreglar el hallazgo 4 y la deuda en la rama, y repaso de lo cambiado. Cambia comportamiento: no cabe en la vía corta.
- Épica: la 051b sigue en «Lista» (línea 95) y la 068c en «Borrador» (línea 222).
