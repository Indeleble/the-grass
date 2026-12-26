# Revisión previa de r847-herr-114 (herramientas 114)

> **Fecha**: 2026-12-26 (primera ronda) · **Revisor**: r849-previa-r847 (solo lectura) · **Revisado hasta**: `58df9db0`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 8
Deuda solucionable pendiente: 3

**Lo que importa**: al cruzar el primer tramo de un camino de varios tramos se pierden celdas de talud (S1). La cancelación, el guardado y el determinismo están bien.

## Cómo se ha revisado
- Sin `dotnet`: de build, formato y pruebas valen las evidencias de la ficha (12.532 rápidas y 27 lentas). `comprobar-premisas.ps1` y `comprobar-historia.ps1`: sin hallazgos. Test (`c43011f1`) antes que implementación (`e2baf333`). 5 archivos de producción.
- S1 y M1 están leídos en el código y reproducidos en un modelo mínimo en Python (terreno llano, un solo sustrato, desmonte de 2,5 m, sin plataforma del cruce). No sustituye al test que falta.

## Hallazgos

### S1 (serio) · Cruzar un tramo pierde los taludes que su vecino le había cedido
`RoadWorkOrders.cs:224-235`, `WorkOrderValidation.cs` (`OwnCells`), `WorkOrders.Roads.cs:111-122`
- **Escenario**: un camino de dos tramos S1 y S2 con desmonte, sin empezar. En el nodo común, S2 tiene en su huella celdas de talud que cava S1, y por eso no las encarga (cede ante el anterior). B cruza S1 lejos del nodo.
- **Qué pasa**: se cancela S1. `AskedOf` quita los taludes de lo pedido, porque la parte nueva los volverá a calcular. Al evaluarla, `IsOfEarlierSegment` ve esas celdas en la huella de S2, que sigue vivo, y la parte también las cede. No las cava nadie: queda un escalón junto al camino.
- **Modelo**: se pierden 4 celdas de talud, de 1,1 a 1,5 m de profundidad. Si se cruza S2 en vez de S1, ninguna.
- **Alcance**: cualquier trazo con quiebros tiene varios tramos. También pasa al cruzar dos veces el mismo camino por su primera parte. Incumple la intención de CA-H114-2 («las mismas cotas»).
- **Por qué no lo ven los tests**: `Build_AcrossARoadWithBanks_…` usa un camino de un solo tramo, y el de 100 terrenos solo comprueba si se aplica.
- **Arreglo propuesto**: que `AskedOf` pida también los taludes propios cuya celda tenga otro encargo vivo que va con él. Test: camino de dos tramos con taludes, cruzar el primero y comparar las cotas de todo el camino antes y después, fuera de la plataforma.

### M1 (medio) · Los taludes de una plataforma se toman por cotas pedidas y crecen en cada corte
`RoadWorkOrders.cs:224-235`
- `LevelsBeyond` recalcula los taludes solo desde la franja. Los que nacieron de la parte de plataforma que sobresale de ella no coinciden, así que se guardan como pedidos y les crece otro talud alrededor.
- **Escenario**: A ya cortado por B; después C corta la parte que puso la plataforma. **Modelo**: 10 celdas de talud pasan a pedidas y la huella gana 16.
- Además de cavar de más, puede pisar otro encargo: `Validate` rechaza con `NotBuildable` lo que la vista previa daba por bueno.
- **Arreglo propuesto**: quedarse, fuera de la franja, solo con las celdas de plataforma; las de un nodo de corte ya están en `NodesOf`. Test: dos cortes seguidos con taludes y las mismas cotas fuera de las plataformas.

### M2 (medio, anterior a la rama) · Unirse a un nodo existente fuera de la rejilla se rechaza igual
`RoadTerraformingRequest.cs:326-327`, `:220-229`; `WorkOrders.Roads.cs:276-282`
- **Respuesta a la pregunta del encargo: sí, se rechaza.** Para un nodo existente solo se comparten las celdas a 2 m, y las de la plataforma no. Si el camino tiene un encargo sin terminar, sale `earthworks_rejected`.
- **Escenario**: en pausa y en ladera, A de 4 m y después B, que sale en ángulo recto de su extremo. Solo por las franjas, sin contar la plataforma, falla en el 24 % de las posiciones del nodo respecto a la rejilla (384 de 1.600). Ocurre también en los nodos que crea esta historia.
- `main` hace lo mismo, pero es el mismo defecto que la rama arregla para el nodo nuevo, en los mismos archivos. Si no cabe en la 114, historia de arreglo en esta rama.

