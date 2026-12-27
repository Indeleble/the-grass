# Historia 056b: El coste de las piezas de un arco

> **Épica**: herramientas-de-trazado · **Estado**: Lista (decisión del usuario, 2026-12-27: se separa de la 056); **2 ms en el arco junto a sí mismo no está comprobado**; CA-H056-7 se añadió después de la pasada de `qa-tester` (r792) · **Capa**: Núcleo (geometría de caminos, sin Godot) · **Tipo**: Lógica · **Estimación**: M (Opus)
> **Origen**: CA-H056-7 (previa r802 de la 068), separado de la [056](historia-056-calculo-incremental-de-las-piezas.md) tras su medida previa (r1014): el tiempo del arco está en bucles sobre todas las parejas, en clases fuera de los 5 archivos de la 056, y mover el extremo cambia todos los vértices, así que la caché por tramo no lo evita.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 («el fantasma sigue el cursor») · **ADR**: ADR-0016 D6 (aprobado)

## Criterios de aceptación
- [ ] CA-H056-7 (conserva su identificador): un arco es un solo tramo, así que la caché por tramo no lo ayuda cuando es el que se mueve. En el plano de `PiecesOfALongArc_AreMeasured` (semicírculo de 200 m de radio, ancho 4 m), y en otro con un arco que pasa junto a sí mismo (`CutVertex` recorre todas las parejas en cada corte), se mueve un extremo: 200 movimientos de calentamiento (decisión del usuario, 2026-12-27: con 5 se mide la compilación del programa) y 100 medidos, cada uno a una posición distinta; p95 ≤ 2 ms (ADR-0016 D6), o la historia para y lo dice con los números. El límite es una constante del test que cita ADR-0016 D6. Se mide en Release sin otra sesión compilando y se etiqueta `Slow` solo si tarda más de 10 s.

**Aviso: no está comprobado que 2 ms sean alcanzables en el arco junto a sí mismo.** En la medida previa tardaba p50 19,61 ms y p95 27,89 ms, unas diez veces el límite (con otra sesión compilando: cifras infladas). Lo primero es volver a medirlo en reposo.

## Archivos
Producción: **3** (contados contra `main` `2016fca58`, por lectura del código).
1. `src/Simulation/Roads/AxisSelfOverlap.cs` (`CutVertex`, `:43`: todas las parejas de vértice y cuerda en cada corte; 1,05 ms en el semicírculo y 7,30 ms por pasada en el arco junto a sí mismo).
2. `src/Simulation/Roads/SectionResolver.cs` (`SelfCrossings`, `:187`: todas las parejas de cuerdas; la topología del trazo mide 0,53 y 7,12 ms).
3. `src/Simulation/Geometry/JunctionOverlap.cs` (`AreClear`, `:106`: todas las parejas de aristas; `StripRings.Simple` mide 0,30 y 1,31 ms. Lo usa también `StrokeBand.cs`, que no cambia).

La atribución de 2 y 3 a esos métodos es por lectura, no medida método a método. Con margen hasta 5: `src/Simulation/Roads/StripParts.cs` (`:70`, si hay que reutilizar la pasada de `CutVertex` entre cortes) y un archivo nuevo si las cajas de grupos de cuerdas se comparten entre los tres. Si hace falta un sexto, la historia para.

Camino previsto: descartar parejas lejanas por cajas de grupos de cuerdas, **con el mismo resultado exacto** que hoy (los tests existentes siguen en verde).

## Dependencias
No depende de la 056: la caché y esta aceleración son independientes y puede ir antes o después. No comparte archivos de producción con ella; los tests de coste (`RoadPlanPiecesCostTests.cs`) pueden coincidir.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Cambia `src/Simulation`: hash con río una vez al final.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
