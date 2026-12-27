# Historia 076: El coste del camino fantasma cabe en el presupuesto

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (solo por la 056; la 079 está Hecha. Referencias contrastadas por r1003 el 2026-12-27 contra `main` `5ca75e99c`: 3 archivos seguros y 2 condicionales; pasa a Lista al integrar la 056)
> **Capa**: Presentación
> **Tipo**: Lógica (rendimiento)
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: CA-H046-4 y la segunda mitad de CA-H046-3. En Release, en el plano de CA-83 (1 km, 40 nodos), el fantasma tarda 4,1-4,2 ms de geometría (p95; límite 2 ms) y 2,8-2,9 ms de malla en CPU (límite 1 ms); de la geometría, 0,5-0,7 ms (p50) y 1,4 ms (p95) son el ensamblado (`historia-046…md`, tabla de CA-H046-4). Causa: todo el trazo redondeado es un solo tramo de 380 vértices y cada movimiento del cursor ensambla el plano entero, corta todas sus piezas (`PlanGhostCutter.CutWith`, `src/Presentation/Tools/PlanGhost.cs:89-100`) y triangula la tira entera.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 «Camino fantasma» («la geometría … se actualiza en cada fotograma y es exactamente la del clic»).
**Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado) D6 (fantasma síncrono e incremental: por fotograma solo se rehacen el tramo fantasma y las uniones que toca; ≤ 2 ms p95 en el plano de CA-83), criterio 4 y nota del 2026-12-21 (nodos de curva); ADR-0017 (aprobado) D9 (≤ 1 ms de CPU por fotograma para la malla).
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Diseño: cómo se rehace solo lo que cambia, sin costura
La costura que evitó la 046a salía de cortar aparte una «ventana» con el tramo fantasma: el quiebro anterior, que el clic redondea, quedaba sin redondear en un lado y redondeado en el otro, y las uniones compartidas salían dos veces. **No se corta ninguna ventana.** El fantasma sigue siendo el plano entero con el clic, con el mismo ensamblador y la misma función de piezas; lo que cambia es que cada paso reutiliza lo que no ha cambiado, comparando por valor:
1. **Nodos de curva (077-079).** El trazo en curso deja de ser un tramo de 380 vértices: en el plano de CA-83 (quiebros de 20°, cuerda ≈ 1,04 m < 2 m) son 39 tramos de unos 25 m unidos en el punto medio de cada arco. Al mover el cursor solo cambian los tramos desde el último nodo que no depende del cursor: el arco del último quiebro colocado (su forma depende de hacia dónde va el cursor) y el tramo hasta el cursor; 2 tramos con curva de un nodo, 3 con curva de dos. Las decisiones del usuario del 2026-12-22 no cambian esta cuenta: un clic sin giro es nodo (P1; más tramos, más cortos) y dos curvas seguidas llevan un nodo de frontera entre ambas (P2), así que el último nodo que no depende del cursor sigue estando, como mucho, 3 tramos atrás. `SectionsKept` (`PlanGhost.cs:104-119`) ya calcula ese prefijo igual.
2. **Piezas incrementales (056).** `PlanGhostCutter` guarda una instancia del cálculo incremental de la 056 y le pasa en cada movimiento el plano entero ya ensamblado; la 056 compara tramo a tramo con lo que tiene y rehace solo los tramos distintos, los nodos de dos ramas de sus extremos y las uniones que los incluyen (también la de un tramo antiguo que el fantasma cruce). CA-H056-2 garantiza que el resultado es idéntico al cálculo completo: «lo dibujado es lo del clic» y «sin costura» siguen siendo ciertos por construcción, no por coincidencia.
3. **Ensamblado incremental.** `RoadPlanAssembler` guarda por versión del plano el ensamblado de los trazos terminados y las posiciones compartidas (`StrokesThroughEachPoint`), y en cada movimiento solo ensambla el trazo en curso con el clic. Dentro de ese trazo, `StraightStroke.Round` se llama entero (39 puntos): redondear solo la cola no es exacto sin más, porque un arco puede quitar el del quiebro anterior (`DropOverlapping`) o convertir en quiebro un punto suave vecino (`RoundWhatTheArcsBend`), y eso puede encadenarse hacia atrás. Solo si CA-H076-3 lo exige se añade el redondeo de la cola con comprobación (se rehace desde 3 quiebros atrás y se amplía mientras el primero rehecho no coincida con el guardado).
4. **Malla.** `PlanMeshCache` (`src/Presentation/Tools/PlanPieceMesh.cs:85`) ya guarda los triángulos de cada pieza por su contorno: con piezas de unos 14 vértices solo se recortan en orejas las 3-5 que cambian. No necesita cambios; se mide.

