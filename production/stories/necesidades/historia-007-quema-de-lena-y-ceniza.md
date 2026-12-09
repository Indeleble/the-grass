# Historia 007: Quema de leña y ceniza

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/necesidades-007-quema-de-lena-y-ceniza
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: —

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
- [ ] CA-11: GIVEN calor 40 y leña libre WHEN quema THEN salen 0,01 m³ (el tope `m3_max_quema`), entran 0,0002 m³ de ceniza en la misma operación y el calor vale 100; con calor 39,9 o 10 salen igualmente 0,01 m³; la ceniza queda en un montón en la celda libre más cercana.
- [ ] CA-72 y CA-73: GIVEN un colono con plaza a las 20:00 (velada, desgaste desactivado) WHEN corre la velada THEN `calor_noche_pendiente` vale 33,6 (o 96 con −10 °C), el fuego de la noche se sirve aunque el calor valga 100 (en tres quemas de 0,01, 0,01 y 0,006 m³ en el segundo caso), y entre las 22:00 y las 06:00 el calor no baja.
- [ ] CA-65: GIVEN `manana` con calor 10 y un primer servicio que termina a las 07:20 (franja abierta) WHEN termina THEN hay una segunda quema de 0,005 m³; si termina a las 07:30 (cerrada) no hay segunda.
- [ ] CA-93, CA-33: GIVEN 1 m³ de leña quemada WHEN se aplica el comando THEN salen 1 m³, entran 0,02 m³ de ceniza (12 kg) y salen 588 kg de tipo devuelto en forma `atmosfera`; entradas − salidas = existencias + tránsito + obras + sueltas.
- [ ] CA-32, CA-91: GIVEN 12 colonos con plaza y 3 °C quince noches (o un día con `k` real) THEN la leña consumida más la variación del calor/6.000 vale 3,024 m³ (4,536 al raso); con `k` la leña retirada es 0,0168 × k.
- [ ] CA-47: GIVEN un `combustible` de mod de 12.000 puntos/unidad WHEN el calor vale 40 THEN quema min(0,01; 60/12.000) = 0,005 m³ y el calor pasa a 100.
- [ ] Determinismo: sin azar.
- [ ] Rendimiento: O(colonos con calor pendiente) por franja.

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
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 003, 006; recursos-y-materiales (épica: comando de quemar y masa)
- Desbloquea: 009, 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
