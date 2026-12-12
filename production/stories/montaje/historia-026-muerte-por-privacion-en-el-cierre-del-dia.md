# Historia 026: Quien muere de privación en el paso de cierre no entra en el sorteo del día

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: main (sesión admin)
> **Sesión**: admin
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `colonos/ciclo-de-vida` (aprobada), reglas 9, 10, 13, 15 y 16; CA-16
**Requisitos**: TR-ciclo-005
**ADR**: ADR-0029 (aprobado), D3; ADR-0002 (aprobado)
**Origen**: revisión de la raíz, I-4.

## Criterios de aceptación
- [x] CA-MON026-1 (CA-16, «ninguna otra causa se registra»): GIVEN un colono al que `needs.step` manda morir en el paso que cierra el día THEN `lifecycle.daily` no sortea su muerte y queda Fallecido con la causa de privación.
- [x] CA-MON026-2 (reglas 13 y 15.4): ese colono no se empareja ni concibe ese día.

## Notas de implementación
- El parto no cambia: la especificación (caso 4) dice que la gestante que muere de privación emite `nacer` y se rechaza.

## Archivos
- src/Simulation/Settlers/Lifecycle/LifecycleDailyProcess.cs
- src/Simulation/Settlers/Needs/DeprivationDeath.cs
- src/Simulation/Session/SessionProcesses.cs

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Tests.Session|FullyQualifiedName~DeprivationDeathTests|FullyQualifiedName~LifecycleDailyProcessTests"`, 3 fallan: `Run_WithSettlersAlreadyDying…` (`Assert.Empty`: se emite `lifecycle.die` por sorteo), `IsDying_…` (`NotImplementedException`) y, montado, `ADayClosedInTheStepOfADeathByThirst…` (`Expected: 20, Actual: 32` emparejados: seis parejas nuevas entre quienes mueren). **I-4 queda confirmado.**
**Verde final** (lo rellena /dev-story): 2026-12-12, `dotnet build` sin avisos, `dotnet format --verify-no-changes` y `dotnet test TheGrass.sln` completo (con 024, 025 y 026): Simulation 6960 superados, 0 fallos, 1 omitido; Presentation 1119 superados. Sin soak (sin línea base).

## Revisión de código
Ver la historia 024 (revisión conjunta de 024, 025 y 026).

## Dependencias
- Depende de: 025.
- Desbloquea: 011.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.