## Presupuesto estimado (estimaciones de r588 leyendo el código; **nada de esto está medido**)
| Paso | Hoy (medido, Release p95) | Solo 077-079 | 077-079 + 056 + esta historia |
|---|---|---|---|
| Ensamblado | 1,4 ms | ≈ 1,4-1,6 ms | 0,3-0,6 ms (p50); p95 por confirmar, riesgo de ≈ 1 ms |
| Piezas | ≈ 2,7 ms | ≈ 2-4 ms (igual o peor: ≈ 50 000 cruces entre tramos frente a ≈ 18 000) | 0,1-0,3 ms |
| **Geometría total** | **4,1-4,2 ms** | **≈ 3,5-5,5 ms: no cabe** | **≈ 0,6-1,5 ms: cabe en 2 ms, con poco margen si el ensamblado no baja** |
| **Malla en CPU** | **2,8-2,9 ms** | ≈ 0,2-0,5 ms: cabe en 1 ms | igual |
- **Depende de la 056: sí.** Sin ella la geometría no baja de 2 ms con este diseño; los nodos de curva solos arreglan la malla, no la geometría.
- **Riesgo que queda:** el ensamblado. Si tras el punto 3 su p95 sigue cerca de 1 ms, se aplica el redondeo de la cola (5.º archivo). Si aun así la geometría pasa de 2 ms, la historia para y lo dice con los números: la salida entonces es de arquitectura (ADR-0016, «si 4 o 5 fallan tras optimizar, se revisa D7»), no de esta ficha.
- **Condición que pone a la 056** (para la principal; la ficha de la 056 no se toca aquí): que su caché sea por **tramo del plano comparado por valor** (no por trazo de la herramienta), que no compare cada tramo con todos los demás sin un descarte previo por caja envolvente, y que su CA-H056-1 se mida también con el plano de CA-83 ya partido en 39 tramos.

## Criterios de aceptación
- [ ] CA-H076-1 (cierra la segunda mitad de CA-H046-3): al mover el cursor en el plano de CA-83, se rehacen como mucho los tramos desde el último nodo que no depende del cursor (≤ 3), sus nodos y las uniones que tocan; test sobre un contador de tramos y de piezas recalculados (el de la 056, expuesto por `PlanGhostCutter` junto a `Cuts`). Con el cursor cruzando un tramo antiguo del plano, se rehace además ese tramo y su unión, y nada más.
- [ ] CA-H076-2 (lo dibujado es lo del clic, sin costura): en 200 movimientos con semilla fija sobre el plano de CA-83 y sobre uno con una T y una X con la red publicada, las piezas del fantasma son **idénticas** (mismos vértices, contornos y borde, mismo hash I7) a `RoadPlanPieces.Of` del plano con el clic; y tras hacer clic, las piezas del plano colocado son las del último fantasma. Incluye deshacer el último clic y cambiar la red por otra publicación.
- [ ] CA-H076-3 (presupuesto): en Release, en el plano de CA-83, geometría ≤ 2 ms p95 y malla en CPU ≤ 1 ms p95 por fotograma (`TheGhostOfThePlanOfCA83_IsMeasured`, dos ejecuciones, máquina sin otra sesión compilando); se anotan ensamblado, piezas y malla por separado, antes y después. Los límites son constantes del test que citan ADR-0016 D6 y ADR-0017 D9, como en la 056 y la 059 (previa r478, d1).
- [ ] CA-H076-4 (sin estado que cambie el resultado): dos instancias con la misma secuencia de movimientos dan las mismas piezas; vaciar las cachés a mitad no cambia el resultado; con el cursor quieto siguen sin reservarse bytes (`TheSameResolvedPoint_AllocatesNothing`).
- [ ] CA-H076-5 (ensamblado): los trazos terminados no se vuelven a ensamblar mientras no cambia la versión del plano (contador); el ensamblado incremental da exactamente los mismos tramos que `Assemble` sobre todos los trazos (200 planos con semilla fija, con anclas y puntos compartidos entre trazos).
- [ ] CA-H076-6 (se quita la nota): el comentario `[PREGUNTA: aplicada la recomendada — the whole plan with the click is cut…]` de `PlanGhost.cs:82-86` y la decisión propia de la 046a quedan sustituidos por este diseño.
- [ ] CA-H076-7 (TD-481, triaje r722): al medir CA-H076-3 se anota cuánto de la geometría es el perfil (`TerrainFollowingProfile.PointAt`, `:244-259`, que busca la cuerda en orden; `HeightOnSection`, `:451`, que rehace el perfil de un tramo existente), en un trazo de 1 km y con un nodo sobre un tramo largo. Si pasa del 10 %, se escribe la historia de arreglo (Simulation; no entra en los archivos de esta); si no, TD-481 se cierra con la medida. `[PREGUNTA: aplicada la recomendada — umbral del 10 % de la geometría para escribir la historia de arreglo o cerrar TD-481]`
- [ ] CA-H076-8 (captura, hallazgo 3 de la previa r774; ADR-0016 D7 criterio 5): en Release, la primera `CaptureBuilder.Build` de un camino recto de 1 km cuesta ≤ 0,5 ms en el hilo principal (hoy 0,55-0,76 ms con 148 trozos, ficha 105). Se miden además, con el mismo límite (hallazgo 9 de la previa r774; el recto suelto no pasa por el ensanche de los empalmes): el mismo camino de 1 km en paralelo a otro existente a menos de 14,75 m, y un trazo que entra en una calle de 1 km con empalmes cada 34 m o menos (la región sigue la cadena de empalmes que podrían fundirse). Si no cabe sin repartir las copias entre fotogramas, se escribe su historia.
- [ ] CA-H076-9 (primeros movimientos; lo que la 056 deja fuera con su calentamiento de 200): en Release, en el plano de CA-83 y con el proceso recién abierto, sin calentamiento, se anotan en `## Evidencias` los tiempos de geometría y de malla de cada uno de los primeros 20 movimientos (peor caso y cuántos pasan de 2 ms y de 1 ms), en dos ejecuciones, cada una en un proceso nuevo y sin otra sesión compilando. Es una medida, sin límite que haga fallar el test; si algún movimiento pasa de los límites, se dice en el informe y la principal decide si se escribe historia. `[PREGUNTA: aplicada la recomendada — 20 movimientos y sin límite]`

