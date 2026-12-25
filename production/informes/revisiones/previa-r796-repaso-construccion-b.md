# Previa: `sesion/r796-repaso-construccion-b` (fichas, 2026-12-25, sesión r800)

Revisión de `main...sesion/r796-repaso-construccion-b` (14 fichas), solo lectura, sin `dotnet`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

## Hallazgos

1. **Medio.** `historia-029c-3-pasarela-construir-fija-los-pilares.md`, criterio nuevo de `MoveNodeHandler`: solo cubre la pasarela «sin empezar», pero el manejador también mueve una **terminada o Cortada** (`EditRoadHandlers.cs:376`, `CanPlanAgain` devuelve `true`) y le añade un tramo sustituto (`:83-86`). Escenario: se mueve un nodo de una pasarela Built y el sustituto queda sin pilares (o sustituye un tablero que no se puede desmantelar, `:386-391`). Arreglo, con su test: o el criterio cubre cualquier tramo de pasarela que añada el movimiento, o se rechaza con `NotEditable` mover una Built/Cut, como `Split` (`:246-249`) (recomendada, `[PREGUNTA]`).
2. **Menor.** `historia-088d4-el-muro-levantado-se-ve.md`, «Dependencias»: cambia `ValleyTerrainFeed.cs` y no dice que va en serie con render **023c** (Lista, le añade un parámetro al mismo constructor) ni con la 042 (condicional). Escenario: se lanzan a la vez. Arreglo: una línea «En serie con».

De la primera pasada (`41b4604d`): 1 medio (`ArchitectureTests` en la 088d4) y 1 menor (textos `stone`/`wood` en la 088e2), **cerrados** en `9cfba10d`. Los dos de arriba son nuevos: se escaparon entonces.

## Comprobado contra el código, sin reparos
- **050c**: bastan sus 5 archivos (`Walls.Add` recibe el `PlannedWall`, así que `WorkOrders.cs` no se toca; `EarthworksPublisher` compara `StandingWall` enteros). Versión 6 → 7 (050) → 8; sección 1 → 2 (050b) → 3; `WorkOrders.Saving.cs` pasa la versión leída a `Walls.ReadRows`; guardado y hash comparten `WriteRows`. La huella de la vista previa no necesita la línea. Sin contradicción con ADR-0010/0012/0016.
- **088d4/088d4b**: `PublishedEarthworks` es de `Publication` (permitido); los tres tipos añadidos a `ArchitectureTests` son los que faltan (`Mm2` y `StepDirection` son `Geometry`; `WorkOrderId` es un id). La partición 2 + 3 archivos es coherente con `WallProfile`/`WallRibbon` de la 088d3.
- 088d: `ITerraformingReader.Evaluate` ya admite muros; material del muro en sus 3 archivos. 029c-1, 029g (9 códigos), 029d-1 (`SessionRoadNetworkTests.cs:26`) y 025 (radio de unos 100 km) cuadran.

## Para la principal (índices, no cuentan como hallazgo)
Al integrar: filas de 050c y 088d4b en sus épicas y título, tipo y estado de la 088d4 en `herramientas-de-trazado.md:139`.
