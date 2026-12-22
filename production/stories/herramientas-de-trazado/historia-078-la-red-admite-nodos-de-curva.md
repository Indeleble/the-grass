# Historia 078: La red, las piezas y la edición admiten nodos de curva (tests de cruce)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (diseñada por r588; pendiente de P4 del informe, de `qa-tester` por ser núcleo y de /story-readiness)
> **Capa**: Núcleo (`Simulation.Roads`, sin Godot)
> **Tipo**: Integración (tests de cruce; arreglos solo si un test falla)
> **Estimación**: M (Opus)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: C1 del informe de impacto del 2026-12-21, puntos 1, 6 y 9 de su revisión técnica. Un nodo de curva es un nodo de **dos ramas tangentes** entre dos tramos del mismo plano. El formato del comando no cambia: el plano trae un `RoadPlanSection` por tramo y `BuildRoadHandler` ya crea un nodo en cada extremo de tramo (`BuildRoadHandler.cs:60-71`, `AddNodes`); dos tramos que acaban en el mismo punto comparten nodo por `RoadStop.Identity` (`RoadPlanTopology.cs:30`). Lo que no está probado es qué hacen con ese nodo las piezas, el evaluador, la cota y la edición. Leído en el código (sin ejecutar, r588):
- `CompoundJunction` no fusiona nodos de menos de 3 ramas (`CompoundJunction.cs:161-162`) y `TerrainFollowingProfile.cs:404` no les pone plataforma: coincide con «no forman plataforma ni unión compuesta».
- `PiecePartition.AddJunction` (`RoadPlanPieces.cs:240`) sí les da una pieza `Bend` con `JunctionBuilder.Build`. Con dos ramas tangentes no se sabe qué sale: si `Build` devuelve nulo, las dos tiras acaban en corte recto, cada una según su última cuerda (`Beside`, `RoadPlanPieces.cs:485`), y entre un arco y una recta esos cortes no coinciden: **costura** (borde interior en la partición).
- `SectionResolver.PlanCrossingsWith` (`SectionResolver.cs:135`) compara cada tramo con todos los demás: dos tramos vecinos comparten su extremo, que se descarta por `at != _axis[0]`; falta probar que el redondeo de un arco no da un cruce falso a 1 mm del nodo.
- `MoveNodeHandler` (`EditRoadHandlers.cs:117-126`) mueve el punto y conserva las flechas de las primitivas.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 (`especificacion.md:249`); `pruebas.md` CU-05, CU-11 (fila «son nodos de 2 ramas: no forman plataforma ni unión compuesta»), CU-19 (orden y persistencia), I5, I7.
**Requisitos**: TR-cam-008, TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 («D3, nodos de curva» y «Guardado y hash»), D4 (partición sin huecos ni solapes), criterios 1 y 3; ADR-0014 (aprobado) línea 157 (nodos de tablero de una pasarela ordenados por id de tramo).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
Los planos de los tests se arman con `StrokeNodes.Split` (077) sobre los trazos de CU-05 y CU-11; ningún criterio depende de la herramienta.
- [ ] CA-H078-1 (construir): `BuildRoad` con el plano partido de un quiebro de 90° crea 4 nodos y 3 tramos (recta, arco, recta), el arco guardado como arco (su `Stroke` original, no cuerdas); con el de 30°, 3 nodos y 2 tramos. La evaluación es Construible sin `node_spacing`, `min_radius`, `junction_angle`, `overlap` ni `min_ring`.
- [ ] CA-H078-2 (partición sin costura, ADR-0016 criterio 2): en esos planos y en el lazo de CU-11, las piezas cumplen suma de áreas = área del contorno y cada arista interior usada dos veces en sentidos opuestos; **ninguna arista del borde cruza la banda en un nodo de curva**. Ninguna pieza es `Junction` en un nodo de curva y `PlatformsOf` no da plataforma. La superficie cubierta difiere de la del plano sin partir en menos de `tolerancia_geometrica_m` × perímetro.
- [ ] CA-H078-3 (sin cruces falsos): 400 planos con semilla fija (los de CA-H077-8, partidos): ningún nodo `NewNode` aparece a menos de `s` de un nodo de curva sin ser él, y el número de nodos construidos es el de `Split` más los cruces reales.
- [ ] CA-H078-4 (CU-11): el lazo de 20 × 20 m da el nodo X y, en cada curva, sus nodos de 2 ramas; la X no se fusiona con ellos aunque estén a menos de `union_distancia_min_m`.
- [ ] CA-H078-5 (unirse a un nodo de curva): un trazo nuevo que acaba en un nodo de curva construido lo convierte en unión de 3 ramas con su plataforma; la rama en arco sale por su tangente (070) y el ángulo se mide contra ella.
- [ ] CA-H078-6 (determinismo, ADR-0016 criterio 3): mismo hash I7 y mismo hash de la red en dos construcciones, en «reconstruido = incremental» con nodos de curva, y tras guardar y cargar (CU-19). **Vector dorado**: el hash I7 de las piezas y el hash de la red de los cuatro planos de CA-H077-9 ya construidos, anotados en el test.
- [ ] CA-H078-7 (guardados anteriores): una red con un tramo de varias primitivas (recta, arco, recta en un solo tramo, como se construye hoy) se carga, da las mismas piezas y el mismo hash que antes de esta historia (valor anotado antes de tocar nada) y admite uniones nuevas.
- [ ] CA-H078-8 (borrar y mover): borrar el tramo del arco deja las dos rectas con sus nodos sueltos y la red válida. `MoveNode` sobre un nodo de curva se evalúa como cualquier nodo: las primitivas conservan su flecha, y si el arco baja del radio mínimo es No construible con `min_radius`; nunca una excepción. `[PREGUNTA P4: aplicada la recomendada — la curva no se vuelve a redondear al mover su nodo; eso sería de la herramienta Editar]`
- [ ] CA-H078-9 (pasarela, ADR-0014:157): test de guarda: un plano de tipo pasarela con un tramo partido en un nodo de curva conserva el orden de sus nodos de tablero por id de tramo y el mismo hash de rutas en dos construcciones. (La herramienta no puede producirlo hoy: `RoadPlanAssembler` solo manda el tipo 0.)
- [ ] CA-H078-10 (cota): el perfil de dos tramos unidos en un nodo de curva es continuo en el nodo y el límite de pendiente se cumple a los dos lados (ADR-0014:123: la partición no lo relaja ni lo endurece respecto al tramo único, ± la unidad de altura).

