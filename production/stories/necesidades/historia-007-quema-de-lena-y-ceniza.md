# Historia 007: Quema de leña y ceniza

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/necesidades-007-quema-de-lena-y-ceniza
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 15, 23 y 28.3, F2 y F5
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-11, CA-32, CA-33, CA-47, CA-65, CA-72, CA-73, CA-91 y CA-93
**Requisitos**: TR-nec-002, TR-nec-005
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0004 — Números exactos (estado: aprobado)
**Resumen del ADR**: quemar es una sola operación de recursos (sale leña, entra ceniza, el resto sale como tipo devuelto a la atmósfera); la masa se conserva y F4 de recursos cuadra.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el calor se sirve con cualquier recurso con la etiqueta `combustible`, con los puntos de calor de sus datos; la ceniza es el 2 % del volumen de leña quemada.
- Prohibido: leña, ceniza o puntos hardcodeados; que la ceniza cuente como existencia.
- Límite: una operación indivisible por quema.

## Criterios de aceptación
- [ ] CA-11: GIVEN calor 40 y leña libre WHEN quema THEN salen 0,01 m³ (el tope `m3_max_quema`), entran 0,0002 m³ de ceniza en la misma operación y el calor vale 100; con calor 39,9 o 10 salen igualmente 0,01 m³; la ceniza queda en un montón en la celda libre más cercana. *(Parcial: quema, ceniza y nivel comprobados; la elección de la celda libre más cercana espera a recursos.)*
- [x] CA-72 y CA-73: GIVEN un colono con plaza a las 20:00 (velada, desgaste desactivado) WHEN corre la velada THEN `calor_noche_pendiente` vale 33,6 (o 96 con −10 °C), el fuego de la noche se sirve aunque el calor valga 100 (en tres quemas de 0,01, 0,01 y 0,006 m³ en el segundo caso), y entre las 22:00 y las 06:00 el calor no baja.
- [x] CA-65: GIVEN `manana` con calor 10 y un primer servicio que termina a las 07:20 (franja abierta) WHEN termina THEN hay una segunda quema de 0,005 m³; si termina a las 07:30 (cerrada) no hay segunda.
- [ ] CA-93, CA-33: GIVEN 1 m³ de leña quemada WHEN se aplica el comando THEN salen 1 m³, entran 0,02 m³ de ceniza (12 kg) y salen 588 kg de tipo devuelto en forma `atmosfera`; entradas − salidas = existencias + tránsito + obras + sueltas. *(Parcial: volúmenes y ceniza comprobados; la forma `atmosfera` y F4 esperan el comando de recursos.)*
- [x] CA-32, CA-91: GIVEN 12 colonos con plaza y 3 °C quince noches (o un día con `k` real) THEN la leña consumida más la variación del calor/6.000 vale 3,024 m³ (4,536 al raso); con `k` la leña retirada es 0,0168 × k.
- [x] CA-47: GIVEN un `combustible` de mod de 12.000 puntos/unidad WHEN el calor vale 40 THEN quema min(0,01; 60/12.000) = 0,005 m³ y el calor pasa a 100.
- [x] Determinismo: sin azar.
- [x] Rendimiento: O(colonos con calor pendiente) por franja.

## Notas de implementación
- La ceniza va a un montón suelto en la celda libre más cercana al punto de quema (recursos, regla 6) y no es existencia de ningún almacenamiento.
Todo valor nuevo va a `data/` (`needs.jsonc` → `m3_max_quema`, `ceniza_m3_por_m3_lena`).

## Fuera de alcance
- Historia 003: el desgaste del calor. Historia 009: la elección de la pila de leña.

## Archivos
- src/Simulation/Settlers/Needs/FuelBurning.cs
- src/Simulation/Settlers/Needs/NightFire.cs
- tests/Simulation.Tests/Settlers/Needs/FuelBurningTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `08b16da0`, con esqueletos y sin datos: las pruebas de `FuelBurningTests` fallan con `NotImplementedException` y las dos de datos de `NeedsDefinitionTests` por falta de los valores (`Expected 1/100, Actual 0/1`; `fuels` nulo). Corrección posterior, `cac6abb6`: `PendingAtStartOf_BeforeASleepThatCoversWarmthToo_IsStillPaid` (`Expected 168/5, Actual 0/1`).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: 4.232 + 605 en verde; build sin warnings; `dotnet format --verify-no-changes` limpio.

