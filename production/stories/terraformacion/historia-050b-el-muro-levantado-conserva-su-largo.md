# Historia 050b: El muro levantado conserva el largo de su línea

> **Épica**: terraformacion · **Estado**: Hecha (2026-12-26) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: TD-482, segunda parte de la [050](historia-050-cara-de-un-muro-oblicuo.md) (decisión del usuario del 2026-12-24: el muro sigue la línea que se dibuja)
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), reglas 9 y «Demoler», F3 y F5 · **ADR**: ADR-0016 (aprobado)

## Problema
La 050 mide bien el plano, pero la sección guardada del muro (`WallSection`) no lleva su largo: la demolición (`WallDemolition`) y la piedra comprometida (`CommittedEarth`) lo vuelven a sacar de la orientación.

## Criterios de aceptación
- [x] CA-H050b-1: un muro oblicuo levantado con su material reservado: la reserva de cada tramo es la de su cara por la línea (largo × altura), y demolerlo entero deja libre esa misma cantidad y cuesta las horas de esa cara. Fallo inicial: la aserción de la cantidad reservada, que hoy sale de la orientación. Dónde acaba el material es de la 051.
- [x] CA-H050b-2: demoler una parte devuelve la cara de esos segmentos; lo demolido más lo que queda suma la cara inicial.
- [x] CA-H050b-3: con un muro oblicuo de piedra sin terminar, `CommittedEarth.WantedStone` es la suma de sus caras por la línea; con uno de madera, `WallNeeds` da esa misma cara en madera.
- [x] CA-H050b-4: guardar y cargar conserva el largo de cada sección y el hash; un guardado de la versión anterior se lee midiendo por orientación. Se corrigen `A_section_of_a_version_it_does_not_know_is_rejected` (la versión desconocida pasa a 3) y el valor de `The_hash_of_a_state_already_covered_has_not_changed`; el informe dice los dos hashes. El guardado de la versión 1 se prueba con bytes de esa versión fijados en el test, no con el escritor nuevo. Un largo ≤ 0 en el guardado da `InvalidDataException` y no cambia nada.

Tests de cada criterio:
- CA-1: `WallStandingLengthTests.Run_AnObliqueWall_ReservesTheFaceOfItsLine` y `Run_TakingAnObliqueWallDown_FreesWhatItReservedAndCostsTheHoursOfItsFace`.
- CA-2: `WallStandingLengthTests.Run_TakingPartOfAnObliqueWallDown_GivesBackTheFaceOfThoseSections`.
- CA-3: `WallStandingLengthTests.WallNeeds_AnObliqueWallNotBuilt_AsksForTheFaceOfItsLine` y `WantedStone_AnObliqueStoneWallNotBuilt_IsTheSumOfItsFaces`.
- CA-4: `WorkOrdersSavingTests.A_section_keeps_its_length_through_a_save`, `A_section_without_a_length_is_rejected_and_changes_nothing`, `A_section_of_a_version_it_does_not_know_is_rejected` y `The_hash_of_a_state_already_covered_has_not_changed`.

## Archivos
Producción previstos: 5. Con TD-510 son 6 (`ReleaseStalledEarth.cs`, movido sin cambios), y el hallazgo 1 de la revisión previa añade tres parciales de `WorkOrders` (`Batches`, `OpenSteps`, `ServiceOrder`), aprobado como arreglo en la misma rama.
- `src/Simulation/World/Terraforming/Walls.cs` (`WallSection` con su largo; escritura y lectura)
- `src/Simulation/World/Terraforming/WorkOrders.cs` (copia el largo al crear la sección)
- `src/Simulation/World/Terraforming/WorkOrders.Saving.cs` (versión de la sección del guardado)
- `src/Simulation/World/Terraforming/CommittedEarth.cs`
- `src/Simulation/World/Terraforming/WallDemolition.cs`

Si el largo necesita un sexto archivo, se para y se consulta. La versión del guardado puede cambiar el hash aunque no haya muros: la sesión lo comprueba con el punto del día 1 12:00 y lo dice.

