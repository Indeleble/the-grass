# Revisión previa de `sesion/r888-079` (herramientas 079 y 079c)

Fecha: 2026-12-27 · Sesión: r897-previa-r888 · Alcance: `git diff main...sesion/r888-079` (`f913071b`..`35009ecb`, 11 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Segundo repaso del 2026-12-27 (r904-repaso-r888, commit `d2f6b581`, único desde el anterior): m6 cerrado. Leído el diff, sin compilar ni pasar tests.

Repaso del 2026-12-27 (r900-repaso-r888, commits `96a4116f`..`d4e1d5df`): los cinco hallazgos están cerrados y el descarte por caja no cambia resultados. Queda un menor nuevo, m6, que cabe en la vía corta. Leído el diff, sin compilar ni pasar tests; el verde, el hash y las medidas son los de la ficha.

## Repaso de los arreglos
- **M3, cuerdas (`SectionResolver.cs`, `ChordsThatMayMeet`): mismo resultado.** `Crossing` solo da punto si las dos cuerdas, con sus extremos, se cortan de verdad (signos enteros exactos; las colineales y las de longitud cero dan `null`). Si se cortan, sus cajas comparten ese punto, y `Meets` cuenta los bordes. El redondeo a 1 mm viene después de decidir. El orden de los pares (i, j) es el de antes.
- **M3, nodos (`SectionEnds.cs`, `StreetAt`): mismo resultado.** Un pie a √2 mm o menos dista como mucho 1 mm en cada eje, y el margen es de 2. No contar el tramo siguiente es correcto: el nodo es su extremo, su pie está a distancia 0 y `JoinedEndAt` ya lo descartaba. Si alguna otra caja contiene el nodo, se hace la búsqueda completa de antes, con el mismo desempate.
- **M1:** la tabla fija cada cambio de motivos y su número, y el test compara la tabla entera. La he sumado: 97 cambios (86 y 11 construibles), y todos los totales por motivo coinciden con la ficha.
- **M2:** los 11 están identificados. `RoadPlanContacts` busca los contactos sin usar el evaluador, así que un plano construible con un solape lejos de un nodo hace fallar el test. Límite: si uno de los dos trazos está rechazado, basta con que alguno tenga `overlap`, `self_overlap`, `min_ring` o `junction_angle`, aunque sea por otro sitio. No es hallazgo: ese plano no se puede confirmar.
- **m4 y m5:** cada uno tiene su test, y m4 está anotado como decisión propia.
- La principal confirma que aprobó reescribir CA-H079-4.

### m6 · menor · las cajas del plano se calculan una vez por tramo · CERRADO (`d2f6b581`)
- `SampledPlan.Of` calcula ejes y cajas una sola vez en `ResolveInItsOrder` y todos los `SectionContext` las comparten; nadie las modifica. `Near` usa `AxisBox.Of` con las mismas cajas que el bucle anterior: sus llamadas nunca pasan un eje vacío, que es el único caso en que diferirían. Refactor en commit aparte, sin cambio de comportamiento.
- `SectionEnds.cs:44` (constructor de `SectionContext`): cada tramo calcula las cajas de todos los ejes, y `RoadPlanTopology.cs:74` crea un contexto por tramo. En el plano de CA-83 son 39 veces las mismas 39 cajas, unas 16 000 visitas a vértices en cada movimiento, cuando bastan unas 400. No cambia resultados, solo gasta parte de lo que M3 ahorra (sin medir).
- Arreglo: calcularlas una vez en `ResolveInItsOrder`, junto a `axes`, y pasarlas al constructor. De paso, `RoadPlanTopology.Near` puede usar `AxisBox.Of` en vez de repetir el bucle de mínimos y máximos. Toca `RoadPlanTopology.cs`, séptimo archivo de la 079: commit `refactor` aparte.

# Primera revisión (r897-previa-r888)
Texto original con el estado de cada hallazgo al día; los escenarios y arreglos de los cerrados están en `45aee0d0`.

## Filtro sin modelo
- `comprobar-premisas.ps1` y `comprobar-historia.ps1 -Rama` (2 historias): sin hallazgos. Árbol de r888 limpio; `git merge-tree` con `main`, sin conflictos.
- `comprobar-deuda.ps1 -Rama`: una EXACTA, TD-497 (evaluador y uniones demasiado largos), con destino: historia 090. El resto, CARPETA.
- No he compilado ni pasado tests (lo pide el encargo). Verde, fallo inicial, hash y medidas son los de la ficha. Lo que sigue sale de leer el código.

## Hallazgos

### M1 · medio · el test de CA-H079-4 acepta cualquier cambio de motivo · CERRADO (`96a4116f`)
- `RoadPlanFromTheToolTests.cs:190`: si un trazo ya estaba rechazado y sigue rechazado, cualquier motivo vale (`RejectedForSomethingElse`). Esos casos no se imprimen (el filtro solo escribe `NowBuildable`, `NowOverlaps` y `Other`) y la aserción final no los mira.
- El criterio pide los mismos motivos. La ficha lo marca `[x]` con 80 de 139 rechazados que no lo cumplen, y explica la causa («hay más nodos») sin desglose.

### M2 · medio · 5 de los 11 que pasan a construibles no están justificados · CERRADO (`96a4116f`)
- La ficha dice que los 5 de `overlap` son «casi todos» de una unión pegada a una curva: al menos uno queda sin explicar.
- `CuredByMoreNodes` (`:200`) admite también que desaparezcan `self_overlap` y `node_spacing`, que la ficha no menciona.

### M3 · medio · parte del coste nuevo del fantasma se puede quitar aquí · CERRADO (`506b6e83`)
- `SectionResolver.cs:128-145`: cada tramo compara todas sus cuerdas con las de todos los demás, sin descartar por caja. Con 39 tramos en vez de 1, la 076 estima de unas 18 000 a unas 50 000 comprobaciones.
- `SectionEnds.cs:218` (nuevo en esta rama): cada nodo de curva busca su pie en todos los tramos del plano, aunque solo valen los que estén a √2 mm.

### m4 · menor · un trazo cuyo final toca su propio principio ahora se une a él, y la ficha no lo dice · CERRADO (`96a4116f`)
- Antes era un solo tramo y no podía unirse a sí mismo. Partido, su último tramo ve al primero como «otro tramo» (`RoadPlanEndJoins.cs:40`) y hace una T. Solo lo menciona el comentario del test (`:136`, «an end on its own stroke»).
- La especificación (regla 11, «Unión de extremos») habla de «otro camino». Me parece lo razonable: es lo que ya pasa con dos trazos.

### m5 · menor · la excepción de los dos niveles no tiene test propio · CERRADO (`96a4116f`)
- `SectionEnds.cs`, `EndThatGoesOnFrom`: una pasarela que sigue recta a un camino no es nodo del plano. No hay ningún caso en `RoadPlanCurveNodeEndTests` ni he encontrado otro test que lo nombre.

## Lo que pedía mirar el encargo

### Desviación de CA-H079-4
- **Los 80 que cambian de motivo: probablemente correctos, sin demostrar.** Más nodos cambian de verdad los anillos, la separación y las uniones, y nada construible deja de serlo (165 de 165). El defecto está en el test y en el `[x]` (M1).
- **Los 11 que pasan a construibles:** los 6 de `min_ring` son correctos, es justo lo que pide CA-H079-10. Los 5 de `overlap` son verosímiles: la unión ya sigue por la curva (079b) y antes no cabía. Falta la prueba (M2).
- **Los 7 mm del eje muestreado** no son defecto: salen de repartir las cuerdas de otra forma, dentro de los 10 mm de `ArcSampling`. Comparar los arcos es la medida correcta.

### Coste del fantasma (p95 de 5,8 a 11-12 ms)
- **Se puede reducir en la rama, no llevarlo a los 2 ms de ADR-0016 D6.** Ya se incumplía antes. M3 ataca las comparaciones entre tramos que añade el partir; cuánto baja hay que medirlo.
- El resto es rehacer el plano entero en cada movimiento. Eso es la 056 (piezas incrementales; CA-H056-5b ya pide el descarte por caja) y después la 076, bloqueada por la 079 y la 056. Destino seguro.
- El ensamblado no empeora y la malla baja de 2,9 a 0,9 ms. La medida se hizo con otra sesión abierta: conviene repetirla en reposo.

### Las cuatro `[PREGUNTA]`
1. **El nodo del plano fija el sitio de su grupo:** de acuerdo. Es lo que exige CA-H079-7b (el nodo no se mueve) y está probado en todos los órdenes.
2. **Un trazo que empieza donde acaba otro y sigue recto es el mismo dibujo:** de acuerdo. La simulación no puede distinguirlos. La excepción de los niveles es correcta; le falta test (m5).
3. **Si el nodo cae sobre otra calle del plano, esa calle pasa por él:** de acuerdo. El margen de √2 mm es solo redondeo y lo protege `Cross_OverAnObliqueSectionOfThePlan_SharesOneStopOnIt`.
4. **El imán lee el trazo en curso ya redondeado:** de acuerdo. Así el anuncio coincide con lo que se confirma, y tiene dos tests a cada lado del ángulo límite.

Ninguna necesita parar la rama; la principal puede confirmarlas con el usuario.

## Comprobado y sin hallazgos
- **079c:** las filas dan lo mismo en cualquier orden y sentido. La fila cerrada termina, y se recorre una sola vez.
- **CA-H079-11:** los nodos a los que solo llegan trozos reutilizados no se construyen, así que no contarlos es coherente con `BuildRoadHandler`.
- **Tests anteriores cambiados:** cambian el número de tramos, no la forma ni las anclas. Los `Skip` de la 079 han desaparecido.
- **TDD:** cada cambio de comportamiento tiene su commit de test antes.

## Queda apuntado (no es hallazgo)
- CA-H079-9, la captura: la revisa el usuario.
- Coste restante del fantasma: 056 y 076. TD-497: 090.
