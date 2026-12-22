# Historia 080: Borrar una curva de nodo único borra la curva entera y deja sus rectos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (escrita por r588 el 2026-12-22 a partir de P5; **bloqueada**: la especificación aprobada no recoge P5; pendiente de P7 y P8, de `qa-tester` por ser núcleo y de /story-readiness)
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
Un comando nuevo, nombre provisional `DeleteCurveCommand(RoadNodeId nodo)`, sobre un **nodo de curva de nodo único**: un nodo de dos ramas en el que cada tramo acaba en un arco y los dos arcos son las dos mitades de la misma curva (mismo centro y radio dentro de la cota de CA-H077-2b; se decide en enteros). Al aplicarlo:
1. De cada uno de los dos tramos se quita su media curva; queda el resto del tramo con sus primitivas tal cual (sin recalcular flechas) y un nodo nuevo donde empezaba el arco.
2. El nodo de la curva desaparece.
3. Si a un tramo no le queda nada (era solo media curva, entre dos nodos de curva seguidos), el tramo desaparece.
4. Lo construido se desmonta y lo que está en obra se cancela con su orden, igual que en `RoadEliminations.End`.
El formato del guardado no cambia: son tramos y nodos como los demás.

## Criterios de aceptación
- [ ] CA-H080-1: con el plano de 30° de CA-H078-1 construido (3 nodos, 2 tramos), `DeleteCurve` sobre el nodo central deja 4 nodos y 2 tramos, los dos rectos, con los mismos puntos y primitivas que los rectos de antes; ningún tramo conserva una primitiva de arco de esa curva. Test antes que la implementación (aserción que falla: el comando no existe en el registro y la red no cambia).
- [ ] CA-H080-2 (lo que no es una curva de nodo único): sobre un nodo de curva de dos nodos, un nodo de frontera entre dos curvas, un nodo de clic o una unión de 3 ramas o más, se rechaza con `no_such_target` y la red no cambia.
- [ ] CA-H080-3 (no editable): si alguno de los dos tramos no se puede terminar (`RoadEliminations.CanEnd`), se rechaza con `not_editable` y no cambia nada: los dos o ninguno.
- [ ] CA-H080-4 (tramo que se queda vacío): dos curvas de nodo único seguidas con sus puntos medios a `s` o más (CA-H077-4, último caso): borrar una deja el recto intermedio unido a media curva de la otra; borrar después la otra deja solo el recto. Si no hay recto entre ellas, el tramo intermedio desaparece.
- [ ] CA-H080-5 (los extremos que quedan) `[PREGUNTA P7: aplicada la recomendada — borrar nunca se rechaza por distancia]`: los dos nodos nuevos quedan a menos de `separacion_nodos_min_m` uno de otro (la cuerda de la curva, p. ej. 1,04 m con 20°). La red lo admite como admite hoy los nodos que deja un borrado, y un trazo nuevo desde uno de ellos sigue las reglas de siempre (regla 11, uniones especiales). El test fija que no hay rechazo ni excepción y que la red se guarda y se carga igual.
- [ ] CA-H080-6 (determinismo): mismo hash de la red en dos ejecuciones y tras guardar y cargar; el comando pasa por su códec con ida y vuelta exacta.
- [ ] CA-H080-7 (piezas): tras borrar, las piezas de los dos rectos acaban en corte recto y la partición cumple D4 (suma de áreas, sin aristas interiores sueltas).

## Archivos
Producción: 4 estimados, contados contra `main` `ca494cb0`; **recontar al empezar** (falta localizar dónde se registran el manejador y el códec).
- src/Simulation/Roads/EditRoadCommands.cs (el comando)
- src/Simulation/Roads/EditRoadCodecs.cs (su códec)
- src/Simulation/Roads/EditRoadHandlers.cs (`DeleteCurveHandler`: validar y aplicar)
- src/Simulation/Roads/RoadNetwork.cs o el archivo que ya recorta tramos al dividir (quitar primitivas del extremo de un tramo; por confirmar)
Tests: `tests/Simulation.Tests/Roads/DeleteCurveTests.cs` (nuevo).

## Fuera de alcance
- Quién manda el comando: la herramienta Editar (regla 15) no está hecha. Qué gesto borra la curva (Supr con el nodo de la curva seleccionado, o con el arco bajo el cursor) y qué hace «borrar segmento» sobre un tramo que lleva media curva `[PREGUNTA P8: sin recomendada aplicada — es de la herramienta Editar y de la especificación; esta historia solo deja el comando]`.
- Borrar una curva entera que quedó fundida en el tramo de un recto por un nodo de clic cercano (077, regla 3c): no tiene nodo propio; se borra con su tramo.
- Rehacer el quiebro o unir los rectos tras borrar.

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
