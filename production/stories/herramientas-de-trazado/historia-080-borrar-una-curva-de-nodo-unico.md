# Historia 080: Borrar una curva de nodo único borra la curva entera y deja sus rectos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (escrita por r588 el 2026-12-22 a partir de P5; **bloqueada**: la especificación aprobada no recoge P5 ni P8; P7 y P8 decididas por el usuario el 2026-12-22; M3, M4 y m4 de la previa r589 aplicados; quedan P9 y P10; pendiente de `qa-tester` por ser núcleo y de /story-readiness)
> **Capa**: Núcleo (`Simulation.Roads`, sin Godot)
> **Tipo**: Lógica
> **Estimación**: M (Opus)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: P5, decisión del usuario del 2026-12-22 (la previa r589 señaló que nadie lo había decidido): «borrar una curva de nodo único borra la curva entera (las dos mitades); los rectos de antes y después se quedan». Una curva de cuerda menor que `separacion_nodos_min_m` tiene un solo nodo, en su punto medio (077, regla 2), y cada mitad del arco está en el mismo tramo que el recto de su lado. Hoy solo existe `DeleteSegmentCommand` (`src/Simulation/Roads/EditRoadHandlers.cs:310`), que quita un tramo entero: se llevaría un recto y media curva y dejaría la otra media. Las curvas de dos nodos no necesitan esta historia: su arco es un tramo propio y se borra con `DeleteSegment` (CA-H078-8).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 11 (`especificacion.md:249`) y 15 (borrar segmento, `:286`; borrar nodo, `:284`). **No recoge P5**: el informe de r588 propone el texto; sin ese cambio aplicado en modo admin la historia no se empieza.
**Requisitos**: TR-cam-008, TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 («D3, nodos de curva»), D2 (enteros) y D4 (partición); el estado solo cambia por comandos.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Diseño (propuesta)
Un comando nuevo, nombre provisional `DeleteCurveCommand(RoadNodeId nodo)`, sobre un **nodo de curva de nodo único**.

**Qué es una curva de nodo único (previa r589, M4; todo en enteros).** Sea N el nodo, P0 el punto donde empieza la primitiva que llega a N por un tramo y P1 el punto donde acaba la que sale de N por el otro. N es una curva de nodo único si se cumple todo esto:
1. N tiene exactamente dos tramos vivos (dos ramas).
2. La primitiva que toca N es un arco en los dos tramos, y los dos giran hacia el mismo lado al recorrer P0 → N → P1.
3. La cuerda P0-P1 cumple `c² < s²` (`s = separacion_nodos_min_m`): es la condición con la que la 077 pone un solo nodo.
4. **Las dos mitades salen de partir un solo arco.** Se arma el arco de P0 a P1 cuya flecha es la distancia de N a la recta P0-P1 (redondeada como en la 077), se parte con la misma función de la 077 (punto medio y flecha de cada mitad, `ArcSampling`) y se exige que el punto medio sea N con un error de 1 mm como mucho en cada eje y que las dos flechas sean las guardadas con un error de 1 mm como mucho. El milímetro es la unidad de la rejilla (el redondeo de `GeoRound`), no un valor de diseño. El arco armado cumple `ArcRadius.IsAtLeast` con el radio mínimo.
No se comparan centros ni radios, y no se usa la cota de CA-H077-2b (es un desvío de tangente, no vale para esto).

**Después de `MoveNode`** `[PREGUNTA P9: aplicada la recomendada]`: mover N conserva las flechas y cambia los puntos (P4), así que la condición 4 deja de cumplirse en cuanto N se aparta más de 1 mm del punto medio. Recomendada aplicada: ese nodo **ya no es una curva de nodo único**; `DeleteCurve` se rechaza con `no_such_target` y la red no cambia. Lo que queda son dos tramos normales que se borran con `DeleteSegment` (cada uno con su recto). Alternativa no aplicada: aceptar cualquier nodo de dos ramas entre dos arcos que giran al mismo lado; serviría mejor a P8 («apuntar a una curva marca la curva completa») con las curvas ya movidas, pero trataría como una sola curva un nodo de frontera entre dos curvas distintas que se tocan y giran al mismo lado (contra P2).