## Archivos
Producción: **0 previstos**. Si un criterio falla, el arreglo va aquí, con su test ya escrito, hasta 4 archivos; candidatos por criterio:
- src/Simulation/Roads/RoadPlanPieces.cs (CA-2: corte compartido en el nodo de dos ramas tangentes)
- src/Simulation/Geometry/JunctionBuilder.cs (CA-2: si `Build` no dibuja dos ramas tangentes)
- src/Simulation/Roads/SectionResolver.cs (CA-3: cruce falso junto al extremo compartido)
- src/Simulation/Roads/EditRoadHandlers.cs (CA-8)
Si hacen falta más de 4, o `AxisBranch.cs`/`CompoundJunction.cs`, se para y se parte (CA-2 es el candidato a historia propia).
Tests: `tests/Simulation.Tests/Roads/CurveNodeCrossTests.cs` (nuevo; los de 400 planos, `[Trait("Category", "Slow")]` si pasan de 10 s).

## Fuera de alcance
Que la herramienta mande los tramos (079); el dibujo de la esquina interior (pregunta 19); recalcular la curva al mover su nodo (P4); la Acequia.

## Qué cambia en el hash, la huella, los vectores y el soak
- **Hash de la partida**: no cambia para lo ya construido ni para la partida del soak (SimCli no construye caminos: sin referencias a caminos en `tools/SimCli`). Si CA-2 obliga a tocar `RoadPlanPieces` o `JunctionBuilder`, el hash I7 de las piezas de redes **con nodos de dos ramas** puede cambiar: CA-7 fija que el de los tramos de varias primitivas no cambia, y la ficha anota qué vectores existentes se regeneran.
- **Huella de `BuildRoad`/`MoveNode`**: el formato no cambia. La huella es la de la evaluación, que tiene una parte por tramo: un plano partido tiene otra huella que el mismo trazo sin partir. No hay nada que migrar (la huella no se guarda entre sesiones).
- **Vectores dorados nuevos**: CA-6.
- **Soak**: punto del día 1 12:00 (`b8dd4e089ab7259d`) si no se toca producción; si se toca, soak corto de 10 días con el resto de la tanda (el resultado esperado es el mismo: la partida no tiene caminos).

## Dependencias
- Depende de: 077. No depende de la 079 ni de la 069/074.
- Desbloquea: 079. En serie con 056 y 075 si toca `RoadPlanPieces.cs` o `SectionResolver.cs`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A aquí; la captura es de la 079.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
