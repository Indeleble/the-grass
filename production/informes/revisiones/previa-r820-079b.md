# Revisión previa de r820-079b (herramientas 079b)

> **Fecha**: 2026-12-25 · **Revisor**: r827-previa-r820 (solo lectura) · **Diff**: `main...sesion/r820-079b` (`7ad85406`..`f0f2b4ac`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 6
Deuda solucionable pendiente: 1

## Qué se ha comprobado
- Filtro: `comprobar-premisas.ps1` sobre `Roads` y `Geometry`. El test (`7ad85406`, `3e7a6f84`) va antes que la implementación (`8b3fd9e7`).
- Rápidas de `Roads` y `Geometry` con los archivos de la rama sobre el `main` actual: 1.922 pasan, 0 fallan, 5 omitidas (4 son de esta historia). Encaja con los cambios de `SectionEnds.cs` que `main` ya tiene. No se ha pasado la solución entera ni las lentas: valen las evidencias de la ficha.
- Tests temporales, ya borrados, con `CurveNodeGame` y `Crossing` de los tests de la rama. «Sin dibujar» quiere decir que la unión de X en la red construida da `overlap` y no tiene piezas.
- Coste: vista previa junto a un camino construido de 25, 50 y 100 nodos de curva: 3,8, 8,4 y 8,2 ms (Debug). Sin hallazgo, aunque `FindCurveNodes` carga la cadena entera; no se ha medido con más de 100.

## Hallazgos

### S1 (serio): un plano construible deja sin plataforma un cruce ya construido
`src/Simulation/Roads/RoadPlanJunctions.cs:531-545` (`FindCauses`) y `:614-626` (`SectionsSplittingRoadsAt`); origen en `CompoundJunction.JoinFarEnds`, que se salta la unión sin `Draft`.
- **Escenario A** (partir el tramo que sigue a N): cruce construido a 25° con 1,5 m, N a 3,7 m de X y un tramo recto detrás; un camino nuevo nace a 2,05, 2,2 o 2,5 m pasado N. La vista previa da `Buildable` sin motivos, la orden se aplica y X queda sin dibujar. También a 22° (N a 4,4 m; 2,05 y 2,2 m) y a 30° (2,05 m).
- **Escenario B** (unirse a un nodo de curva): a 25° y 22°, con un redondeo de 45°, un camino que se une al segundo nodo de la curva (`joined_node(6)`) se construye y X queda sin dibujar.
- **Causa**: la rama de X se acorta hasta la unión nueva P y su corte ya no cabe. `Cuts` da nulo en X, así que no hay `Draft`, y P no se entera. El motivo de X no llega a nadie: X no tiene tramos del plano y `SectionsSplittingRoadsAt` solo mira los caminos partidos que acaban en X, no los que están al otro lado de los nodos de curva. A 3 m y más, donde X aún tiene `Draft`, sí sale `overlap`.
- Antes de esta historia no se podía llegar aquí: la rama acababa en N y ese cruce no se podía construir.
- **Arreglo**: que el motivo de una unión vecina llegue a los tramos del plano que cambian su cadena. Tests: A y B rechazados con `overlap`, y la red sin uniones sin dibujar.

### S2 (serio): borrar el tramo que sigue al nodo de curva deja el cruce sin plataforma
`src/Simulation/Roads/EditRoadHandlers.cs` (`DeleteSegmentHandler`, no cambiado) con la regla nueva de `CurveBranches.cs`.
- **Escenario**: `Crossing(90, 2_000, AwayFromB)` construido; se borra el arco que sale de N. La orden se acepta, X→N queda como un cabo de 2 m, el corte no cabe y la red pasa de una unión dibujada a ninguna. Igual a 35° con N a 2,7 m y a 25° con N a 3,7 m. Es el caso normal de la regla, no un límite.
- **Arreglo**: necesita una decisión, con la recomendada aplicada y marcada `[PREGUNTA]`. Recomendado: una rama que acaba en un cabo suelto más corto que su corte se dibuja como plataforma hasta el cabo, y el borrado sigue permitido. Rechazar el borrado impediría deshacer una curva. Si no cabe en los 5 archivos, historia de arreglo en la misma rama. No se ha probado mover un nodo (`MoveNodeHandler`), que puede acortar la cadena igual: incluirlo en los tests.

### M1 (medio): CA-3 a 2 y 2,6 m no tiene destino
`src/Simulation/Roads/RoadPlanTopology.cs:300-313` (`FindReused`). Ver «Criterios abiertos».

### M2 (medio): la esquina junto a un ramal que nace en arco se come el ancho (deuda solucionable)
`src/Simulation/Geometry/JunctionBuilder.cs:381`. La ficha (hallazgo 3) dice que falla en 5 de 12 casos y que el arreglo de una línea funciona; se revirtió (`8625d59c`) porque cambia piezas de cruces hoy construibles. El archivo es de la rama y el arreglo está escrito y probado: según «Antes de integrar, todo lo solucionable» se hace aquí. La guarda de vértices de la 079b-3 se limita a los ramales rectos y CA-9 se aclara; no hay registro ni historia que lo recoja.

### m1 (menor): los cuatro `Skip` no tienen quien los quite
`CurveNodeBesideACrossingTests.cs:71, 81, 87, 113`. Solo lo dice la ficha 079b. Ver «Criterios abiertos».

### m2 (menor): el hallazgo 4 de la ficha no tiene destino ni escenario
«El orden de las secciones puede cambiar la clase (`PlanEndGroups`, historia 074)»: la 074 está integrada y no hay deuda ni historia que lo recoja. Falta el plano concreto que lo muestra y la entrada con archivo y disparador, o descartarlo con el motivo.

## Criterios abiertos

| Criterio | ¿Puede quedar abierto? | Qué falta |
|---|---|---|
| CA-1 | Sí, por la 079 | El bloqueo es real: `SectionEnds.Touched` mueve N antes de llegar a las uniones, y CA-H079-7b lo arregla. La geometría está probada (`OnTheJunctions_*`) y el evaluador pasa desde 2,7 m. Falta el destino escrito en la 079: quitar los `Skip` de CA-1 y verlos en verde (N a 2 y 2,6 m, y la T). CA-H079-7c solo cubre 35° a 2 m. |
| CA-1b | Sí, por la 079 | Lo mismo: dos ramas de 4 m a 90° con nodo a 2,5 m, y 35° con 1,5 m sin `overlap`. La 079 no nombra ninguno de los dos planos. |
| CA-3 | **No como está** | Construido y probado a 3,5 m. A 2 y 2,6 m, la 079 no basta: X→N queda entero a menos de `s` del camino construido (2 m · sen 35° ≈ 1,15 m) y `FindReused` lo toma por un trozo suyo, así que no se construye y N→M queda sin unir. Leído en el código, no ejecutado: hoy lo tapa el movimiento de N. |

**Para cerrar CA-3 en la rama** basta con dejar escrito su destino, sin tocar código (`RoadPlanTopology.cs` sería el sexto archivo): una historia `Lista` propia, o un criterio en la 079, con la decisión marcada `[PREGUNTA: aplicada la recomendada]`. Recomendado: un trozo que sale de una unión con ese camino con un ángulo permitido no se reutiliza. Tiene que ir antes o a la vez que la 079, que es la que empieza a mandar esos trozos; la 075 no lo cubre. La 079 y la historia nueva las escribe la principal si la rama no las tiene reclamadas.

## Sin hallazgos en
Nombres de cadena y anillos, solape solo más allá del corte (`Touch`, `ComesBackOnItself`), rampas por tramo (`PerRoad`), determinismo (los diccionarios solo se consultan) y separación de Godot.

## Queda apuntado (no se puede resolver ahora)
- Captura del cruce a 35°: la mira el usuario; la ficha dice qué mirar.
- Tamaño de `RoadPlanJunctions.cs` y `RoadPlanEvaluator.cs` (TD-497): historia 090, que espera a esta y a la 079.
- TD-533: la principal la cierra al integrar (CA-4 en verde); cita `CurveNodeContact.cs`, que ya no existe.