### Menores
- **m1 · Encargo de A cancelado o bloqueado** (`BuildRoadHandler.cs:94-97`): devuelve `ResultChanged` siempre, aunque nada vaya a cambiar. El jugador ve el plano construible y la confirmación falla una y otra vez. `ResultChanged` solo vale para Empezado y Terminado, que se resuelven en un paso; los otros dos, `NotBuildable`, con test. Hoy se llega con `terraforming.cancel` sobre el encargo de un camino; a Bloqueado aún no lo pasa nadie.
- **m2 · Comentarios desfasados**:
  - `RoadPlanReasons.cs:61`: dice «confirmed»; ahora son en obra, bloqueado o la obra nueva de un tramo En reemplazo.
  - `EditRoadHandlers.cs:243`: «cannot be split in two (D78)»; ahora construir sí lo parte. Lo que sigue igual es que este comando no lo hace.
  - `RoadWorkOrders.cs:16`: las celdas de un nodo ya no son solo las de media anchura; las de un corte incluyen su plataforma.
  - `RoadWorkOrders.cs:62-64`: `Surface` también lleva cotas de plataformas y `Nodes` también nodos que no son extremos.
- **m3 · `using` sin uso** (anteriores a la rama, en archivos que toca): `RoadPlanEvaluator.cs:5` (`ModApi.Numerics`) y `:9` (`World.Terraforming`); `RoadWorkTests.cs:9` (`Preview`). Buscados por nombre de tipo: confirmar con el build. En el resto de lo tocado, ninguno.
- **m4 · Constante duplicada**: `RoadWorkOrders.PlannedGroup` (`:120`) repite la de `RoadPlanSurface.cs:42`. Que quede una.
- **m5 · Aserción vacía**: `CutUnfinishedRoadTests.cs:129` comprueba que el tramo viejo sigue en la tabla, que siempre es cierto. Quitarla, o comprobar que está `Split`.

## Deuda solucionable pendiente
1. **M2**.
2. **m3**.
3. **El defecto de S1 en `MoveNodeHandler`** (`EditRoadHandlers.cs`, `Apply`): al mover un nodo se cancela el encargo del tramo y el nuevo cede sus taludes ante el vecino del otro extremo. Es anterior a la rama y la corrección de `AskedOf` no lo cubre. Si el arreglo no es común, historia de arreglo.

`comprobar-deuda.ps1`: las tres EXACTAS ya tienen destino (TD-495, historia 080; TD-497, historia 090; TD-502, caminos 010d). TD-508 sigue en la 120.

## Comprobado y correcto
- **Cancelación**: `Validate` exige que el encargo no haya empezado, así que pasa directo a Cancelado: sin Cerrando, sin tramos de cierre y con las reservas devueltas (`CancelWorkOrderHandler`, `GiveUp`). Lo pedido se lee antes de cancelar y todos se cancelan antes de encargar las partes.
- **`Validate` y `Apply`**: usan la misma `BuildRequests`. Los motivos de rechazo no dependen del orden de los encargos nuevos, salvo el solape, que `CanReplace` acumula. No he encontrado un plano aceptado que lance.
- **Determinismo**: sin azar ni reloj; tramos cortados y nodos ordenados por identificador; los nodos provisionales conservan el orden de los reales; empates resueltos por la primera parte.
- **Guardado**: `CutGroup` y `Without` solo viven durante la evaluación. Las celdas del nodo se guardan en la columna de siempre, con el mismo formato.
- **Vista previa y estado**: mismo evaluador y mismo `RoadTie` en los dos lados.
- **`IsReplacing`**: no se le escapa ninguna obra nueva, porque siempre conserva un nodo del tramo viejo. Puede rechazar de más un tramo sin empezar del mismo camino que toque uno En reemplazo: es temporal y conservador, y la captura no publica qué sustituye a qué. Descartado como hallazgo.

## Pendiente que no es de la rama
- Soak corto de la tanda (la principal): cambia la simulación.
- `[PREGUNTA]` de CA-H114-5: la obra nueva de un tramo En reemplazo sigue sin poder cortarse.
- Glosario (`glosario-de-identificadores.md:534`): matizar `unfinished_road` al integrar.
