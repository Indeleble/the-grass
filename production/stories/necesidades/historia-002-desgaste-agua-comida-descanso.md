# Historia 002: Desgaste de agua, comida y descanso (F1)

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/necesidades-002-desgaste-agua-comida-descanso
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), regla 3 y F1
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-02, CA-03, CA-04, CA-05 y CA-14
**Requisitos**: TR-nec-001, TR-nec-002
**ADR**: ADR-0004 — Números exactos (estado: aprobado); ADR-0002 — Bucle, fases, orden y hash (estado: aprobado)
**Resumen del ADR**: cantidades y niveles pequeños con sumas durante cientos de años en enteros y `Ratio`, sin deriva; el coste por paso es O(N colonos).
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: aritmética exacta en el tipo del ADR-0004; el desgaste se calcula por paso con `dt_h` de `partida/tiempo`.
- Prohibido: `double` en el estado; puntos de desgaste hardcodeados.
- Límite: O(N) por paso.

## Criterios de aceptación
- [ ] CA-02: GIVEN un adulto con agua 100 WHEN pasan 24 h sin servirse THEN el agua vale 4 (± 1e-6); con comida 100, 52.
- [ ] CA-03: GIVEN un adulto con agua 100 WHEN pasa un paso de 60 s THEN baja 0,066667, y 60 pasos bajan 4: no depende de partir la hora.
- [ ] CA-04: GIVEN un niño de 13,0 años y un adulto de 14,0 años con comida 100 WHEN pasan 24 h THEN 76 y 52; con 13,999 años la comida baja 0,033333 en un paso y con 14,0, 0,066667.
- [ ] CA-05 y CA-14: GIVEN un niño con plaza (descanso 100, calor 100, `Tmin_hogar` 3 °C) y un adulto despiertos 16 h THEN el descanso vale 36 en los dos y el calor 32,8 en el niño: el factor del niño solo toca agua y comida.
- [ ] Determinismo: misma entrada, mismo nivel en cualquier orden de colonos.
- [ ] Rendimiento: O(N) por paso, sin asignaciones por colono.

## Notas de implementación
- La edad del colono se lee de ciclo de vida (puerto de lectura con doble); el factor del niño y la edad de fin de infancia son datos (`edad_fin_infancia_anios`, de ciclo de vida: se lee, no se duplica).
- El descanso baja solo despierto y sube durmiendo (historia 006).
Todo valor nuevo va a `data/` (`needs.jsonc` → `*_pts_por_h`).

## Fuera de alcance
- Historia 003: el calor. Historia 006: lo que sube un servicio.

## Archivos
- src/Simulation/Settlers/Needs/NeedsWear.cs
- src/Simulation/Settlers/Needs/ISettlerAgeSource.cs
- tests/Simulation.Tests/Settlers/Needs/NeedsWearTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 001
- Desbloquea: 004, 006, 008

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