## Archivos
Producción: 3 seguros y hasta 2 condicionales (máximo 5), contrastados contra `main` `5ca75e99c` (los cinco existen; `PlanGhostCutter` está en `PlanGhost.cs:87-186`, corta el plano entero en `:144-158` y `SectionsKept` está en `:162-177`; las líneas de la sección de diseño son anteriores); **recontar al empezar**, con la 056 integrada.
- src/Presentation/Tools/PlanGhost.cs (`PlanGhostCutter`: instancia del cálculo incremental, ensamblado guardado por versión, contadores)
- src/Presentation/Tools/RoadPlanAssembler.cs (ensamblar un trazo sobre lo ya ensamblado)
- src/Presentation/Tools/PlanMarkModel.cs (expone el contador nuevo junto a `GhostCuts`; el corte del plano colocado usa el mismo cálculo)
- src/Simulation/Geometry/StraightStroke.cs (condicional: redondeo de la cola con comprobación, solo si el ensamblado no cabe)
- src/Presentation/Tools/PlanPieceMesh.cs (condicional: solo si la medida de la malla no cabe en 1 ms)
Tests: `tests/Presentation.Tests/Tools/PlanGhostTests.cs` (ampliado).

## Fuera de alcance
El cálculo incremental en sí (056); la malla subida a Godot y su medida en el valle (046b, CA-H046b-3); el fantasma del arco (048); el plano colocado fuera del hilo principal (062, hecho).

## Dependencias
- Depende de: 046a (integrada), **079** (y con ella 077 y 078) y **056**. Orden: 077 → 078 → 079 → 056 → 076. La 056 puede empezar tras la 078 (necesita planos con nodos de dos ramas en su test de medida), en serie con ella si la 078 toca `RoadPlanPieces.cs`.
- La 046b está `Lista` con el exceso de coste aceptado por el usuario hasta esta historia: no la bloquea.

## Qué cambia en el hash y el soak
Nada: presentación pura, y el resultado es idéntico al de hoy por criterio (CA-2). Punto del día 1 12:00 (`b8dd4e089ab7259d`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A, salvo el condicional de `StraightStroke.cs`: entonces batería de `Geometry` con lentas y sus vectores dorados sin cambios.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: el dibujo es idéntico por CA-H076-2.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
