# Historia 002: Trabajo de un tramo y material de muro (F3, F5)

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r63-terraformacion
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), F3 y F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-10b, CA-15, CA-25; trabajo de la roca: CA-67, CA-80, CA-81, CA-82, CA-83, CA-83b, CA-84, CA-84b, CA-85
**Requisitos**: TR-terra-003
**ADR**: ADR-0004 (estado: aprobado)
**Resumen del ADR**: aritmética exacta en enteros; horas en milésimas.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: volúmenes con el tipo `Volume`; sin coma flotante en estado.
- Prohibido: constantes de balance en el código.
- Límite: ninguno.

## Criterios de aceptación
- [x] CA-25: el tramo de ejemplo cuesta 116 h; todo a 0, 0 h. (`Of_TheExampleSegment_Costs116Hours`, `Of_NothingToDo_CostsNothing`)
- [x] CA-10b: 10 m³ de roca de afloramiento con factor 6, 2 y 20: 120, 40 y 400 h. (`Of_OutcropRockAboveItsBase_CostsTheOutcropFactor`)
- [x] CA-15: 30 m de muro de piedra de 1,5 m: 22,5 m³ y 180 h. (`Of_ThirtyMetresOfStoneWall_…`)
- [x] Los ejemplos de profundidad de F3 (49,2 h, 88,8 h y 25,2 h) salen exactos, y el resultado no cambia al trocear una parte. (`Of_RockOutsideAnOutcrop_…`, `Of_AnOutcrop_…`, `Of_ACutInTwoBlocks_…`)
- [x] CA-67 y CA-85: roca que no es de afloramiento con `factor_trabajo_roca_macizo` e incremento por metro; la capa superior de una meseta cuesta como macizo y el afloramiento por encima de su base con `factor_trabajo_roca`. (`Of_RockOutsideAnOutcrop_…`, `Of_WithoutIncreaseWithDepth_…`, `Of_TheTopLayerOfAMesa_…`)
- [x] CA-80, CA-81, CA-82 y CA-84b: en un afloramiento, por encima de la base con `factor_trabajo_roca` y por debajo con macizo y p desde la base (25,2 h; 37,2 h en uno o dos bloques). (`Of_AnOutcrop_ChangesFactorAndDepthAtItsBase`, `Of_ACutInTwoBlocks_…`)
- [x] CA-83 y CA-83b: en roca que no es de afloramiento, p se mide desde la superficie inicial, aunque otro encargo ya la haya rebajado. (`Of_ALoweredCell_MeasuresDepthFromItsReference`)
- [x] CA-84: si el afloramiento ya desapareció, cortar bajo su base cuesta lo mismo (la base sigue en la referencia). (`Of_AnOutcrop_…`, caso 100→99 m)

## Notas de implementación
- La roca se parte en la cota de referencia y p se mide en el centro de cada parte (F3).
- La referencia de profundidad ya existe: `TerrainGrid` la lee de `InitialTerrain.ReferenceSurface` (derivada de la generación, no se guarda). La base del afloramiento entra como argumento; de dónde sale la da la 013a.

## Fuera de alcance
- Taludes (003); transporte.

## Archivos
- src/Simulation/World/Terraforming/SegmentWork.cs
- src/Simulation/World/Terraforming/WallMaterial.cs
- src/Simulation/World/Terraforming/RockWork.cs
- src/Simulation/World/Terraforming/ExactWork.cs
- src/Simulation/World/Terrain/Elevation.cs
- tests/Simulation.Tests/World/Terraforming/SegmentWorkTests.cs
- tests/Simulation.Tests/World/Terraforming/RockWorkTests.cs
- tests/Simulation.Tests/World/Terraforming/TerraformingSamples.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~RockWorkTests|FullyQualifiedName~SegmentWorkTests"`: con solo las firmas, fallan los de `RockWorkTests` y `SegmentWorkTests` con `System.NotImplementedException : The method or operation is not implemented.`
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: Presentation 1119 de 1119; Simulation 7348 de 7348, 0 fallos. Build sin warnings y `dotnet format --verify-no-changes` limpio. Soak: no ejecutado (decisión del encargo).

## Decisiones y desviaciones
- [PREGUNTA: aplicada la recomendada — el trabajo se suma exacto (`ExactWork`) y se redondea hacia abajo al milisegundo una sola vez por tramo] La especificación no dice cómo redondear; así trocear un corte no cambia el resultado.
- [PREGUNTA: aplicada la recomendada — material de muro redondeado hacia abajo al cm³ sobre el área que se le pase] `WallMaterial.MaterialFor`; el área en cm² trunca si longitud × altura no es entera (los segmentos de una celda lo son siempre).
- `horas_retirar_planta` entra como argumento de `SegmentWork.Of` (nota de la historia 001: su dueño es recolección, sin tabla todavía).
- La referencia de profundidad, si la celda es de afloramiento y el área de la celda entran en `RockCut`; de dónde salen lo dan la 013a y quien arme el tramo. CA-83, 83b y 84 se prueban sobre la fórmula, sin doble de obras.
- De CA-15, la parte «el muro ocupa en la huella las celdas por las que pasa su línea» no está en los criterios de esta historia: queda para la entidad muro (012).
- Archivos fuera de la lista prevista: `ExactWork.cs` y `Elevation.cs` (constante `UnitsPerMetre`), ambos bajo `World/`. En total, 5 de 6.
- La historia citaba el manifiesto 2026-12-08b; se trabajó con el 2026-12-12b.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `RockWork.cs`, `ExactWork.cs`, `WallMaterial.cs`, `SegmentWork.cs`, `Elevation.cs`
1. `SegmentQuantities.RockCut` (un `ExactWork`) se llama como el tipo `RockCut` — Consecuencia: quien arme un tramo puede confundir el corte con su trabajo — Propuesta: deuda (disparador: la primera historia que construya `SegmentQuantities`; nombre propuesto `RockCutWork`).

## Dependencias
- Depende de: production/stories/terraformacion/historia-001-parametros-en-datos.md y production/stories/numeros-exactos/historia-002-cantidades-por-magnitud.md
- Desbloquea: historia 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
