# Historia 012: Compatibilidad y candidatos de pareja

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-ciclo-012
> **Versión del manifiesto**: 2026-12-08a
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 12 (tabla de compatibilidad) y 13 (candidatos), casos 27 y 28
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-21, CA-22, CA-85, CA-86
**Requisitos**: TR-ciclo-001
**ADR**: ADR-0005 — Azar determinista (estado: aprobado)
**Resumen del ADR**: la elección entre candidatos es una tirada por clave sobre la lista ordenada por id; sin estado oculto.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: «admite» y «compatible» como funciones puras sobre sexo y orientación; candidatos ordenados por id; parentesco impedido para ascendientes, descendientes y hermanos.
- Prohibido: la tabla de compatibilidad como datos (los valores de sexo y orientación son una lista cerrada); preferir a un candidato (la afinidad está aplazada por D9).
- Límite: construir la lista de candidatos O(colonos) por sorteo que sale, no por colono; medido en 026.

## Criterios de aceptación
- [ ] CA-85: GIVEN un colono que sortea pareja y un candidato de cada combinación de sexo y orientación WHEN se forma la lista THEN contiene exactamente los de la tabla de compatibilidad (36 combinaciones).
- [ ] CA-86: GIVEN un colono cuyos únicos candidatos no son compatibles WHEN su tirada de pareja sale THEN no se forma pareja y no hay aviso.
- [ ] CA-21: GIVEN candidatos de 17,0 y 16,999 años (compatibles) THEN el de 17,0 es elegible y el otro no; con diferencia de edad 15,0 años es elegible y con 15,001, no.
- [ ] CA-22: GIVEN dos colonos con la misma madre, un padre y su hija o una abuela y su nieto (compatibles) THEN el otro no es candidato; dos primos sí; dos fundadores sin parentesco, sí.

## Notas de implementación
- Un candidato cumple: Vivo, sin pareja, `edad ≥ edad_pareja_min_anios`, fuera del luto, diferencia de edad ≤ `diferencia_edad_max_anios`, sin parentesco impedido y compatible. La condición «no emparejado ya ese día» y la de sorteado para morir son del paso diario (013).
- El parentesco se deduce de los padres de la ficha (el abuelo, a dos niveles).

## Fuera de alcance
- Historia 013: sortear la formación y la viudedad.

## Archivos
- src/Simulation/Settlers/Lifecycle/OrientationCompatibility.cs
- src/Simulation/Settlers/Lifecycle/PartnerCandidates.cs
- src/Simulation/Settlers/Lifecycle/KinshipCheck.cs
- tests/Simulation.Tests/Settlers/Lifecycle/PartnerCandidatesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~PartnerCandidatesTests"`; fallan todos con `System.NotImplementedException` en `PartnerCandidates.CollectFor` (firmas vacías), por ejemplo:
```
Con error ...PartnerCandidatesTests.CollectFor_ACandidateAtTheMinimumAge_IsEligibleFromThatAge(ageThousandths: 17000, eligible: True) [FAIL]
Con error ...PartnerCandidatesTests.CollectFor_OneCandidateOfEachCombination_ListsExactlyThoseOfTheTable(sex: Female, orientation: Bisexual, row: "nyyyny") [FAIL]
Con error ...PartnerCandidatesTests.CollectFor_AGreatGrandparentAndTheirDescendant_AreNotCandidates [FAIL]
   System.NotImplementedException : settlers.lifecycle PairRules { ... }
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 005, 006
- Desbloquea: 013

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