## Dependencias
Depende de 050. Antes de cerrar la 088d3. Sus 5 archivos, recontados contra `82291af3` (r776), no coinciden con los de la 088d, 088d2 ni 088d3.

## Evidencias
**Fallo inicial** (`d78b552a`, con solo la propiedad `WallSection.LengthMm` como firma; 12 rojos de 26):
- CA-1, `Run_AnObliqueWall_ReservesTheFaceOfItsLine`: `Assert.Equal() Failure: Expected: 89605500, Actual: 91000000` (la reserva salía de la orientación).
- CA-1, demolición: horas `Expected: 16624800…, Actual: 14400000…`.
- CA-2: `Expected: 94465000, Actual: 94000000`.
- CA-3, `WallNeeds`: `Expected: [230900, 231000…], Actual: [200000…]`; `WantedStone`: `Expected: 10394500, Actual: 9000000`.
- CA-4: `Expected: 2309, Actual: 0`; hash igual con dos largos; largo ≤ 0 sin excepción.

**Verde final** (`ab1682cd`): build 0 avisos y 0 errores; rápidas de la solución 9728 + 2492 en verde (1 omitido); lentas de `Terraforming` 13/13. SimCli `--seed 1 --days 1` (Release): 12:00 `85950f9b58720786` (igual que antes), 24:00 `6a4b46b6f363a794`, sin infracciones de conservación.

- Hash fijado de `The_hash_of_a_state_already_covered_has_not_changed`: antes `2317444176730949288`, ahora `8304791397642363678`.
- Los bytes de la versión 1 que fijó el commit de test (`d78b552a`) estaban mal (256 bytes en vez de 260); se corrigieron dentro del commit de implementación (`b02f4c4c`).
- `The_saved_bytes_have_not_changed`, antes `The_saved_bytes_are_those_of_main` (SHA-256 del guardado): antes `8762B603…D7FD8605D`, ahora `8F39FCC6…B1E8AA`.
- Los ayudantes de `CancelWorkOrderTests`, `WallMaterialReservationTests` y `WorkOrdersStableHashTests` construían secciones sin largo; ahora lo dan.

## Deuda de los archivos tocados
- **TD-482**: cerrada con esta historia.
- **TD-459**: pagada (`82a9f3be`, `c2f06aa6`). El handler ya rechazaba los tramos de un encargo bloqueado; faltaba `WorkOrders.TryMove`.
- **TD-510**: pagada (`45c3d008`): `release_stalled_earth` pasa a `ReleaseStalledEarth.cs`, sin cambios de comportamiento. Es un sexto archivo de producción y `ApplySegmentHandler.cs` no se ha tocado.
- **TD-509**: parece ya resuelta, solo por lectura del código (sin test): `CancelWorkOrderHandler.Cancel` llama a `ReleaseIfUnwanted`, que mira y libera todo el grupo.
- **TD-505**: pagada en esta rama con la [047](historia-047-liberar-piedra-de-muro-parado.md) (`521d6204`, `0df5fa14`).

## Revisión de código
Autorrevisión de la sesión (2026-12-25), tras `comprobar-premisas.ps1` (sin hallazgos) y la batería rápida. No sustituye a la revisión independiente previa a la integración.
- Los tres usos del largo (material, piedra comprometida, demolición) leen `WallSection.LengthMm`; ya no queda ningún cálculo por orientación fuera del plano sin línea y de la lectura de la versión 1.
- Guardado: la versión 2 añade un `int` por sección; la 1 se lee; un largo ≤ 0 lanza antes de restaurar nada.
- Sin hallazgos serios ni medios.
- Revisión previa (`r829`): cinco hallazgos menores, todos corregidos. `WorkOrders.cs` partido (`ed6cc168`); `LengthMm` es `required` en las dos secciones, con test antes (`2026593b`, `140be88a`; fallo inicial: las dos filas de `A_section_cannot_be_built_without_its_length` en rojo); nombres del test de bytes, `using System` y esta ficha al día. `Walls.cs` y `WorkOrders.Saving.cs` se aceptan: ninguna clase pasa de 300.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
