# Historia 012: Compatibilidad y candidatos de pareja

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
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
- [x] CA-85: GIVEN un colono que sortea pareja y un candidato de cada combinación de sexo y orientación WHEN se forma la lista THEN contiene exactamente los de la tabla de compatibilidad (36 combinaciones). — `CollectFor_OneCandidateOfEachCombination_ListsExactlyThoseOfTheTable`
- [x] CA-86: GIVEN un colono cuyos únicos candidatos no son compatibles WHEN su tirada de pareja sale THEN no se forma pareja y no hay aviso. — `CollectFor_OnlyIncompatibleSettlers_IsEmptyAndPairsNobody` (aquí, lista vacía y ficha sin cambios; la tirada es de 013)
- [x] CA-21: GIVEN candidatos de 17,0 y 16,999 años (compatibles) THEN el de 17,0 es elegible y el otro no; con diferencia de edad 15,0 años es elegible y con 15,001, no. — `CollectFor_ACandidateAtTheMinimumAge_...`, `CollectFor_AnAgeGapAtTheMaximum_...`
- [x] CA-22: GIVEN dos colonos con la misma madre, un padre y su hija o una abuela y su nieto (compatibles) THEN el otro no es candidato; dos primos sí; dos fundadores sin parentesco, sí. — `CollectFor_SiblingsOfTheSameMother_...`, `..._AParentAndTheirChild_...`, `..._AGrandparentAndTheirGrandchild_...`, `..._Cousins_...`, `..._TwoFoundersWithoutParents_...`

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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: 4.302 pasan (3.704 de Simulation y 598 de Presentation), 0 fallan; `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios. Commits: test `be2a1c94` → feat `c923306f` (sin refactor).

## Desviaciones
- Soak aplazado: no existe SimCli (respuesta del prompt, 2026-12-08).
- Manifiesto actualizado de 2026-12-06b a 2026-12-08a; las reglas de la historia no cambian.
- Coste: la historia pedía O(colonos) y la implementación recorre todas las fichas (fallecidos incluidos) en O(n log n) por cada sorteo que sale. No usa `TheGrass.Simulation.Indexing` porque `SettlerTable` tendría que marcar los cambios y está fuera de los reclamos. No hay búsquedas O(n) por candidato. Aceptada (2026-12-08), TD-235.

## Decisiones propias
- Decidido (2026-12-08): quienes comparten solo madre o solo padre cuentan como hermanos y no pueden emparejarse (`KinshipCheck.cs`).
- Decidido (2026-12-08): ascendientes y descendientes se impiden sin límite de generaciones, como dice la regla 13, aunque las notas de implementación solo mencionaban hasta el abuelo (`KinshipCheck.cs`). El recorrido se poda por fecha de nacimiento, así que lo acota la diferencia de edad.
- `CollectFor` rellena la lista que le da quien llama (la vacía antes) y da por disponible al que sortea; comprobarlo es del paso diario (013).

## Coste
- Por tirada que sale: una pasada por todas las fichas, fallecidos incluidos, con búsqueda binaria por ficha: O(n log n). Parentesco: acotado por la diferencia de edad. Sin índice de `Indexing`: exigiría que `SettlerTable` marcase los cambios, fuera de los reclamos. Sin medir; se mide en 026.

## Dependencias
- Depende de: 005, 006
- Desbloquea: 013

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: OrientationCompatibility.cs, KinshipCheck.cs, PartnerCandidates.cs, PartnerCandidatesTests.cs
1. `CollectFor` recorre todas las fichas (también fallecidos) pidiendo cada una por id, y supone ids de 1 a `Count` (como `CreateFounderHandler`) — Consecuencia: el coste crece con los muertos acumulados, O(n log n) frente al O(colonos) de la historia — Propuesta: deuda (disparador: medición de 026; entonces, recorrido por filas o índice de disponibles con `Indexing`).
2. La condición de disponibilidad (vivo, edad mínima, sin pareja, luto) es privada y 013 la necesita para el que sortea — Consecuencia: 013 podría duplicarla — Propuesta: deuda (disparador: 013; hacerla pública con su test).
3. CA-86 solo se comprueba hasta la lista vacía — Consecuencia: nada verifica todavía que la tirada con lista vacía no forme pareja — Propuesta: deuda (disparador: 013).

Decidido (2026-12-08): las tres van a deuda (TD-235, TD-236 y TD-237).

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 4 de 4 (CA-86 comprobado hasta la lista vacía; la tirada se prueba en 013, TD-237) · **Desviaciones**: soak aplazado (no existe SimCli); coste O(n log n) frente a O(colonos) (TD-235) · **Evidencias**: `PartnerCandidatesTests`; tras `git merge main`, 3744 tests de Simulation y 598 de Presentation en verde en tres pasadas, build sin warnings y formato sin cambios
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Los medio hermanos cuentan como hermanos (`KinshipCheck.cs`) · se queda, 2026-12-08
- Parentesco en línea directa sin límite de generaciones (`KinshipCheck.cs`) · se queda, 2026-12-08
- `CollectFor` da por disponible a quien sortea (`PartnerCandidates.cs`) · contrato para 013, cubierto por TD-236
