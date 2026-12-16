# Historia 009: Volúmenes y balance de tierra (F1, F2)

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r92-tierra
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: ninguna nueva (`src/Simulation/World/Terraforming/` ya existe).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4 y 7; F1 y F2
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-02c, CA-02d, CA-06 (el balance)
**Requisitos**: TR-terra-003
**ADR**: ADR-0004 (estado: aprobado); ADR-0008 (estado: aprobado), D3
**Resumen del ADR**: volúmenes enteros por sustrato y marca «con suelo», sin error acumulado.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0008 la de su cabecera
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo excavado conserva sustrato y suelo.
- Prohibido: coma flotante en volúmenes.
- Límite: ni se crea ni se pierde tierra.
**Comprobado en el código (2026-12-13)**: `ITerrainReader.Column` da rellenos, capa superior y capa del fondo de una celda; `Substrate.IsRock` distingue la roca; `ColumnGround` ya recorre la columna con la lista de sustratos; `SegmentPlan.Of` da las celdas de cada tramo con altura actual y objetivo; `SegmentQuantities` tiene `SoilCut` y `Fill` en `Volume` (cm³ enteros).

## Criterios de aceptación
- [x] CA-02c: el volumen cortado es exactamente la suma de F1; CA-02d: dentro de 50 m³ del valor analítico. `Of_TrenchInSilt_CutsExactlyWhatTheHeightsLose`, `Of_TrenchInSilt_IsWithinHalfACellOfTheAnalyticVolume`
- [x] CA-06: corte 300 y relleno 250 dejan 50; 250 y 250, nada; 249,9 piden 0,1. `Of_CutAndFill_LeavesTheSurplusOrAsksForTheShortfall`
- [x] La roca sale como piedra y no cuenta como tierra. `Of_CutThroughFillTopLayerAndRock_SplitsByMaterialAndKeepsRockApart`, `Of_SeveralCuts_AddsEachMaterialAndTheStoneIsNotEarth`

## Notas de implementación
- El corte se reparte por los estratos que atraviesa (F1), de arriba abajo, con su sustrato y la marca «con suelo».
- El reparto del relleno por tipo de tierra sale de la reserva de la regla 4 (011): aquí el balance recibe el relleno ya por tipo, o solo su total (CA-06).
- El sustrato del relleno sigue viajando en el comando de la 008: esta historia no toca `ValidationModeExecutor`.
- El trabajo de la roca cortada (`SegmentsOf` cuenta todo el corte como tierra) es de la 013.

## Fuera de alcance
- Dónde se guarda el excedente (010b) y las reservas (011).
- CA-50b (tierra entre encargos del mismo camino): va en la 014a, que es donde nace el grupo del camino.

## Archivos
- src/Simulation/World/Terraforming/SegmentVolumes.cs (nuevo)
- src/Simulation/World/Terraforming/EarthBalance.cs (nuevo)
- src/Simulation/World/Terraforming/Batters.cs (arreglo del talud, ver Desviaciones)
- src/Simulation/World/Terraforming/WorkOrderValidation.cs (la conversión de unidades a cm³ pasa a `internal`)
- tests/Simulation.Tests/World/Terraforming/EarthBalanceTests.cs (nuevo)
- tests/Simulation.Tests/World/Terraforming/TargetSurfaceTests.cs

4 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~EarthBalanceTests"`: `Con error: 8, Superado: 0, Total: 8`; todos con `System.NotImplementedException` en `SegmentVolumes.Of` o `EarthBalance.Of`.

**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "Category!=Slow"`: 1126 (Presentation) y 6954 (Simulation) pasan, 0 fallan. Sin pruebas lentas en `World`. `dotnet format --verify-no-changes` correcto; build sin warnings.

## Desviaciones
- Decisión del usuario (D50, 2026-12-13): el talud arranca en el borde de la zona dibujada. CA-02d fallaba (113,5 m³ frente a 207,2 ± 50) porque el talud de la historia 005 arrancaba en el centro de la celda del borde, aunque F1 cuenta esa celda entera como zona. Ahora arranca en el borde de la celda (media celda de recorrido hasta la primera muestra) y el ancho máximo se mide igual. Cambia las cotas esperadas de `TargetSurfaceTests`: el talud sobre pendiente de −20° pasa de 19,5 a 23,1 m y el límite de ancho del caso de 2 m, de 4 a 4,24 m. Se puede revertir con los commits `57842c82`, `149a6a73` y `0f172ff1`.
- El balance recibe el relleno solo por su total; el excedente por tipo de tierra llega con la reserva (011).
- Sin soak (no lo pide esta sesión).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED · Archivos: `SegmentVolumes.cs`, `EarthBalance.cs`, `Batters.cs`, `WorkOrderValidation.cs` y sus tests. Comprobaciones automáticas correctas; arquitectura y determinismo limpios; TDD correcto (tests antes que implementación). Sin cambios obligatorios ni sugerencias.

## Dependencias
- Depende de: production/stories/terraformacion/historia-002-trabajo-y-material.md (implementada) y production/stories/terraformacion/historia-008-aplicar-tramo-en-validacion.md (en curso, 2026-12-13; se da por hecha)
- Desbloquea: historias 011 y 014a de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
