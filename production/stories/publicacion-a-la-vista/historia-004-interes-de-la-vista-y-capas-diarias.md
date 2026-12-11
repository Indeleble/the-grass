# Historia 004: Interés de la vista y foto diaria de la capa activa

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/publicacion-a-la-vista-004-interes-de-la-vista-y-capas-diarias
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (estado: aprobado), regla 13 y caso límite 9
**Pruebas**: `docs/10-sistemas/interfaz/capas-de-informacion/pruebas.md`, CA-57, CA-58
**Requisitos**: TR-capas-005
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado)
**Resumen del ADR**: `ViewInterest` (capas activas, publicación completa) es lo único que va de la vista a la publicación; las capas diarias se publican como foto inmutable solo de la capa activa, con su paso de origen.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el hash es el mismo con cualquier `ViewInterest`; entre hilos solo intercambios seguros.
- Prohibido: el interés es estado, comando, hash, guardado o registro.
- Límite: la foto diaria se construye una vez al día y solo para la capa activa.

## Criterios de aceptación
- [ ] CA-PUB004-1: GIVEN una capa diaria falsa no activa WHEN se cierra el día THEN no se construye foto; activa, se construye una y las publicaciones siguientes la referencian.
- [ ] CA-PUB004-2: GIVEN se activa a mitad del día una capa sin foto WHEN llega la siguiente fase 7 THEN la publicación la lleva con el paso de origen en que se construyó.
- [ ] CA-PUB004-3: GIVEN la partida en pausa WHEN se activa una capa sin foto THEN se construye entre pasos, sin avanzar el paso.
- [ ] CA-PUB004-4: GIVEN `SetInterest` desde el hilo principal WHEN empieza la fase 7 THEN usa el último interés escrito (`Volatile`), entero.
- [ ] CA-PUB004-5: `default`/interés inicial = ninguna capa activa, sin publicación completa y sin región de herramienta.
- [ ] Determinismo: el interés cambia qué se copia, nunca qué se calcula.
- [ ] Rendimiento: 0 coste de capas diarias sin capa activa.

## Notas de implementación
- `ViewInterest(ActiveLayers, NeedsFullSnapshot)` más la región de interés de la herramienta abierta (nota de ADR-0010 del 2026-12-02); quién publica la columna de esa región es la épica del terreno.
- La construcción entre pasos usa el mismo punto del ejecutor que el guardado y el hash en pausa (ADR-0002 D7).

## Fuera de alcance
- Capas Profundidad y Flujo (lectura del agua, épica del agua). Historia 005: publicación completa.

## Archivos
- src/Simulation/Publication/ViewInterest.cs
- src/Simulation/Publication/LayerSnapshots.cs
- src/Simulation/Publication/ISimulationView.cs
- src/Simulation/Publication/PublicationPool.cs
- tests/Simulation.Tests/Publicacion/ViewInterestTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~ViewInterestTests"` → `Con error: 12, Superado: 0, Total: 12`; todos con `System.NotImplementedException` en `PublisherRegistry.Register(IDailyLayerSource)` (constructor del fixture).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-003-formas-referencia-y-trozo.md; épica bucle-y-hash (cierre del día y trabajo entre pasos)
- Desbloquea: historias 005 y 009

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
