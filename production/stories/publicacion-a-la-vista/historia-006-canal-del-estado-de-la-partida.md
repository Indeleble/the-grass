# Historia 006: Canal del estado de la partida y del resumen final

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/publicacion-a-la-vista-006-canal-del-estado-de-la-partida
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), «Estados y transiciones» y regla 12
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-08 (error visible), CA-29 (resumen)
**Requisitos**: TR-partida-001, TR-partida-004
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado), D11
**Resumen del ADR**: canal propio, porque al crear no hay pasos: `GameStatePublication` inmutable (estado, fase de creación, progreso, error) sustituida por referencia de forma atómica; el resumen es un objeto inmutable referenciado desde ella.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entre hilos solo intercambios seguros; la vista solo lee publicaciones inmutables.
- Prohibido: publicar cambia estado.
- Límite: sin impacto por paso.

## Criterios de aceptación
- [ ] CA-PUB006-1: GIVEN el canal recién creado THEN la vista lee «Sin partida», sin fase, progreso 0, sin error y sin resumen.
- [ ] CA-PUB006-2: GIVEN el dueño publica un estado nuevo sin que haya ningún paso THEN la vista lo lee entero; una referencia leída antes no cambia.
- [ ] CA-PUB006-3: GIVEN un estado Terminada con resumen THEN las lecturas sucesivas devuelven la misma instancia del resumen (semilla, tamaño, fecha de extinción, días vividos, máxima población, nacidos, fallecidos, último colono y su edad).
- [ ] CA-PUB006-4: un progreso fuera de [0, 1] o un resumen en un estado distinto de Terminada lanza `ArgumentException` (confirmado por el usuario, 2026-12-05: validaciones y tipo; ADR-0010 no los fija).
- [ ] Determinismo: sin impacto.
- [ ] Rendimiento: sin impacto esperado — una referencia.

## Notas de implementación
- `Volatile.Write`/`Read` o `Interlocked.Exchange`. El progreso se guarda como `Ratio`, nunca `float` (ADR-0004).
- Quién calcula el estado y construye el resumen es la épica estado-de-la-partida.

## Fuera de alcance
- Máquina de estados y orquestador: épica estado-de-la-partida.

## Archivos
- src/Simulation/Publication/GameStatePublication.cs
- src/Simulation/Publication/GameSummaryPublication.cs
- src/Simulation/Publication/GameStateChannel.cs
- src/Simulation/Publication/ISimulationView.cs
- tests/Simulation.Tests/Publicacion/GameStateChannelTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~GameStateChannelTests` → `Con error: 10, Superado: 0, Total: 10`. Todos con `System.NotImplementedException` (en `PublicationPool.get_GameState` y en el constructor de `GameStatePublication`); en los de validación, «Expected: ArgumentException, Actual: NotImplementedException».
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-001-contrato-de-publicacion.md; production/stories/estado-de-la-partida/historia-001-maquina-de-estados.md; production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Desbloquea: estado-de-la-partida 003 y 005

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
