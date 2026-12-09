# Historia 003: Calor, frío y refugio (F4)

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/necesidades-003-calor-frio-y-refugio
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 4, 15 y F4, casos 11, 12 y 17
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-08, CA-09, CA-10, CA-44, CA-74, CA-76, CA-79 y CA-100
**Requisitos**: TR-nec-001, TR-nec-002
**ADR**: ADR-0004 — Números exactos (estado: aprobado); ADR-0023 — Microclima por celda (estado: aprobado)
**Resumen del ADR**: el frío del día sale de la mínima de la celda de microclima del hogar, sin interpolar; las cantidades en enteros exactos.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el frío del día se calcula una vez por colono y día con la `Tmin_hogar` de su celda; aritmética exacta.
- Prohibido: leer el clima por tick; temperatura hardcodeada.
- Límite: O(N) por día.

## Criterios de aceptación
- [ ] CA-08 y CA-09: GIVEN un colono con plaza y `Tmin_hogar` 3 °C WHEN pasa 1 h despierto THEN el calor baja 4,2; con 10 °C o más no baja; con 9 °C baja 0,6.
- [ ] CA-10: GIVEN un colono sin plaza WHEN pasa 1 h despierto con 3 °C THEN baja 6,3; con −5 °C, 13,5.
- [ ] CA-44: GIVEN `Tmin_hogar` −10 °C con plaza y calor 100 a las 06:00 WHEN pasan 500 pasos sin servirse THEN llega a 0 (12 puntos por hora).
- [ ] CA-74 y CA-79: GIVEN 10 °C o más (también 12 °C) WHEN pasa un día o 30 días sin leña THEN no hay pendiente nocturno, el calor vale 100, no hay avisos ni horas de agotamiento ni muerte.
- [ ] CA-76: GIVEN 12 colonos al raso con 6,2 °C y 1 m³ de leña WHEN pasan 5 días THEN la leña consumida más Σ(nivel_inicial − nivel_final)/6.000 vale 0,8208 m³; sin leña, el calor llega a 0 en el paso 2.235.
- [ ] CA-100: GIVEN dos hogares en la misma celda de microclima y un tercero en la vecina WHEN se calcula el frío THEN los dos primeros usan la misma `Tmin_hogar` y el tercero la de su celda.
- [ ] Determinismo: sin azar; mismo resultado en cualquier orden.
- [ ] Rendimiento: O(N) por día.

## Notas de implementación
- La temperatura mínima es una entrada del arnés (doble de clima) hasta que exista la épica del clima.
Todo valor nuevo va a `data/` (`needs.jsonc` → `factor_calor_al_raso`, `calor_pts_por_grado_h`, umbral de frío).

## Fuera de alcance
- Historia 007: la quema de leña y el fuego de la noche.

## Archivos
- src/Simulation/Settlers/Needs/WarmthWear.cs
- src/Simulation/Settlers/Needs/IHomeColdSource.cs
- tests/Simulation.Tests/Settlers/Needs/WarmthWearTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 001, 002
- Desbloquea: 007, 012

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
