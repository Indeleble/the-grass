# Historia 016a: Cálculo de los taludes de cierre y del escalón abierto

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r183-cierres (cadena 016a, 016b)
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
Parte de la historia 016 (ver [índice](historia-016-cierres-y-escalon-abierto.md)): el cálculo puro, sin tocar el estado.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-21b, CA-21d, CA-21e, CA-21f, CA-41 (una causa por test), CA-41b (cuánta tierra reserva), CA-74, CA-75 (la tierra disponible ya incluye lo devuelto), CA-76c, CA-93i y CA-94h (las causas de agua, sin el umbral)
**Requisitos**: TR-terra-008, TR-terra-002
**ADR**: ADR-0008 (estado: aprobado); ADR-0006 (estado: aprobado)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: primero los cierres que cortan, después los que rellenan, por identificador de borde.
- Prohibido: un cierre que espere tierra.

## Criterios de aceptación
- [ ] CA-21b, CA-21d, CA-21e, CA-21f: dado el terreno tras la cancelación, las celdas que conserva (`Kept`) y las que no se terminaron (`Unfinished`), `ClosingBatters.Plan` da un talud que corta el lado alto si lo que se conserva está abajo y que rellena el lado bajo si está arriba; no da nada con muro terminado ni con la cara toda de roca, y con roca bajo tierra solo el talud de la tierra.
- [ ] CA-74: el identificador de un borde es la celda conservada y su clase; salen primero los cortes y después los rellenos, cada grupo por celda. La tierra que dan los cortes se suma a la disponible antes de calcular los rellenos.
- [ ] CA-41, CA-41b: cada causa de escalón abierto (`OpenStepCause`), una por test: agua, falta de tierra, entre dos caminos, talud que no aterriza, pisa algo y quita el apoyo a un muro. Un cierre que rellena lleva toda la tierra que pide (`TakesCm3`); nunca queda «esperando».
- [ ] CA-76c: 25,00° no es desnivel vertical y 25,01° sí (`OpenSteps.HasVerticalDrop`).
- [ ] CA-93i y CA-94h (solo el cálculo): con agua en una celda que cortaría, o en un acopio que pisaría, el borde sale como escalón abierto por agua; el umbral de 70 mm lo pone quien implementa `IClosingSurroundings` (016b).

## Notas de implementación
- Decisiones aplicadas sin usuario `[PREGUNTA: aplicada la recomendada]`: (1) un borde es cada celda conservada con vecinas sin terminar con desnivel vertical, una vez por clase (corte o relleno); (2) una celda ya tomada por un borde anterior no la toma otro; (3) el orden de las causas es: entre caminos, no aterriza, pisa algo, quita el apoyo, agua, sin tierra.
- Reutiliza `Batters` (el talud que sale de una celda de borde), `ColumnGround` y `StandingWalls.LosesSupport`; no cambia ninguno.
- El agua entra por `IClosingSurroundings` (la implementación real usa `IStockpileWater` de la 017 y el umbral de `UnderwaterProcess`).

## Fuera de alcance
- Encargar los cierres, reservar la tierra, el estado del escalón y el hash (016b); el vaciado del acopio pisado (016c).

## Archivos
- src/Simulation/World/Terraforming/ClosingBatters.cs
- src/Simulation/World/Terraforming/OpenSteps.cs
- tests/Simulation.Tests/World/Terraforming/ClosingBatterTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `262a71ee`, 16 de 16 en `ClosingBatterTests` fallan con `NotImplementedException` (esqueleto sin implementar).
**Verde final**: `3895aaee`, 16 de 16 en verde; build sin warnings y `dotnet format` limpio. Durante la implementación se corrigió el test (la celda mide 2 m: 2,14 m de talud es una celda) y el reparto de celdas entre bordes.

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ClosingBatters.cs, OpenSteps.cs, ClosingBatterTests.cs
1. `Close` y `CauseOf` pasan de 4 parámetros (tuplas para esquivarlo) — Consecuencia: solo legibilidad — Propuesta: un tipo pequeño si la 016b lo vuelve a tocar.
2. `OwnersOf` reparte las celdas compartidas antes de saber qué bordes se rechazan — Consecuencia: si el borde dueño de una celda se rechaza y el otro se acepta, esa celda queda sin cerrar — Propuesta: deuda (disparador: 016b, si un caso real de cancelación deja un tramo sin cerrar).

## Ajuste D122 (2026-12-15, sesión r189-vaciado)
Decisión del usuario: las celdas compartidas entre bordes se reparten después de descartar los bordes rechazados (cierra la sugerencia 2 de la revisión). Test que falla primero: `e41396cc` (`Plan_ABorderIsRejected_TheOtherOneKeepsTheCellsTheyShare`). `ClosingBatters.Plan` repite el reparto sin los bordes rechazados hasta que no aparece ninguno nuevo. Excepción [PREGUNTA: aplicada la recomendada]: un borde rechazado por falta de tierra (`NoEarth`) conserva sus celdas, porque liberarlas pide más tierra a los demás y cae en cascada (rompía `CancelClosingTests`). Cambia los volúmenes del plan; no se renueva la línea base del soak (D18).

## Dependencias
- Depende de: historias 013, 013b, 013c y 015 (todas integradas).
- Desbloquea: 016b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Esta historia solo añade clases sin uso: el hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