**Orden de validación.** Primero se comprueba que el nodo es una curva de nodo único (condiciones 1 a 4); si no lo es, `no_such_target`. Solo después se mira el estado de los dos tramos; si alguno no se puede editar, `not_editable`. Un nodo que no es curva con tramos en obra da, por tanto, `no_such_target`, no `not_editable`.

**Qué se puede borrar (previa r589, M3; sigue D78, como `SplitSectionHandler.Validate`, `EditRoadHandlers.cs:243-250`).** Quitar media curva y dejar el recto es partir el tramo, y una orden de obra no se parte en dos. Los **dos** tramos de N tienen que estar `Built` o `Cut` y ninguno puede ser pasarela. Si alguno está en plano, en obra, `BeingReplaced` o `Dismantling`, se rechaza con `not_editable` y no cambia nada: los dos o ninguno. Una curva recién confirmada no se borra así hasta que termine su obra (antes se cancela su orden, como hoy). No se usa `RoadEliminations.CanEnd` ni `End` sobre el tramo entero: `End` cancelaría el recto con la curva.

**Al aplicarlo:**
1. Cada tramo se parte con `RoadNetwork.Split` (`RoadNetwork.cs:230`) en el punto donde empieza su media curva (P0 o P1), en dos partes: el resto y la media curva. Cada parte lleva **las primitivas del tramo tal cual**, sin recalcular flechas ni pasar a cuerdas. En P0 y en P1 nace un nodo, con la cota del perfil del tramo en ese punto (la misma cuenta que `SplitSectionHandler.HeightAt`).
2. `Split` deja las dos partes en el estado del tramo. El resto **se queda en ese estado** (`Built` sigue `Built`, `Cut` sigue `Cut`); la parte de la media curva pasa a `Dismantled`, como hace `RoadEliminations.End` con lo construido.
3. Si un tramo es solo media curva (empieza en P0 o acaba en P1 con una sola primitiva), no se parte: pasa entero a `Dismantled` y no nace nodo.
4. N queda sin tramos vivos, como cualquier nodo tras `DeleteSegment` (la red no quita nodos).
**No se reutiliza `SplitSectionHandler`**: su `PartOf` (`:280-286`) cambia las primitivas por las cuerdas del eje (CA-1 pide las mismas primitivas) y su `CanCutAt` (`:296-305`) exige que las dos partes midan `s` o más, y una media curva siempre mide menos. El formato del guardado no cambia: son tramos y nodos como los demás.

