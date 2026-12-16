# Historia 010b-2b: Previsión de las horas de amontonar el sobrante

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r103-tierra
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Origen**: partición de la historia 010b-2 (D53 y D54, `production/informes/decisiones-2026-12-12.md`).
**Condición previa**: reclamar `src/Simulation/World/Terraforming/` y su carpeta de tests.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4, 5 y 11
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-69a (la parte del automático)
**Requisitos**: TR-terra-002
**ADR**: ADR-0006 y ADR-0008 (estado: aprobado); ADR-0003 (estado: aprobado)
**Resumen del ADR**: el acopio es una entidad con huella y un sitio de recursos.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cercanía en línea recta y empate por identificador.
- Prohibido: dejar tierra en un acopio con agua.
- Límite: `stockpile_capacity_m3`.
**Comprobado en el código (2026-12-13)**: el trabajo de cada tramo lo fija `WorkOrderValidation.Definition` al evaluar el plano, así que prever las horas ahí no toca `Segments` ni `WorkOrders`. Ningún código de producción construye aún `WorkOrderValidation` (solo los tests): su parámetro nuevo no toca la raíz.

## Criterios de aceptación
- [x] CA-69a (automático, D53): al evaluar y confirmar el encargo, el tramo que creará un acopio automático ya suma `stockpile_preparation_h`, y el total del encargo las incluye. — `StockpileSurplusForecastTests`: `Evaluate_ACutWithNowhere…, Confirm_TheTotalOfTheOrder…, Automatics_…, …WillNotReceive…`

## Notas de implementación
- La previsión cuenta el volumen cortado contra el hueco libre de los acopios que pueden recibir al confirmar.
- `[PREGUNTA: aplicada la recomendada]` La previsión no se corrige después: si al terminar el tramo hace falta un automático que no se previó (otro encargo llenó el hueco, o llegó el agua), se crea igualmente sin sumar horas; si sobra, las horas se quedan.

## Fuera de alcance
- El reparto y el automático (010b-2a). Reservas (011).

## Archivos
- src/Simulation/World/Terraforming/StockpileSurplus.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs (depende de `ISurplusForecast`)
- tests/Simulation.Tests/World/Terraforming/StockpileSurplusForecastTests.cs

2 archivos de 6, sin contar el de test. Si no cabe, se para y se consulta.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `~Terraforming` con la previsión devolviendo ceros: fallan 9 casos de `StockpileSurplusForecastTests` porque faltan las horas o los acopios previstos; 256 pasan.
**Verde final** (lo rellena /dev-story): rápidas de la solución, 7106 + 1231 pasan; lentas de `World` y de `Resources` en verde; `dotnet format --verify-no-changes` limpio. SimCli no construye el validador de encargos: su hash no cambia (sin soak).

## Dependencias
- Depende de: production/stories/terraformacion/historia-010b-2a-sobrante-y-acopio-automatico.md (implementada) y production/stories/terraformacion/historia-007-confirmar-y-validez.md (implementada)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Desviaciones y decisiones propias
- `[PREGUNTA: aplicada la recomendada]` La previsión no descuenta lo que otros encargos sin terminar van a dejar en los mismos acopios.
- `[PREGUNTA: aplicada la recomendada]` Si un tramo llena varios automáticos, suma la preparación de cada uno.
- La prueba estructural de CA-93a (`Validation_ReadsNothingOfTheWater`) admite ahora `ISurplusForecast`: la previsión cambia las horas (un acopio con agua no recibe), nunca la validez.
- `WorkOrderValidation` recibe 5 parámetros: son sus cinco fuentes de lectura.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED · Archivos: `StockpileSurplus.cs`, `WorkOrderValidation.cs`, tests. Revisión de la propia sesión.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
