# Historia 059: Una acequia no corta la explanada de un cruce

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), arreglo de la revisión de módulo
> **Arreglo de**: modulo-obras-hidraulicas-2027-01-01.md, M3 (medio)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1325-059
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
La plataforma de un cruce llano sobresale de las franjas y una acequia puede cortarla; en el orden contrario se rechaza. Detalle: [revisión](../../informes/revisiones/modulo-obras-hidraulicas-2027-01-01.md), M3. El usuario decidió arreglarlo con las piezas que guarda la red ([052a](../herramientas-de-trazado/historia-052a-la-red-guarda-sus-piezas.md), hecha): no se recalculan.
**Especificación**: `agua/obras-hidraulicas` (aprobada).
**ADR**: ADR-0020 (aprobado).
**Ensamblados**: Simulation

## Criterios de aceptación
- [ ] Un trazo de acequia por las celdas de la plataforma de un cruce vivo se rechaza con `on_ditch` o el motivo de camino que corresponda, igual en la vista previa y en el comando. Test antes.
- [ ] El resultado no depende de qué se construye primero.
- [ ] Si la red guardada no bastara para saber esas celdas, se para y se explica.

## Archivos
Producción: 3 (≤ 5).
- src/Simulation/Roads/RoadFootprints.cs
- src/Simulation/HydraulicWorks/DitchFaceUse.cs
- src/Simulation/Preview/DitchPlanEvaluator.cs

## Qué cambia en el hash, la huella y el soak
Puede cambiar el hash: hash con río; soak si cambia.

## Dependencias
- Depende de: 057 y 058a (comparten `DitchPlanEvaluator.cs`).

## Evidencias
**Fallo inicial** (2027-01-01): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionDitchOverJunctionTests" -m:1` → 2 con error, 1 superado (la guarda: sin cruce, la acequia se excava).
- `Build_ADitchOverThePlatformOfAJunction_DigsNothing`: `Assert.Empty() Failure: Collection was not empty. Collection: [DitchId { Value = 1 }]`.
- `Preview_ADitchOverThePlatformOfAJunction_SaysTheRoadIsThere`: `Assert.Contains() Failure: Filter not matched in collection. Collection: []`.

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
