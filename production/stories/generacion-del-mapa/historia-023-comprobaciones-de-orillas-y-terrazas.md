# Historia 023: Comprobaciones de CA-12c, CA-12d y CA-05b (C1 y C5)

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r20-fix-generacion
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 2 y 3
**Pruebas**: `pruebas.md` de generación, CA-05b, CA-12c y CA-12d
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D9 (aprobado)
**Diagnóstico**: `production/informes/revisiones/diagnostico-generacion-garantias-2026-12-12.md`
**Ensamblado**: Simulation (solo tests)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Prohibido: relajar un criterio para que pase.

## Criterios de aceptación
- [ ] CA-12c mide el borde exacto de las celdas, no a pasos de 0,5 m (falla hoy en `valle-13`).
- [ ] CA-12d trata como boca de la conexión de la charca (regla 2) toda orilla con una celda de la conexión entre el borde del cauce y `separacion_nodos_min_m` más allá (falla hoy en `valle-57`).
- [ ] CA-05b se comprueba en la perpendicular del criterio (la del punto de inicio, en su orilla) y, además, en perpendiculares apartadas de las ramblas (falla hoy en `valle-29` y `valle-68`).
- [ ] Las dos implementaciones de CA-12c y CA-12d (garantías y mapa del agua) usan el mismo ayudante.
- [ ] Una orilla empinada sintética sigue detectándose, también junto a la charca cuando la conexión no está en esa orilla.
- [ ] La batería normal lleva `valle-13`, `29`, `57` y `68` (C5).

## Archivos
- tests/Simulation.Tests/MapGeneration/BankProbe.cs
- tests/Simulation.Tests/MapGeneration/BankProbeTests.cs
- tests/Simulation.Tests/MapGeneration/ValleyGuarantees.River.cs
- tests/Simulation.Tests/MapGeneration/ValleyGuarantees.Valley.cs
- tests/Simulation.Tests/MapGeneration/StaticWaterMapTests.cs
- tests/Simulation.Tests/MapGeneration/ValleySeeds.cs, ValleyGuaranteeTests.cs

## Fuera de alcance
- Cambios del generador (024, 025) y CA-27 (026).

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que la corrección.
**Fallo inicial** (`dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~BankProbeTests|FullyQualifiedName~Guarantees_HoldOnTheHardSeeds"`; 7 fallan, 4 pasan):
- `Run_IsTheExactDistanceToTheEdgeOfTheLastCell`: esperado 0,7, medido 0,5. `Run_Askew_…`: esperado 0,707, medido 0,5.
- `Bank_WithTheConnectionOneCellPastTheEdge_IsTheMouth`: la marca como orilla empinada.
- `valle-13: CA-12c (1): 6 m wide` · `valle-29: CA-05b (1): t=1005 side=1` · `valle-68: CA-05b (1): t=3645 side=1` · `valle-57: CA-12d (1): steep bank`.
- Pasan ya, como guardas de que no se relaja: las tres orillas empinadas sintéticas y la orilla llana.

## Dependencias
- Depende de: historia 019
- Desbloquea: historias 015 y 019

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (no aplica: solo tests).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (no aplica).
- [ ] /revisar-codigo aprobado.
