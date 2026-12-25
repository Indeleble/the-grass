# Revisión previa de `sesion/r781-fichas-agua-hierba` (r784, 2026-12-25)

Diff `main...sesion/r781-fichas-agua-hierba` (`f7769859`, solo fichas), contrastado con el código, ADR-0013 e hidrología. Sin `dotnet`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Repaso de `27fe09b9` (solo lo cambiado)
- H1 cerrado: la 033d recalcula las caras al cambiar los muros en pie, con casos de muro de subida 0 y de demolición; la 033a lo exige sobre el cableado real. `ClosedFaces.CloseAround` cierra la celda del muro sea cual sea la subida.
- H2 cerrado: en `vegetacion/` y en las 033a, 033b, 034a y 034b ya no queda ninguna referencia a la 039c.
- H3 cerrado: `hydrology.daily` (fase 3, `DayClose`) en la 033d, con la 033a registrándolo; `WaterProcesses.cs` ya estaba entre sus archivos.

## Hallazgos (primera pasada, cerrados)

**H1 · serio · un muro terminado nunca cambia las caras cerradas.**
`hidrologia/historia-033d-…md:24` («las caras no se recalculan en un paso sin trozos sucios») y `historia-033a-…md:24` («un muro o un corte terminados cambian las caras en el paso siguiente»).
Los trozos sucios del suelo salen de `TerrainLayerGroup.Column` (`SoilLayers.cs:99`). Terminar o demoler un muro solo hace `ObstacleRise` (`ApplySegmentHandler.cs:194-211`), que marca `Relief` (`TerrainGrid.cs:160-167`). Con la coronación a ras de suelo ni eso: la subida es 0 y no marca nada.
Escenario: se termina una presa sin cortar terreno y la humedad sigue cruzándola (regla 15); la 033a no puede cumplir su criterio con la 033d como está.
Arreglo: en la 033d, recalcular también cuando cambien los muros en pie (la lista de `StandingWall`, no la versión del terreno), con un caso de muro de subida 0 y otro de demolición.

**H2 · medio · dependencias que siguen apuntando a la 039c, que ya no activa la humedad.**
`vegetacion/historia-039-…md:4` y `:50` dependen de hidrología 039c; `historia-021-…md:27` e `historia-024-…md:37` dicen «hasta 039c». La activación pasa a la 039e (que ya declara «Desbloquea: vegetación 039»).
Escenario: vegetación 039 se reparte con la 039c hecha y mide el valle verde en una partida con GPU sin humedad.
Arreglo: cambiar las cuatro referencias a 039e.

**H3 · medio · el cierre del acuífero queda fuera de la fase 3.**
`historia-033d-…md:27-28`: se cierra «en el paso que cierra el día, y en su frontera» y «no se añade ningún proceso». `WaterProcesses` no tiene ningún proceso de fase 3 en ese paso (solo fase 2 y `water.cell_states`, diferido). ADR-0013 (D2 y diagrama) y F0 de hidrología ponen el acuífero en la fase 3 de p, antes de suelo y vegetación; la 033a original recordaba además que todo lo que corre en un paso es un `IStepProcess`.
Arreglo: proceso diario en la fase 3, con la lista dorada actualizada (cabe en `WaterProcesses.cs`); o `[PREGUNTA]` explícita y propagación al ADR si se quiere en fase 2.

## Comprobado sin hallazgo
- Recuentos de archivos de 033a-e, 034a-d, 035, 039a-e y vegetación 027-029: cuadran con el código; ninguno pasa de 5.
- Particiones: los criterios de las 033a, 034a, 034b y 039c originales siguen en alguna hija. El cambio «mismo hash» por «misma suma» de la 034b es correcto (la foto entra ahora en el hash). La nota de memoria de la 027 ya está en la épica de vegetación.
- Tomar las sumas en p (033d) da lo mismo que en p − R_h: con los N actuales (≤ 37) no hay subpasos entre ambos.
- `radio_orilla_m` existe como `bank_radius_m`.

## Para la principal (no cuenta como hallazgo)
- Al hacer la 033a, si la partida de `SessionFixture` monta el suelo, también cambia la lista de `ProcessOrderGoldenTests` (test, no cuenta para el límite de archivos).
- Las tablas de `epics/hidrologia.md` y `epics/vegetacion.md` no recogen 033c-e, 034c-d ni 039d-e, y dan 033a, 034b y 039c por `Lista`.
- La humedad de partida de la 033a (`[PREGUNTA]` con recomendada) se aparta de la regla 16 («se simula durante el asentamiento»): si se acepta, pide `/propagate-design-change`.
