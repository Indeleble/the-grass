# Revisión previa: r792-criterios-nucleo (`main...sesion/r792-criterios-nucleo`, `681e4eb5`)

> **Fecha**: 2026-12-25 · **Sesión**: r793 (solo lectura, sin `dotnet` ni subagentes) · **Alcance**: criterios de 9 fichas, cruzados con el código y los tests que citan

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

## Hallazgos
1. **Medio** · `production/stories/caminos/historia-032-limpieza-de-la-red-de-caminos.md:13` (CA-H032-2). Pide pasar `Publish_AfterASectionIsRemoved_SharesANewObjectWithoutIt` a una transición a Cancelado, y así no puede pasar.
   - Cancelar conserva la fila: `SectionIds` devuelve todas (`src/Simulation/Roads/RoadNetwork.cs:56`) y el publicador las publica todas (`RoadNetworkPublisher.cs:54-58`).
   - La aserción `[west, branch]` (`RoadNetworkPublisherTests.cs:254`) recibiría `[west, east, branch]`.
   - Arreglo: decir qué asevera el test nuevo (p. ej. objeto nuevo con el tramo del este en Cancelado, y renombrarlo) o borrarlo junto con los otros dos.
2. **Menor** · misma ficha, `:12` (CA-H032-1). El texto añadido quedó metido delante del final del criterio anterior: «si puede, se consulta; un guardado corrupto da «guardado dañado»… Test con guardado corrupto, antes».
   - Repite el test («Un test con un caso por condición») y el final parece parte de la consulta.
   - Arreglo: llevar «guardado dañado al cargar» a la primera frase y quitar la repetición.

## Comprobado y conforme
- 032-1 (estados del reemplazo) y 032-3; los otros usos de `RemoveSection` en los tests.
- 056: tests de coste citados, 18 uniones y campos de `RoadPiece`. 045b, 050, 050b y 051: tipos, versiones y tests citados.
- 052-054: casos del arnés existentes, `--case a,b,c`, y `_step` y recogida de resúmenes como los describen.
- No veo contradicción con los documentos aprobados que citan las fichas (no se han releído enteros). Los `[PREGUNTA]` con recomendada no cuentan.
- Filtro sin modelo: no aplica (la rama no toca código). No se ha ejecutado ningún test.
