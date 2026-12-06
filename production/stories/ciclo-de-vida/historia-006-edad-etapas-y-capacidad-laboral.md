# Historia 006: Edad, etapas y capacidad laboral

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-ciclo-004
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 4 a 7, F1, casos límite 14 y 17
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-03, CA-04, CA-05, CA-06, CA-49, CA-60
**Requisitos**: TR-ciclo-002
**ADR**: ADR-0004 — Números exactos (estado: aprobado)
**Resumen del ADR**: cantidades y factores exactos (`long`, `Ratio`), sin deriva, intermedios en 128 bits; `double` solo donde el ADR lo permite.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la edad no se guarda: función del contador que ve quien lee (fases 1 y 2, el del inicio del paso; 3 a 6, el del final); la de un Fallecido es la edad al morir; aritmética `checked`.
- Prohibido: guardar la edad o la etapa; repetir `edad_inicio_declive_anios` y `edad_declive_fuerte_anios` de atributos; `float`.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [ ] CA-03: GIVEN un fundador de 30 años WHEN el contador avanza 365,25 días naturales THEN su edad es 31,0 (± 1e-9); a 182,625 días, 30,5; en un paso de 60 s, la edad aumenta 1,157e-5 años (± 1e-9) y es continua entre pasos.
- [ ] CA-04: GIVEN la edad leída con el contador de dos fases del mismo paso WHEN el paso cierra el día THEN la de la fase 2 es la del inicio y la de la fase 3 la del final, con la diferencia de `paso_mundo_s` / 86.400 × `factor_calendario` / 365,25.
- [ ] CA-05 y CA-06: GIVEN edades 13,999; 14,0; 16,999; 17,0; 45,999; 46,0; 55,999 y 56,0 WHEN se pregunta la etapa THEN son infancia, adolescencia, adolescencia, adultez, adultez, madurez, madurez y vejez y `capacidad_laboral` 0; 0,7; 0,7; 1; 1; 1; 1; 1; con los límites de atributos cambiados a 40 y 50, 40,0 y 50,0 son madurez y vejez.
- [ ] CA-60 y CA-49: GIVEN `edad_fin_infancia_anios` 12 WHEN se pregunta la etapa de 12,0 THEN es adolescencia (único dueño del número para necesidades); un adolescente de 14 a 16 trabaja con capacidad 0,7 y no cumple `edad_pareja_min_anios`.
- [ ] Tipo de valor: la edad no negativa; un colono con `contador_nacimiento` posterior al contador (error de entrada) lanza `ArgumentOutOfRangeException`.

## Notas de implementación
- El tipo de la edad es el de ADR-0004 (fracción de día natural con `Ratio`/`long`); `double` solo para publicar el valor.
- Los dos límites de atributos entran por un puerto de lectura mínimo (`edad_inicio_declive_anios`, `edad_declive_fuerte_anios`), con doble en el test, hasta que exista la épica de atributos.
- Necesidades dejará de tener `edad_adulta_anios` y leerá la etapa (propuesta de propagación, sin tocar aquí).

## Fuera de alcance
- Historia 023: publicar la edad en años enteros y la etapa. Atributos: el declive de las capacidades.

## Archivos
- src/Simulation/Settlers/Lifecycle/SettlerAge.cs
- src/Simulation/Settlers/Lifecycle/LifeStageResolver.cs
- src/Simulation/Settlers/Lifecycle/IDeclineAges.cs
- tests/Simulation.Tests/Settlers/Lifecycle/SettlerAgeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SettlerAgeTests"` — los 23 casos de `SettlerAgeTests` fallan con `System.NotImplementedException : The method or operation is not implemented.` en `SettlerAge.YearsAt` y en el constructor de `LifeStageResolver` (firmas sin comportamiento).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 003, 004; `production/stories/numeros-exactos/`; `production/stories/bucle-y-hash/historia-002-reloj-y-calendario.md`
- Desbloquea: 007, 008, 013, 014

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
