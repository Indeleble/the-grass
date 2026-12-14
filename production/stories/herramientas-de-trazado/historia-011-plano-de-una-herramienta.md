# Historia 011: El plano de una herramienta: trazos, deshacer, descartar y el plano que vuelve

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 010)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114 (plano que confirmar).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 1 (un plano por herramienta, varios trazos), 2b (paso 3: Esc deshace el último punto), 6 (deshacer y rehacer), 7 (descartar pide confirmación), 8 («Plano que vuelve») y la tabla de estados de cada herramienta (Sin plano, Dibujando, Plano, Confirmando)
**Requisitos**: TR-trazado-004, TR-trazado-005, TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0016 (aprobado) D2: el punto resuelto se cuantiza a milímetros una sola vez y el plano guarda ese entero.
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-H011-1: colocar punto en Sin plano pasa a Dibujando; «terminar trazo» con dos o más puntos pasa a Plano; terminar un trazo de un solo punto lo descarta y vuelve a Sin plano o a Plano según haya otros trazos.
- [ ] CA-H011-2: el plano guarda los puntos en milímetros (`Mm2` o el tipo de ADR-0016 D2) cuantizados una vez al colocarlos; un punto a menos de `separacion_nodos_min_m` del último del trazo no se coloca y da su motivo (regla 11; el parámetro viene de los datos de caminos).
- [ ] CA-H011-3: deshacer y rehacer recorren los pasos de la regla 6 (punto, terminar trazo, descartar no es paso); un paso nuevo borra lo que se podía rehacer; con el plano vacío, deshacer no hace nada.
- [ ] CA-H011-4: Esc con puntos en el trazo deshace el último (y se puede rehacer); el clic derecho no.
- [ ] CA-H011-5: descartar con contenido pide confirmación; aceptada, el plano queda Sin plano.
- [ ] CA-H011-6: un plano que vuelve (retirado o rechazado, por 009) entra como trazos nuevos en un solo paso de deshacer, sin interrumpir el trazo en curso; si no había plano, pasa a ser el plano.
- [ ] CA-H011-7: cada cambio sube la versión del plano (la usa la consulta de 012); consultar el plano no la sube.
- [ ] CA-H011-8: `Presentation` puede nombrar `TheGrass.Simulation.Geometry` (ADR-0016 D6: el fantasma llama a la geometría compartida); se añade a la lista de lo permitido de `ArchitectureTests` con su porqué, y la prueba sigue detectando el estado de trabajo.

**Comprobado en el código (main, 2026-12-14)**: `Mm2` está en `src/Simulation/Geometry/Mm2.cs`; hoy `Presentation_ReadsNoWorkingStateOfTheSimulation` lo rechazaría.

## Archivos
- src/Presentation/Tools/ToolPlan.cs (nuevo)
- src/Presentation/Tools/PlanStroke.cs (nuevo)
- src/Presentation/Tools/PlanHistory.cs (nuevo)
- tests/Presentation.Tests/Tools/ToolPlanTests.cs (nuevo)
- tests/Simulation.Tests/ArchitectureTests.cs

## Fuera de alcance
Imán, guías, curvas, trazo libre, Editar y gestos armados (historias posteriores de la herramienta de caminos); Confirmando y el envío (016).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 010.
- Desbloquea: 016 y 018.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
