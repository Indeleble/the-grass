# Historia 056b: El coste de las piezas de un arco

> **Épica**: herramientas-de-trazado · **Estado**: Lista (decisión del usuario, 2026-12-27: se separa de la 056); **2 ms en el arco junto a sí mismo no está comprobado**; CA-H056-7 (7a, 7b y 7c) se añadió o reescribió después de la pasada de `qa-tester` (r792) · **Capa**: Núcleo (geometría de caminos, sin Godot) · **Tipo**: Lógica · **Estimación**: M (Opus)
> **Origen**: CA-H056-7 (previa r802 de la 068), separado de la [056](historia-056-calculo-incremental-de-las-piezas.md) tras su medida previa (r1014): el tiempo del arco está en bucles sobre todas las parejas, en clases fuera de los 5 archivos de la 056, y mover el extremo cambia todos los vértices, así que la caché por tramo no lo evita.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 («el fantasma sigue el cursor») · **ADR**: ADR-0016 D6 (aprobado)

## Criterios de aceptación
Un arco es un solo tramo, así que la caché por tramo no lo ayuda cuando es el que se mueve. CA-H056-7 (conserva su identificador) se comprueba por plano, en 7a y 7b, que se cierran por separado: si la espiral de 7b no llega a 2 ms, 7a se puede cerrar.

**Medida común de 7a y 7b:** se mueve el último punto del trazo, con la misma flecha; 200 movimientos de calentamiento (decisión del usuario, 2026-12-27: con 5 se mide la compilación del programa) y 100 medidos, cada uno a una posición distinta; p95 ≤ 2 ms (ADR-0016 D6), o la historia para y lo dice con los números. El límite es una constante del test que cita ADR-0016 D6. Los tests llevan siempre `[Trait("Category", "Slow")]`, se miden en Release, en una colección con `DisableParallelization = true` (como `ScaleSoakTests`) y sin otra sesión compilando.

Coordenadas en metros; flecha con el signo de `Primitive`; ancho 4 m.
- [ ] CA-H056-7a (semicírculo, el de `PiecesOfALongArc_AreMeasured`): `(100; 300) → (500; 300)`, flecha +200 m. El extremo se aleja: x = 500 + 0,02·i m (i = 1…300). No se acerca: la flecha no puede pasar de media cuerda (`ArcSampling.FitsItsChord`) y `ChordCount` lanza una excepción.
- [ ] CA-H056-7b (espiral, pasa junto a sí misma): un solo trazo `(100; 300) → (500; 300) → (494; 300) → (106; 300)`, flechas +200 m, +3 m y −194 m (una vuelta atrás de 3 m de radio y un arco que corre a 6 m por dentro del primero). El extremo se mueve hacia x menores: x = 106 − 0,005·i m (i = 1…300), que acaba en 104,5, a 4,5 m del arranque. `[PREGUNTA: aplicada la recomendada: este plano sustituye al de 545 vértices de la medida previa, que no quedó descrito y cuyo test se borró]` Sin compilar: al escribir el test se comprueba que el plano da piezas en las 300 posiciones y se anota su número de vértices (esperado, unos 530).
- [ ] CA-H056-7c (mismo resultado): en ejes y contornos generados con semilla fija, con casos separados, que se cruzan, que se tocan en un vértice y a distancia exactamente igual al ancho, `AxisSelfOverlap.CutVertex`, `SectionResolver.SelfCrossings` y `JunctionOverlap.AreClear` dan lo mismo que el recorrido de todas las parejas, que se conserva en el test (si hace falta, el método se expone como `internal`). `CutVertex` sigue además de acuerdo con `AxisSelfOverlap.Find`, que usa el evaluador (`RoadPlanEvaluator.cs:339`). Nace en verde con el código de hoy.

**Fallo inicial** (lo rellena `/dev-story`): la aserción del p95 de 7a y 7b con el código de hoy. Si 7a ya cumple en reposo, se anota y el fallo inicial es el de 7b.

**Aviso: no está comprobado que 2 ms sean alcanzables en la espiral.** El arco junto a sí mismo de la medida previa (545 vértices) tardaba p50 19,61 ms y p95 27,89 ms, unas diez veces el límite (con otra sesión compilando: cifras infladas); esas cifras no son del plano de 7b. Lo primero es medir 7a y 7b en reposo.

## Archivos
Producción: **3** (contados contra `main` `2016fca58`, por lectura del código).
1. `src/Simulation/Roads/AxisSelfOverlap.cs` (`CutVertex`, `:43`: todas las parejas de vértice y cuerda en cada corte; 1,05 ms en el semicírculo y 7,30 ms por pasada en el arco junto a sí mismo).
2. `src/Simulation/Roads/SectionResolver.cs` (`SelfCrossings`, `:187`: todas las parejas de cuerdas; la topología del trazo mide 0,53 y 7,12 ms).
3. `src/Simulation/Geometry/JunctionOverlap.cs` (`AreClear`, `:106`: todas las parejas de aristas; `StripRings.Simple` mide 0,30 y 1,31 ms. Lo usa también `StrokeBand.cs`, que no cambia).

La atribución de 2 y 3 a esos métodos es por lectura, no medida método a método. Con margen hasta 5: `src/Simulation/Roads/StripParts.cs` (`:70`, si hay que reutilizar la pasada de `CutVertex` entre cortes) y un archivo nuevo si las cajas de grupos de cuerdas se comparten entre los tres. Si hace falta un sexto, la historia para.

Camino previsto: descartar parejas lejanas por cajas de grupos de cuerdas, **con el mismo resultado exacto** que hoy (los tests existentes siguen en verde).

## Dependencias
No depende de la 056: la caché y esta aceleración son independientes y puede ir antes o después. No comparte archivos de producción con ella; los tests de coste (`RoadPlanPiecesCostTests.cs`) pueden coincidir.

Orden con lo que comparte archivos:
- **Antes que [geometría compartida 030](../geometria-compartida/historia-030-medir-el-coste-de-las-uniones.md)** (mide `IsPartition`, que llama a `AreClear`, en `JunctionOverlap.cs`; TD-244): así la 030 mide el código que queda y no pide por segunda vez el mismo arreglo, por la misma razón por la que espera a la 028 y la 029.
- **Antes que la [075](historia-075-reutilizar-la-parte-del-trazo-que-va-junto-a-un-camino.md)**, en serie (comparten `SectionResolver.cs`): la 075 está Bloqueada y recuenta sus archivos con la 056b integrada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Cambia `src/Simulation`: hash con río una vez al final.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
