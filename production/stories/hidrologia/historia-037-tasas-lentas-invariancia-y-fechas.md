# Historia 037: Tasas lentas: invariancia por proceso, primer día y fechas del cierre

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a la [033a](historia-033a-cierre-del-dia-y-montaje-del-suelo.md) (r795, 2026-12-25; 2 archivos de producción contados contra `63ec7d7e`)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-037-tasas-lentas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: la 033a integrada (la carpeta `src/Simulation/Water/` ya está autorizada).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0, reglas 16 y 17; `partida/tiempo`, reglas 3, 4 y 12
**Pruebas**: `pruebas.md` (en borrador), CA-28, CA-28c, CA-31, CA-32
**Requisitos**: TR-agua-007, TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D5, D12; ADR-0002 (aprobado)
**Resumen del ADR**: las tasas lentas integran el tiempo transcurrido, así que no dependen de `dias_por_estacion`.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-28: cubo, acuífero y celda con lámina aislados, con 10, 15 y 90 días por estación, se apartan de la referencia convergida como mucho `tolerancia_balance_frac`; la lluvia y la entrada del río son idénticas.
- [ ] CA-28c: la evaporación de la charca cumple la tolerancia de CA-28 con 90 días. Con 10 y 15 (decisión del usuario, 2026-12-01) el test pasa si cumple la tolerancia o si no supera la excepción documentada (0,032 con 10 días, 0,026 con 15); el error medido se anota en «Evidencias» para el criterio 9 de ADR-0013. (r53: concretado para que sea comprobable)
- [ ] CA-31: el asentamiento con factor 6,0875 usa el caudal de primavera × 6,0875 desde su primer día; el primer día de la partida aplica (24 − `hora_inicio_h`) / 24 de las tasas lentas y su tormenta entera.
- [ ] CA-32: al cerrar el último día de primavera, la evaporación y la lluvia son de primavera y el primer paso siguiente lleva el caudal de verano; al cerrar el invierno, el tipo de año que se cierra.

## Notas de implementación
- Es sobre todo prueba de lo hecho en 009, 010, 014, 022 y 033a; un fallo se corrige en la pieza y, si no cabe, se consulta.
- (r53) Manifiesto 2026-12-12b: los datos por día de juego llevan `"x-clock": "game_day"` y no se multiplican por `factor_calendario`; CA-28 lo pone a prueba.
- El piso del test depende de la pregunta abierta 4 de la especificación: `[confirmada por el usuario, 2026-12-16: 5 mm, como CA-28c]`.

## Fuera de alcance
- Calibrar tasas o tolerancias de `data/`. CA-28b (valle entero, TD-435). Hash y guardado (033b). La foto de H (034a, 034b) y la GPU (039a a 039c).

## Archivos
- src/Simulation/Water/WaterSettlingRun.cs
- src/Simulation/Water/WaterProcesses.cs
- tests/Simulation.Tests/Water/SlowRateInvarianceTests.cs (nuevo)
- tests/Simulation.Tests/Water/SeasonBoundaryTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 009, 010, 012, 014, 022, 033a.
- Conflictos: no comparte archivos con hidrología 033e ni 039d, vegetación 034 ni render 042.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
