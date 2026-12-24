# Previa de `sesion/r765-hierba-base` (r766, solo lectura)

Vegetación 002, 004 y 026. Rango: `main...b63a7f23` (8 commits). Leído: diff entero, las tres fichas, reglas 15 y 18, F1 a F3 y F8, y los lectores reales que `FreeCells` recibirá.
Filtro: `comprobar-premisas` sin hallazgos; `comprobar-historia -Rama` sin problemas; `comprobar-deuda` sin EXACTA. Sin `dotnet`: el verde es el de las fichas (rápidas: Simulation 9402, Presentation 2408; lentas 438/438), no repetido aquí.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 2

## Hallazgos
**S1 (serio, 026). Un camino construido sin encargo de tierras cuenta como celda libre.** `FreeCells.IsRoad` (`src/Simulation/Vegetation/FreeCells.cs:58-75`) pregunta a `IRoadFootprintReader`, y su implementación real omite los tramos sin encargo: `RoadFootprints.At` descarta `Footprint is null` (`src/Simulation/Roads/RoadFootprints.cs`, `At` y `FootprintOf`), fijado por el test `At_ASectionWithoutAnOrder_DoesNotAppear`. Dos casos normales:
- Camino que deja el terreno como está: `BuildRoadHandler.Order` (líneas 167-182) vuelve sin crear encargo y `RoadWorkProgress.Advance` lo pasa a Construido.
- Camino partido por un cruce: `RoadNetwork.Split` (`RoadNetwork.cs:230-252`) inserta las partes con `_workOrders = default` (`:343`). Un camino con su encargo deja de verse al partirse.

En los dos, al conectar el lector real (028/029) crecería hierba sobre el camino, contra la regla 18 y el primer criterio de la ficha. Los tests no lo ven porque `OneRoad` es un doble que siempre responde.
Arreglo: no preguntar por el encargo, sino por la superficie. Un puerto por celda sobre la red (franja del eje y el ancho, y estado del tramo), con su implementación y un test sobre una `RoadNetwork` real con un tramo sin encargo y otro partido. `IRoadCover` (`RoadInfiltration.cs:11`) ya tiene la forma (`IsBuilt`, `IsFootbridge`) y aún no tiene implementación. `RoadFootprints` no se cambia: terraformación depende de su significado. Si pasa de 5 archivos, historia de arreglo en la misma rama. De paso, decidir y probar la pasarela, que hoy no pide encargo y por eso no ocupa nada.

**m1 (menor, 026). «Inundado» no tiene test.** `IsFree_WithVisibleWater_IsFalse` solo produce Seco, Húmedo y Con agua: cambiar `>= Wet` por `== Wet` (`FreeCells.cs:49`) no rompería nada, y la regla 18 nombra los dos estados. Añadir un caso con `FloodStates`.

**m2 (menor, deuda solucionable). La nota de coste a la 028 se queda corta.** Solo habla de caminos, pero `WorkOrders.TryGetUnfinishedAt` recorre todos los encargos y `Stockpiles.Covers` todos los acopios, también en cada celda. La medida con ≤ 15 ms a 4 km tiene que llevar encargos y acopios además de caminos. Corregir la nota de la 028 (y la de la 026), según quede S1.

**m3 (menor, deuda solucionable). El sustrato de un mod queda sin destino seguro.** Un mod de datos que añada un sustrato de tierra no carga: no puede darle fertilidad. Está escrito en la ficha 002, pero «lo resuelve el sistema de suelo» no es historia ni épica viva, y TD-406 solo cubre las variantes de `earth`. Ampliar TD-406 (mismo disparador: primer mod o contenido con un sustrato de suelo) con `src/Content/VegetationBinding.cs` y `data/ecology/vegetation/vegetation.jsonc`, y citarla en la ficha.

## Comprobado y correcto
- **002:** los 12 valores de la hierba y las 4 fertilidades son los aprobados; los rangos del esquema son los de la especificación; `h_min < h_max` y `fert_min < fert_opt` se validan; todos los campos entran en el hash.
- **004:** F1, F2 y el factor de suelo de F3 coinciden con la especificación y sus ejemplos; los divisores los protege la carga.
- **026, lo demás:** roca, relleno, fondo excavado, muro (la subida se recalcula y se quita al demoler), acequia (N1), montón, acopio vacío, obra sin terminar y puerto de edificios.
- **Refactor `SubstrateInSight`:** mismo comportamiento que el método privado que sustituye, en commit aparte.
- **TDD:** cada `test(...)` va antes de su `feat(...)`, con aserción fallida anotada. No hay cableado, así que no hace falta soak.

## Queda apuntado (no se puede cerrar en la rama)
- Conectar los dueños reales y medir el coste: historias 028 y 029, vivas.
- Cultivo en curso (CA-64) y especies que germinan en agua (037): esperan a esos sistemas.

## Para la principal
- P-V sigue como `[PREGUNTA]` en la épica (línea 171) y la rama ya crea las dos carpetas: confirmar el permiso y anotarlo.
- Glosario: faltan los identificadores de `vegetation.jsonc` (`herb_*`, `min_soil_factor_herb`, `substrate_fertility`).
- Épica: 002, 004 y 026 pasan a `Implementada` en la tabla al integrar.
