# Historia 036: Saldo de agua del valle de extremo a extremo

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-036-saldo-del-valle
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 2 a 13 y 16
**Pruebas**: `pruebas.md` (en borrador), CA-02a, CA-02b, CA-06b, CA-20c
**Requisitos**: TR-agua-007
**ADR**: ADR-0001, ADR-0013, ADR-0020 (D7, D8) (aprobados)
**Resumen del ADR**: el agua se cuenta en enteros; ningún compartimento crea ni pierde agua.
**Versión del ADR**: ADR-0001 2026-11-29 · ADR-0013 2026-12-01 · ADR-0020 2026-12-03 (con sus notas)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-02a: mapa a mano con río, lluvia, evaporación, plantas (doble), acuífero, extracciones y aportes, en año normal, seco y húmedo: entradas − salidas − cambio = 0 cada día.
- [ ] CA-02b: el saldo cierra por separado en superficie, suelo y acuífero con sus transferencias.
- [ ] CA-06b: la lluvia total de un año es idéntica con y sin vegetación y con y sin cotas editadas.
- [ ] CA-20c: en un cauce de grava con poca entrada y acuífero vacío, a lo largo de un verano, lo que pierde el lecho entra en el acuífero de su tramo (± ε_v). (r53: «puede quedar cortado» no se comprueba así) El mapa del test se elige para que el tramo de aguas abajo quede cortado (027) antes de acabar el verano, y se comprueba que lo está.

## Notas de implementación
- `WaterBalance` junta lo que ya cuenta cada pieza; es diagnóstico, no estado. Lo reutiliza el soak (CA-25).
- Un balance que no cierra es un fallo de la pieza que lo pierde: se anota y se consulta, no se corrige aquí.

## Fuera de alcance
- Corregir una pieza que pierda agua (se anota y se consulta). El soak largo (CA-25). Plantas reales (aquí, un doble). La GPU. Mostrar el saldo al jugador.

## Archivos
- src/Simulation/Water/WaterBalance.cs (nuevo)
- src/Simulation/Water/WaterSimulation.cs
- tests/Simulation.Tests/Water/ValleyWaterBalanceTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 007, 013, 014, 021, 024, 027, 033b (y con ella 018, 020, 023, 032a, 032b y 033a).

## Criterio añadido por la revisión r354 (2026-12-19, m4)
- [ ] CA-H036-R1: el saldo de agua del valle y su resumen cuentan también `SoilWater.Remainders` (fracción de lámina) y `PendingRain`, que son agua superficial fuera de `WaterState`; test: el saldo cierra con lluvia pendiente y restos de lámina.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Deuda que recoge
- TD-452: el resumen del paso informa de la lluvia caída, para que el saldo no la recalcule fuera del solver.
