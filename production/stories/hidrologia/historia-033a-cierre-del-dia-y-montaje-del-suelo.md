# Historia 033a: Cierre del día de la humedad y el acuífero, y montaje del suelo

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-033a-cierre-y-montaje-del-suelo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
Parte de la [033](historia-033-cierre-del-dia-de-la-humedad-hash-y-guardado.md).
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0, F3, F5
**Pruebas**: `pruebas.md` (en borrador), CA-44
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D6; ADR-0002 (aprobado); ADR-0029 (aprobado), D1, D3, D4
**Resumen del ADR**: el cierre del día suma la percolación por tramo, actualiza el acuífero y reparte la descarga como caudal durante el día siguiente. Todo lo que corre en un paso es un `IStepProcess` que registra la raíz.
**Versión del ADR**: ADR-0013 2026-12-01 · ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-44 en un mundo de prueba: la percolación del día (sumas por trozo del solver, 032b) entra en su tramo al cierre; el factor del tramo, fijado con el hueco de ese cierre, viaja en la entrada de los pasos del día siguiente y escala su percolación; si aun así ΣP supera el hueco, el exceso sale ese mismo día como descarga; la descarga sale como un aporte igual en cada paso del día siguiente, con resto por tramo; V nunca pasa de V_max ni se pierde agua.
- [ ] **Quién monta el suelo:** `SessionWater.Mount` construye `SoilLayers` con el terreno de la partida, los sustratos y el espesor de `data/`, y se lo da a `WaterSimulation`, que pide los subpasos al calendario de la 022 y mete capas, subpaso, factores y lluvia de tormenta en la entrada del paso. SimCli y `Game` usan esa misma raíz (ADR-0029 D1), así que el soak ejercita la humedad desde esta historia.
- [ ] Test sobre la raíz real: tras un día con la gemela y una semilla fija, ha cambiado el agua del suelo de alguna celda y se ha ejecutado el cierre. Si se añade un proceso o una arista, se actualiza la lista dorada de orden (ADR-0029 D3).
- [ ] Con el suelo montado, la lluvia uniforme de `StormRain.At` deja de sumarse: la tormenta entra una sola vez, por la vía de la 032b (test de balance del día de tormenta).
- [ ] **Con el solver de GPU**, que hasta la 039c declara que no ejecuta la humedad (032b): la raíz no monta `SoilLayers` ni el cierre de humedad, `StormRain.At` sigue como hoy y la partida da lo mismo que antes de esta historia. (`RiverlessWaterSolver` ya reenvía esa declaración y las sumas del solver interior: 032b, y la GPU rechaza el trabajo de suelo que le llegue.) `[PREGUNTA: aplicada la recomendada: una partida con agua en GPU no tiene humedad hasta la 039c, en vez de correrla en CPU aparte]`

## Notas de implementación
- El montaje en la raíz sigue a montaje 018, que dice que cada sistema amplía `SessionWater`.
- El acuífero (023) recibe la línea central del cauce como argumento. Antes del primer test se comprueba de dónde la saca la raíz; si la petición de la partida no la trae, se para y se consulta.
- Entre esta historia y la 033b el estado del suelo no está en el hash ni en el guardado: el soak de esta historia es sin guardar y cargar.

- **ET0** (decisión del usuario, 2026-12-24): [vegetación 034](../vegetacion/historia-034-evaporacion-por-estacion.md) deja en `SessionWater` los cuatro valores provisionales por estación; esta historia mete en cada subpaso la de la fecha de su paso, dentro de los archivos ya listados.
- **Bloqueo comprobado el 2026-12-24:** `InitialTerrain` e `InitialStaticWater` entregan celdas del cauce, no su línea ordenada (`AquiferReaches` pide al menos dos puntos). La generación la tiene (`skeleton.Channel.Line`) y no la pasa. Ya tiene historia: [generación 037](../generacion-del-mapa/historia-037-linea-central-del-cauce.md) deja la línea en `Request.Terrain.StaticWater.ChannelLine`.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: cierre del día de humedad y acuífero ≤ 5 ms a 4 km en la máquina de referencia de agua-nucleo §10, sin recorrer celdas (solo trozos y tramos); se mide también SoilLayers.Refresh sin cambios en el terreno (revisión de la 017), ≤ 1 ms por paso. Valor propuesto para data/water/core/core.jsonc como soil_day_close_budget_ms = 5; se anota en Evidencias, la clave no se añade hasta que algo la lea.]`

## Fuera de alcance
- Hash y guardado (033b). Foto de H (034a, 034b). Estados por celda (025). GPU (039a a 039c).

## Archivos
- src/Simulation/Water/SoilDayClose.cs (nuevo)
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterProcesses.cs
- src/Simulation/Water/WaterSources.cs
- src/Simulation/Session/SessionWater.cs
- Test: tests/Simulation.Tests/Water/SoilDayCloseTests.cs (nuevo) y tests de `Session`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 015, 022, 023, 032b, 056; montaje 018; vegetación 034 (ET0); [generación 037](../generacion-del-mapa/historia-037-linea-central-del-cauce.md) (línea central del cauce).
- Desbloquea: 033b, 034b, 037.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