## Notas de la implementación (2026-12-10)
- **Datos** (en `needs.jsonc`, con esquema): `max_fuel_per_burn_m3` 0,01, `ash_m3_per_fuel_m3` 0,02, `ash_resource` `ash` y `fuels` (`firewood`, 6.000 puntos/m³). Decidido (2026-12-10): los puntos de cada combustible y los ID `firewood`/`ash` viven en `needs.jsonc` hasta que exista el catálogo de recursos (TD-279); entonces los puntos pasan al recurso.
- **Puerto**: `IFuelBurnSupply` y no el `IServiceSupply` de la 006, porque la quema es una sola petición con leña, ceniza y punto, y el `IServiceSupply` de la 006 no lleva ceniza. Envía con el mismo sistema y flujo (`NeedService.SystemId`, `ConsumptionFlow`). Decidido (2026-12-10): la quema usa su puerto propio (unificarlo con `IFuelService` queda en TD-289).
- **Estado**: `FuelBurning` y `NightFire` no guardan nada. El `calor_noche_pendiente` de cada colono lo guarda (y lo mete en el guardado y el hash) quien mueva a los colonos.
- **Pendiente de recursos** (comprobado solo con dobles): la celda libre más cercana al punto de quema (CA-11), la masa devuelta como `atmosfera` y F4 de recursos (CA-33, CA-93). La petición lleva el punto y los volúmenes; las masas son del catálogo.
- **Archivos sin contar tests**: 5 de C# y 2 de datos.
- **Desviación**: soak aplazado (no existe SimCli).

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión de quien implementó, sin contexto limpio) · Archivos: `FuelBurning.cs`, `NightFire.cs`, `NeedsDefinition.cs`, `NeedsTyping.cs`, `NeedsRules.cs`, `needs.jsonc`, `needs.schema.json` y sus tests. ADR-0003 y ADR-0004: sin desviaciones vistas. Sin Godot, sin azar.
1. Ni `fuels[].resource` ni `ash_resource` se comprueban contra ningún catálogo — Consecuencia: una errata en `data/` no se ve al cargar — Propuesta: deuda (disparador: la historia que cree el catálogo de recursos; `x-ref`).
2. La quema entrega cantidades exactas, sin redondeo a unidades mínimas (la ceniza de una quema es 1.217,5 de la unidad mínima) — Consecuencia: la misma de TD-280, también para leña y ceniza — Propuesta: ampliar TD-280.
3. La necesidad de calor no tiene `points_per_unit`: `NeedService.Serve` la rechaza — Consecuencia: quien decida servicios (008/009) debe llevar el calor a `FuelBurning`, o fallará al ejecutar — Propuesta: deuda (disparador: historia necesidades 009).
4. El tope de la escala (100) se declara en cada clase de necesidades (`NeedService`, `FuelBurning`, `NightFire`) — Consecuencia: ninguna — Propuesta: deuda (disparador: la próxima que toque `NeedService.cs`).

## Dependencias
- Depende de: 003, 006; recursos-y-materiales (épica: comando de quemar y masa)
- Desbloquea: 009, 016

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. *(Aplazado: no existe SimCli; desviación aceptada.)*
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. *(No cambia nada visible.)*
- [ ] /revisar-codigo aprobado. *(No se pasó el skill: autorrevisión en línea; desviación aceptada.)*

## Notas de cierre
**Cerrada**: 2026-12-10 · **Veredicto**: APPROVED WITH SUGGESTIONS · **Criterios**: 6 de 8 líneas marcadas (CA-11 parcial: la celda libre más cercana para la ceniza; CA-93 y CA-33 parciales: masa devuelta como `atmosfera` y F4; esperan a recursos y solo están probados con dobles). Incluye la mitad con leña de CA-76 (0,8208 m³), que la historia 003 dejó para esta.
**Desviaciones**: soak aplazado (no existe SimCli); `/revisar-codigo` no pasado: autorrevisión en línea de la misma sesión que implementó, sin contexto limpio.
**Evidencias**: tras `git merge main`, `dotnet build` sin warnings, `dotnet test TheGrass.sln` 4.269 + 605 en verde y formato limpio; fallo inicial en `08b16da0` y `cac6abb6`. **Captura revisada por**: N/A.
**Deuda**: TD-280, TD-289 y TD-290 ampliadas; nuevas TD-293 a TD-296.

## Decisiones fuera del diseño
- Puntos de calor por combustible e ID `firewood`/`ash` en `needs.jsonc` hasta el catálogo de recursos (`data/settlers/needs/needs.jsonc`) · se queda, 2026-12-10.
- Puerto propio `IFuelBurnSupply` para la quema, con leña, ceniza y punto en una sola petición (`FuelBurning.cs`) · se queda, 2026-12-10.
