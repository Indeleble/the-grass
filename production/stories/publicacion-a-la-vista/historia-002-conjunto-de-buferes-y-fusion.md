# Historia 002: Conjunto de 8 búferes con fusión e `ISimulationView`

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/cadena-publicacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Vista» y caso límite de 50x
**Pruebas**: criterios de ADR-0010 (D2; criterio de validación 7, parte de sucesos)
**Requisitos**: TR-render-002, TR-tiempo-016
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado); ADR-0002 — Bucle, fases, orden y hash (D7, aprobado)
**Resumen del ADR**: conjunto de 8 búferes reutilizables (libre → escribiendo → lista → retenida); si no hay libre, la simulación no espera ni sella y fusiona en su propio búfer.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: 8 búferes con fusión; estado se sobrescribe, trozos se unen, sucesos se concatenan; entre hilos solo colas o intercambios seguros.
- Prohibido: escribir en una publicación sellada o encolada.
- Límite: la simulación nunca espera al conjunto.

## Criterios de aceptación
- [ ] CA-PUB002-1: GIVEN la vista toma y devuelve cada publicación WHEN se publican k pasos THEN las recibe todas, en orden de paso, con `TryTakeNext`.
- [ ] CA-PUB002-2: GIVEN la vista no toma nada WHEN se publican 100 pasos THEN la simulación no espera; las 7 primeras quedan en cola y el resto se fusiona en el búfer propio, con `FirstStep` < `Step`.
- [ ] CA-PUB002-3: GIVEN pasos fusionados con sucesos y estado falsos THEN los sucesos llegan concatenados en orden de paso, sin perder ninguno, y el estado es el del paso más nuevo.
- [ ] CA-PUB002-4: GIVEN una publicación devuelta con `Release` WHEN se lee de ella en depuración THEN lanza `InvalidOperationException` (comprobación de `Generation`); devolver dos veces o una no retenida lanza la misma (confirmado por el usuario, 2026-12-05: el tipo).
- [ ] Determinismo: el patrón de toma de la vista no cambia lo que calcula la simulación.
- [ ] Rendimiento: el cerrojo solo cubre mover búferes entre colas; sin asignaciones por paso.

## Notas de implementación
- El tamaño 8 es una constante técnica con comentario (T = 4 a 50x, dos retenidas y la que se escribe).
- Sellar antes de encolar, dentro del cerrojo. Nunca fusionar sobre una publicación encolada.
- Contratos de ADR-0010: `ISimulationView.TryTakeNext`/`Release` (`GameState` e interés llegan en las historias 004 y 006).

## Fuera de alcance
- Unión de trozos sucios: historia 003. Medición a 50x: historia 010.

## Archivos
- src/Simulation/Publication/PublicationPool.cs
- src/Simulation/Publication/ISimulationView.cs
- src/Simulation/Publication/StepPublication.cs
- src/Simulation/Publication/PublicationWriter.cs
- tests/Simulation.Tests/Publicacion/PublicationPoolTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~Publicacion`, con solo las firmas: 17 de 21 fallan con `System.NotImplementedException` (en `PublisherRegistry.get_View` o `PublicationWriter.AddEvent`; `Writing_into_a_sealed_publication_throws` espera `InvalidOperationException` y recibe esa). Los 4 que pasan son de la historia 001 y no usan nada nuevo.
```
Con error ...PublicationPoolTests.Releasing_a_publication_the_view_does_not_hold_throws
  System.NotImplementedException : The method or operation is not implemented.
    at ...PublicationWriter.AddEvent[T](T& row)
Con error ...PublicationContractTests.Before_the_first_step_there_is_nothing_to_take
  System.NotImplementedException : The method or operation is not implemented.
    at ...PublisherRegistry.get_View()
Con error! - Con error: 17, Superado: 4, Omitido: 0, Total: 21
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-001-contrato-de-publicacion.md
- Desbloquea: historias 003, 009, 010 y 012

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
