# Historia 023: Comprobaciones de CA-12c, CA-12d y CA-05b (C1 y C5)

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-12c mide el borde exacto de las celdas, no a pasos de 0,5 m (falla hoy en `valle-13`).
- [x] CA-12d trata como boca de la conexión de la charca (regla 2) toda orilla con una celda de la conexión entre el borde del cauce y `separacion_nodos_min_m` más allá (falla hoy en `valle-57`).
- [x] CA-05b se comprueba en la perpendicular del criterio (la del punto de inicio, en su orilla) y, además, en perpendiculares apartadas de las ramblas (falla hoy en `valle-29` y `valle-68`).
- [x] Las dos implementaciones de CA-12c y CA-12d (garantías y mapa del agua) usan el mismo ayudante.
- [x] Una orilla empinada sintética sigue detectándose, también junto a la charca cuando la conexión no está en esa orilla.
- [x] La batería normal lleva `valle-13`, `29`, `57` y `68` (C5).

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

**Verde final**: batería completa PASS del 2026-12-16 sobre `b12ea44a` (8893 + 1439 tests, `production/informes/baterias/2026-12-16-bateria.md`); módulo `MapGeneration` sobre `a01461c3`: 181/181 (Debug, sin los `HundredSeeds_*`, que son `Explicit`).

## Dependencias
- Depende de: historia 019
- Desbloquea: historias 015 y 019

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (no aplica: solo tests).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (no aplica).
- [ ] /revisar-codigo aprobado.

## Desviaciones
- El ancho de **rambla** (CA-12c) se sigue contando a pasos de 0,5 m (`BankProbe.SteppedRun`). Medido al borde exacto, hay ramblas de 10,03 a 10,12 m (`valle-1`, `2`, `13`, `29`), por encima de `ancho_rambla_max_m` más una celda (10 m). No se ha cambiado ni el generador ni la tolerancia. `[PREGUNTA: estrechar la rambla en el generador o dar a la rambla la tolerancia de diagonal del cauce]`
- La medida exacta destapa una orilla que antes pasaba: `valle-94`, CA-12d en (1442, 1666). El rayo sale del cauce, cruza una celda de lecho seco y vuelve a entrar en él 2 m más allá. No se ha relajado nada. `[PREGUNTA: es un diente de la rejilla que CA-12d no quiere medir o una orilla mala del cauce]`

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: BankProbe, ValleyGuarantees.{River,Valley}, StaticWaterMapTests
1. El ancho de rambla se cuenta a pasos y oculta hasta 0,12 m de exceso — Consecuencia: CA-12c puede pasar con ramblas algo más anchas que el máximo — Propuesta: decisión del usuario (ver Desviaciones).

Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: BankProbe(+Tests), ValleyGuarantees.{River,Valley}, StaticWaterMapTests, ValleySeeds · Pasada del módulo. La sugerencia 1 quedó resuelta en la 027.
2. `BankProbe.IsFlatBank` da la orilla por llana sin medir si los puntos a `edge` y a `edge` + 2 m caen en la misma celda (`tests/Simulation.Tests/MapGeneration/BankProbe.cs:65`), posible con un rayo oblicuo, y ningún test sintético lo cubre — Consecuencia: CA-12d puede no ver un escalón empinado justo detrás de esa celda — Propuesta: deuda (disparador: próximo cambio de `BankProbe` o un fallo visual de orilla en diagonal).

## Preguntas resueltas (2026-12-12)
Ancho de rambla: D13, historia 027. `valle-94`: diente de rejilla, corregido en el generador sin cambiar el criterio, historia 029.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS; CA-27 de la 019 resuelto por la 026 (verificado)
