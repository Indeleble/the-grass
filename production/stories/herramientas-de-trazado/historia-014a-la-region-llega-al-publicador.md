# Historia 014a: La región de la herramienta llega a los publicadores, también en pausa

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-15

## Contexto
**Origen**: mitad de la [014](historia-014-columna-de-la-region-de-la-herramienta.md), partida el 2026-12-15 por la principal tras el hallazgo de /dev-story: sin esto el publicador del terreno no puede saber la región.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0010 (aprobado) D8 y nota del 2026-12-02; ADR-0016 (aprobado) D8.
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Decisión**: `PublishContext` lleva `ToolRegionChunks` (los de `ViewInterest`, leídos una vez por publicación). `PublicationWriter.AddRegionChunk` escribe un trozo de la región aunque la publicación sea en pausa (`StateOnly`), porque la región es estado de vista, no un paso ya entregado; en `WholeLayers` no escribe nada y el contexto de la foto completa lleva la región vacía. `[PREGUNTA: aplicada la recomendada]`

## Criterios de aceptación
- [x] CA-H014a-1: GIVEN una vista que declara los trozos 3 y 4 WHEN termina un paso THEN los publicadores reciben `ToolRegionChunks` = [3, 4]; sin región, vacío.
- [x] CA-H014a-2: en pausa, una región nueva llega a los publicadores en la publicación entre pasos (con el paso de `StandAt`) y los trozos que escriben con `AddRegionChunk` llegan a la vista sin ejecutar ningún paso.
- [x] CA-H014a-3: `AddChunk` sigue descartando trozos en pausa; `AddRegionChunk` no escribe nada al construir la foto completa.

## Archivos
- src/Simulation/Publication/IStatePublisher.cs (existe)
- src/Simulation/Publication/PublisherRegistry.cs (existe)
- src/Simulation/Publication/PublicationWriter.cs (existe)
- tests/Simulation.Tests/Publication/ToolRegionPublicationTests.cs (nuevo)

## Fuera de alcance
La columna misma (014b) y calcular la región (015).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: d8274d36, no compila (faltan `ToolRegionChunks` y `AddRegionChunk`) · **Verde final**: 74 pruebas de Publication; format sin cambios; el hash de la partida no cambia (solo vista; soak no necesario)

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED · Archivos: `IStatePublisher.cs`, `PublisherRegistry.cs`, `PublicationWriter.cs`, `ToolRegionPublicationTests.cs`
Revisión del módulo en una pasada (r203), tras el filtro sin modelo. Batería citada: `production/informes/baterias/2026-12-16-bateria.md` (b12ea44a). TDD: d8274d36 antes que db3aadb2. Sin Godot en `Simulation`; el interés se lee una vez por publicación (ADR-0010 D8); los tres criterios tienen test. Sin cambios obligatorios ni sugerencias.

## Dependencias
- Depende de: nada pendiente.
- Desbloquea: 014b.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: datos del publicador sin parte visible; decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva
