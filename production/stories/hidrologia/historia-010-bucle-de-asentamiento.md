# Historia 010: Bucle de asentamiento y convergencia

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r67-hidrologia
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 16
**Pruebas**: `pruebas.md` (en borrador), CA-21a, CA-21b, CA-21c, CA-21f
**Requisitos**: TR-agua-010
**ADR**: ADR-0001 — Método del agua (aprobado), D12
**Resumen del ADR**: después del no explícito, unos días del solver; su número, en datos y dentro de los 60 s.
**Versión del ADR**: 2026-11-29
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: días de juego sin escalar.
- Prohibido: depender del reloj real para decidir cuántos días.
- Límite: el máximo de días es un dato.

## Criterios de aceptación
- [x] CA-21a: termina al cumplirse `dias_estables_asentamiento` días seguidos con variación del volumen < máx(`umbral_asentamiento_frac_dia` × volumen, `umbral_asentamiento_min_m3`).
- [x] CA-21b y CA-21f: con un doble que no converge termina a `dias_max_asentamiento` días de juego, con factor 1 y 6,0875; un día que no cumple pone el contador a 0.
- [x] CA-21c: sin agua termina por el mínimo absoluto.
- [x] Informa de cuántos días corrió y de si convergió.

## Notas de implementación
- El bucle recibe una interfaz «simula un día y dame el volumen»; la implementa la gemela y, en los tests, un doble. Los parámetros llegan en un registro (sus datos, historia 011).
- Los días que de verdad caben en los 60 s se fijan midiendo con ventana (`[PREGUNTA]` de ADR-0009): el tope de datos por defecto es el de la especificación.

## Fuera de alcance
- 009: el arranque no explícito. Nivel de crecida (028).

## Archivos
- src/Simulation/Water/WaterSettlingRun.cs
- src/Simulation/Water/IWaterSettlingDay.cs
- tests/Simulation.Tests/Water/WaterSettlingRunTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
```
dotnet test TheGrass.sln --filter "FullyQualifiedName~WaterSettlingRunTests"
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Water.WaterSettlingRun.Run(IWaterSettlingDay day, HydrologySettlementParameters parameters)
Con error! - Con error: 14, Superado: 0, Omitido: 0, Total: 14
```
**Verde final** (lo rellena /dev-story):
```
dotnet build TheGrass.sln                     -> 0 advertencias, 0 errores
dotnet format TheGrass.sln --verify-no-changes -> sin cambios
dotnet test TheGrass.sln                      -> Presentation 1119/1119, Simulation 7423/7423 (WaterSettlingRunTests: 14)
```
Sin soak ni ejecución de SimCli: el bucle no se llama todavía desde ninguna partida.

**Cobertura de los criterios** (`WaterSettlingRunTests`; todos con un doble del día, no con un mapa):
- CA-21a: `It_ends_at_the_close_of_the_day_that_completes_the_stable_days`, `A_day_is_stable_only_when_it_varies_less_than_the_threshold`.
- CA-21b: `A_valley_that_never_converges_stops_after_the_maximum_of_game_days`.
- CA-21f: `A_day_over_the_threshold_puts_the_count_of_stable_days_back_to_zero`.
- CA-21c: `A_valley_without_water_converges_by_the_absolute_minimum`.
- Informe: todos, y `Converging_on_the_last_day_allowed_counts_as_converged`.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] El primer día nunca cuenta como estable: CA-21a compara «el cierre de un día de juego y el siguiente», y el estado de partida de la 009 no es un cierre. Sin agua y con 5 días estables, termina el día 6.
- [PREGUNTA: aplicada la recomendada] El «volumen» del umbral relativo es el del cierre del día que se evalúa, no el del anterior.
- El día entrega el volumen como entero en unidades de 0,1 L (ADR-0001) y la comparación es exacta, sin coma flotante.
- `IWaterSettlingDay`, `WaterSettlingRun` y `WaterSettlingResult` son `internal`, como `WaterSettlingStart`.

## Desviaciones
- Dependencias 002 y 011 en `Implementada`, no en `Hecha`.
- Los GIVEN de CA-21a, CA-21c y CA-21f hablan de un mapa (a mano o sin agua); aquí se prueban sobre el doble que prevén las notas de implementación. Falta repetirlos con el día real.
- El `factor_calendario` de CA-21b y CA-21f no entra en el bucle: el test solo muestra que se cuentan llamadas diarias. Que un día de juego aplique el factor es cosa del día real y está sin probar.
- Rama `sesion/r67-hidrologia` en lugar de `historia/…` (sesión en paralelo).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `WaterSettlingRun.cs`, `IWaterSettlingDay.cs`, `WaterSettlingRunTests.cs` · Revisó la misma sesión que implementó.
1. Ningún tipo implementa `IWaterSettlingDay` fuera del test y la historia no asigna quién lo hace (agua del suelo y acuífero incluidos) — Consecuencia: el asentamiento no corre en la partida y CA-21a, c y f siguen sin verificar sobre un mapa, ni el factor de CA-21b y f — Propuesta: deuda (disparador: generacion-del-mapa 021; asignarle el día real y esas pruebas).

## Dependencias
- Depende de: production/stories/hidrologia/historia-002-estado-y-contratos.md; historia-011-datos-de-hidrologia.md (la implementación real del día usa la historia 008)
- Desbloquea: production/stories/generacion-del-mapa/historia-021-asentamiento-del-agua.md (con la 009); historia 028 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
