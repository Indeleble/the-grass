# Historia 012: Remate: drenaje y registro de correcciones

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/generacion-del-mapa-012-drenaje-y-registro
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 5
**Pruebas**: `pruebas.md` de generación, CA-12e, CA-13a, CA-13b, CA-13d y CA-26 (parte automática)
**Requisitos**: TR-mapa-008, TR-mapa-007
**ADR**: ADR-0009 D5, D6, D8 (aprobado)
**Resumen del ADR**: relleno de depresiones por cota final, en un hilo y en enteros, con empates por índice de celda; todo cambio queda en el registro.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: remate en enteros; cancelación cada 65 536 celdas.
- Prohibido: tocar una celda de pieza.
- Límite: ≈ 1 s a 4 km (medido en el spike).

## Criterios de aceptación
- [ ] CA-13a y CA-13b: contrapendiente, bulto y hondonada se corrigen, igual en dos ejecuciones.
- [ ] CA-12e: no quedan depresiones salvo meandros y charca, también en celdas de pieza.
- [ ] CA-13d y CA-26: nada cambia lejos de las piezas por el fundido y la franja no supera la pendiente máxima.
- [ ] CA-05g (después del remate): toda diferencia está en el registro.

## Notas de implementación
- El prototipo dejó CA-12e en 92 de 100 semillas: aquí se exige el 100 %. Si no sale por construcción, parar y consultar (ADR-0009, riesgos).
- La captura de CA-26 es de la épica de render.

## Fuera de alcance
- Afloramientos y roca por pendiente (013).

## Archivos
- src/Simulation/MapGeneration/Drainage.cs
- src/Simulation/MapGeneration/CorrectionLog.cs
- src/Simulation/MapGeneration/MapFinishing.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/FinishingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FinishingTests"` — 21 de 21 fallan, todos con `System.NotImplementedException` (`DrainSteps.Of`, `Drainage`, `CorrectionLog.Add`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 011
- Desbloquea: historia 013

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
