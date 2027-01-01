# Historia 007: La hierba crece y se agosta en una celda

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r826-veg-007
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: ninguna; `src/Simulation/Vegetation/` ya existe (002 y 004). Los parámetros salen de `HerbParameters` (`VegetationParameters.cs`).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F8; regla 15; pregunta 33
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-17, CA-18, CA-47, CA-59, CA-70
**Requisitos**: —
**ADR**: [ADR-0004](../../../docs/40-decisiones/adr-0004-numeros-exactos.md) — números exactos (estado: aprobado)
**Resumen del ADR**: 0004: sin `float` en `Simulation`; `double` con `DetMath`; lo que se conserva, en enteros.
**Versión del ADR**: 0004 = 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [x] CA-17: limo libre, F = 25, h = 0 y H_ef = 30 → h = 0,26 ± 0,01 tras un paso y 0,78 ± 0,01 tras cinco; después, con H_ef = 12, h = 0,716 ± 0,005 y la biomasa seca sube 0,019 ± 0,001 kg/m². (`Next_MoistLoam_GreensAsInCa17`, `Next_DrierAfterGreening_WithersAsInCa17`)
- [x] La función devuelve la h nueva y la masa que se agosta en el paso, (h − h nueva) × `biomasa_herb_kg_m2`; si h sube o no cambia, la masa es 0. En una serie de pasos que solo bajan, la suma de las masas es (h inicial − h final) × `biomasa_herb_kg_m2` (tolerancia relativa 1e-9). (`Next_RisingOrStill_WithersNothing`, `Next_OnlyFalling_WithersInAllWhatTheCoverLost`)
- [x] CA-18 (en una celda), con H_ef ≤ 10 durante un verano (15 pasos, 91,3 días naturales): desde h = 0 sigue en 0 exacto; desde h = 1 baja a 0,065 ± 0,001 y da 0,281 ± 0,001 kg/m² de masa seca. (`Next_DrySummerFromBare_StaysExactlyBare`, `Next_DrySummerFromFull_LeavesTheDryBiomassOfCa18`)
- [x] CA-47: con fertilidad 0 la hierba tiende a 0,05; con 25, a 1; en grava (2,5), a 0,125. (`Next_OverALongTime_TendsToWhatTheSoilAllows`)
- [x] CA-59, con la cobertura de copas como argumento (en el MVP siempre 0: no hay plantas): bajo una copa de 0,6 el objetivo baja a 0,7 (el mínimo, no el producto). (`Target_UnderShade_IsTheMostLimitingFactor`)
- [x] CA-70, con la sombra del tablero de una pasarela como argumento (`c_tablero`, siempre 0 mientras no haya pasarelas): sin copas y con tolerancia 0,5, con 0,6 el objetivo baja de 1 a 0,7; con 1, a 0,5; con 0 no cambia; con 0,6 y además c_leñ 0,6, a 0,58 (unión de sombras); en grava sigue en 0,125. (`Target_UnderShade_IsTheMostLimitingFactor`)
- [x] En una celda que no es libre el objetivo es 0, y lo que pierde sale como masa seca. (`Target_CellThatIsNotFree_IsBare`, `Next_CellThatIsNoLongerFree_GivesWhatItLosesAsDryBiomass`)
- [x] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Función pura: no guarda nada. La biomasa seca la guarda la 027 y la acumula la 028.
- Las dos exponenciales de un paso (`HerbDecay.Over`, con Δ en días naturales) no dependen de la celda: la 028 las calcula una vez al día y las pasa a `Next`.
- `[PREGUNTA: aplicada la recomendada]` CA-18 pide h = 0 tras el primer verano. Con los valores aprobados solo se cumple donde la hierba empieza en 0; donde había, queda el 6,5 %. La especificación no se cambia (épica, pregunta 11).

## Fuera de alcance
- Guardar h y la biomasa seca de todo el mapa (027) y pudrirla (F10, después del MVP).

## Archivos
- src/Simulation/Vegetation/HerbaceousGrowth.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/HerbaceousGrowthTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (2026-12-25): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~HerbaceousGrowthTests" -m:1`, con `Target` devolviendo 0 y `Next` devolviendo el valor por defecto. Fallan las aserciones de los criterios, por ejemplo:

```
Next_MoistLoam_GreensAsInCa17            Expected: 0,26     Actual: 0
Next_DrierAfterGreening_WithersAsInCa17  Expected: 0,716    Actual: 0
Next_DrySummerFromFull_LeavesTheDry...   Expected: 0,065    Actual: 0
Next_OnlyFalling_WithersInAll...         Expected: 0,27     Actual: 0
Next_CellThatIsNoLongerFree...           Expected: 0,24     Actual: 0
Target_UnderShade... (0,6 + 0,6)         Expected: 0,58     Actual: 0
```

Con las firmas vacías pasan los casos que esperan exactamente 0 o «no se agosta nada».
**Verde final** (2026-12-25, commit `9f87c755`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2492 pasan; Simulation 9772 pasan y 1 omitido; 0 fallan. `--filter "FullyQualifiedName~Vegetation"`: 165 pasan, 2 omitidos. `dotnet format --verify-no-changes` de los dos archivos, sin cambios. `comprobar-premisas` y `comprobar-deuda -Rama`, sin hallazgos. SimCli, semilla 1, día 1 12:00: `85950f9b58720786`, igual que la referencia (la clase aún no está montada; la ejecución se paró tras ese punto).

**Arreglos de la revisión previa** (2026-12-26):
- Mínimo frente a producto con la humedad (`Target_DryAndShaded_IsTheLeastOfBothAndNotTheirProduct`): el código ya era correcto, así que el fallo se comprobó cambiando `Target` a `moisture * Math.Min(soil, light)` (Expected 0,4, Actual 0,28) y deshaciéndolo.
- Exponenciales fuera de la celda (`Over_DailyStep_LeavesWhatEachRateDoesNotCover`): con `HerbDecay.Over` devolviendo el valor por defecto, Expected 0,737581, Actual 0 (y fallan CA-17 y CA-18). La referencia del test estaba mal redondeada y se corrigió en `5768e07b` (0,737584 y 0,833080).
- Verde (commit `810bafeb`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2492 pasan; Simulation 9774 pasan y 1 omitido; 0 fallan.

## Revisión de código
Fecha: 2026-12-25 · Veredicto: APPROVED (autorrevisión; falta la independiente antes de integrar) · Archivos: `HerbaceousGrowth.cs`, `HerbaceousGrowthTests.cs`
Sin hallazgos con consecuencia: F8 tal como está escrita, `DetMath.Exp`, sin valores de diseño en el código, test antes que implementación.

## Dependencias
- Depende de: 002, 004.
- Desbloquea: 027, 028.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