## Criterios de aceptación
- [ ] CA-H080-1: con el plano de 30° de CA-H078-1 construido (3 nodos, 2 tramos `Built`), `DeleteCurve` sobre el nodo central deja 2 tramos vivos, los dos rectos, cada uno entre su extremo de antes y un nodo nuevo donde empezaba la curva (4 nodos con tramos vivos), con los mismos puntos y primitivas que los rectos de antes y la cota del perfil anterior en los nodos nuevos; las dos medias curvas quedan `Dismantled` y ningún tramo vivo conserva una primitiva de arco de esa curva. Test antes que la implementación (aserción que falla: el comando no existe en el registro y la red no cambia).
- [ ] CA-H080-2 (lo que no es una curva de nodo único): sobre un nodo de curva de dos nodos (un lado es recta), un nodo de frontera entre dos curvas de radio distinto que se tocan, un nodo de clic o una unión de 3 ramas o más, se rechaza con `no_such_target` y la red no cambia. Los nodos centrales de los vectores de 30° y 20° de CA-H077-9 sí se aceptan (el test anota el error del punto medio y de las flechas de cada uno).
- [ ] CA-H080-2b (después de `MoveNode`, P9; frontera de la condición 4). **`MoveNode` no mueve el nodo: crea uno nuevo y tramos nuevos con su propia orden de obra (`EditRoadHandlers.cs:78-87`).** El test manda `DeleteCurve` sobre el **nodo nuevo** y, antes de borrar, termina la obra de los dos tramos nuevos (si no, daría `not_editable` y no probaría la condición 4; con el orden de validación del Diseño, un nodo que no es curva da `no_such_target` aun con obra sin terminar, pero el caso de aceptación del milímetro exige tramos `Built`). Con una curva de nodo único de cuerda horizontal y longitud par (su punto medio cae exacto en la rejilla), mover N 1 mm a lo largo de la cuerda y mandar `DeleteCurve`: se acepta; moverlo 2 mm: `no_such_target` y la red no cambia. Mover N lo más lejos que `MoveNode` admita sin bajar del radio mínimo (CA-H078-8; el test anota la distancia): `no_such_target`, nunca una excepción, y los dos tramos se siguen pudiendo borrar con `DeleteSegment`.
- [ ] CA-H080-3 (obra sin terminar, D78): con la curva de 30° recién confirmada (sus dos tramos con la obra sin terminar), `DeleteCurve` se rechaza con `not_editable` y la red, las órdenes y el hash no cambian; los dos rectos siguen ahí. Lo mismo con uno solo de los dos tramos en obra, con uno `BeingReplaced`, con uno `Dismantling` y con un plano de tipo pasarela. Con un tramo `Built` y el otro `Cut` se acepta.
- [ ] CA-H080-3b (el estado de lo que se queda): tras borrar una curva con un tramo `Built` y el otro `Cut`, el recto del primero está `Built` y el del segundo `Cut`; las dos medias curvas están `Dismantled`; no se ha creado ni cancelado ninguna orden de obra.
- [ ] CA-H080-4 (dos curvas de nodo único seguidas; previa r589, m4). Punto de partida: nodos E0, N1, N2, E3 y tres tramos, T1 = recto + media curva 1, T2 = media curva 1 + recto intermedio R + media curva 2, T3 = media curva 2 + recto (CA-H077-4, último caso: N1 y N2 a `s` o más). El tramo T2 lleva media curva **de cada curva**. Nombres: A1 y B1 son el inicio y el fin de la curva 1; A2 y B2, los de la curva 2.
  - **Con recto R.** Borrar la curva 1 (en N1): tramos vivos E0-A1 (recto), B1-N2 (R + media curva 2) y N2-E3; nodos nuevos A1 y B1. Borrar después la curva 2 (en N2): tramos vivos E0-A1, B1-A2 (solo R) y B2-E3; nodos nuevos A2 y B2. En total tres rectos y seis nodos con tramos vivos.
  - **Sin recto (los arcos se tocan en Q = B1 = A2).** Borrar la curva 1: tramos vivos E0-A1, Q-N2 (solo la media curva 2: el tramo **no** se queda vacío con el primer borrado) y N2-E3; nace un nodo en Q, que queda como extremo libre. Borrar después la curva 2: el tramo Q-N2 es solo media curva y pasa entero a `Dismantled` (paso 3); quedan vivos E0-A1 y B2-E3, y Q y N2 sin tramos vivos.
  - En los dos casos, borrar en el orden contrario (primero la 2) da la misma red final: mismos puntos de nodo y mismos tramos vivos.
  - Tras el primer borrado, el nodo de la otra curva sigue cumpliendo la definición (sus dos mitades no se han tocado) y el segundo `DeleteCurve` se acepta.
- [ ] CA-H080-5 (los extremos que quedan; P7, confirmada por el usuario el 2026-12-22: borrar nunca se rechaza por distancia): los dos nodos nuevos quedan a menos de `separacion_nodos_min_m` uno de otro (la cuerda de la curva, p. ej. 1,04 m con 20°). La red lo admite como admite hoy los nodos que deja un borrado, y un trazo nuevo desde uno de ellos sigue las reglas de siempre (regla 11, uniones especiales). El test fija que no hay rechazo ni excepción y que la red se guarda y se carga igual. **Lo que verá el usuario**: esos dos extremos, a ≈ 1 m, **no se pueden volver a unir con un tramo directo**, porque la herramienta impide dos clics a menos de `s` (`ToolPlan.cs:24-27`); para volver a unir los rectos hay que redibujar desde más atrás. Se anota como consecuencia aceptada, no como defecto.
- [ ] CA-H080-6 (determinismo): mismo hash de la red en dos ejecuciones y tras guardar y cargar; el comando pasa por su códec con ida y vuelta exacta.
- [ ] CA-H080-7 (piezas): tras borrar, las piezas de los dos rectos acaban en corte recto y la partición cumple D4 (suma de áreas, sin aristas interiores sueltas).

## Archivos
Producción: 4 estimados, contados contra `main` `ca494cb0`; **recontar al empezar** (falta localizar dónde se registran el manejador y el códec).
- src/Simulation/Roads/EditRoadCommands.cs (el comando)
- src/Simulation/Roads/EditRoadCodecs.cs (su códec)
- src/Simulation/Roads/EditRoadHandlers.cs (`DeleteCurveHandler`: la definición de curva de nodo único, validar y aplicar; la cuenta de la cota del nodo nuevo se comparte con `SplitSectionHandler`, mismo archivo)
- src/Simulation/Roads/RoadNetwork.cs (`Split`, `:230`: partir un tramo en partes que conservan sus primitivas y dejar una de ellas `Dismantled` en la misma operación, todo o nada. Hoy `Split` ya admite los trazos que se le den y deja las partes en el estado del tramo; al empezar se confirma si basta con llamarlo o hay que ampliarlo)
La 077 ya deja el punto medio y las flechas de mitad como función con nombre en `ArcSampling.cs`: aquí solo se llama.
Tests: `tests/Simulation.Tests/Roads/DeleteCurveTests.cs` (nuevo).

## Fuera de alcance
- Quién manda el comando: la herramienta Editar (regla 15) no está hecha. **P8 (decisión del usuario, 2026-12-22)**: en Editar, «borrar» apuntando a una curva marca la **curva completa** y un clic la quita; apuntando a un recto borra **solo el recto**. Esta historia deja el comando de la primera mitad para la curva de nodo único (la de dos nodos ya se borra con `DeleteSegment` sobre su tramo). La especificación aprobada (regla 15, «borrar el segmento seleccionado») no lo dice: va en la propuesta de texto del informe de r588.
- **Lo que P8 pide y ningún comando da todavía** `[PREGUNTA P10: sin aplicar — es alcance nuevo y lo decide la principal con el usuario]`: (a) «solo el recto» sobre un tramo que lleva un recto y media curva (o una curva entera fundida) no es `DeleteSegment`, que se llevaría también la curva: hace falta quitar las primitivas rectas de un tramo y dejar las de arco; (b) «la curva completa» sobre una curva sin nodo propio (fundida en un tramo por 3c o 3d de la 077, o movida, P9). Recomendada: una historia posterior de la herramienta Editar, que reutilice la partición con primitivas intactas de esta (`RoadNetwork.Split`); no se amplía la 080.
- Borrar una curva entera que quedó fundida en el tramo de un recto por un nodo de clic cercano (077, regla 3c) o junto a otra curva (regla 3d, P6b): no tiene nodo propio; hoy se borra con su tramo (ver P10).
- Rehacer el quiebro o unir los rectos tras borrar.
- **TD-495 (triaje r722), a decidir antes de pasar a `Lista`**: un tramo partido por un cruce posterior, o construido a trozos, guarda cuerdas y no arcos (`BuildRoadHandler.cs:79-92` y `:147-162`): esta historia no lo reconocerá como curva. Si el usuario quiere que se pueda borrar, va en una historia previa que parta conservando las primitivas (`BuildRoadHandler.cs`), no en esta. `[PREGUNTA: aplicada la recomendada: historia previa]`

## Qué cambia en el hash, la huella, los vectores y el soak
- **Hash de la partida y soak**: nada si nadie manda el comando; SimCli no construye caminos. Punto del día 1 12:00 (`b8dd4e089ab7259d`); si el registro del comando entra en la raíz de composición, soak corto de 10 días con el resto de la tanda.
- **Guardado**: sin secciones nuevas. El registro de comandos gana un identificador (`delete_curve`, provisional; glosario de identificadores, lo añade la principal).

## Dependencias
- Depende de: 077, 078 y 079 integradas, y del cambio de la especificación (P5).
- Desbloquea: el borrado de curvas de la herramienta Editar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: sin herramienta que lo mande.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
