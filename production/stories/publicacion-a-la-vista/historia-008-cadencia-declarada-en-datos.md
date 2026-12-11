# Historia 008: Cadencia de publicación declarada en `data/`

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/publicacion-a-la-vista-008-cadencia-declarada-en-datos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md` (estado: aprobado), regla 18 y «Pendiente de arquitectura»
**Pruebas**: `docs/10-sistemas/interfaz/capas-de-informacion/pruebas.md`, CA-57 (la cadencia de cada vista viene de `data/`)
**Requisitos**: TR-panel-005
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado); ADR-0007 — Datos y convenciones (aprobado)
**Resumen del ADR**: la cadencia `diaria` o `paso` que declara cada dueño en `data/` decide la forma de publicar.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: forma según cadencia declarada en `data/` y tamaño; tipos de datos en `Simulation`; IDs ASCII.
- Prohibido: valores de cadencia escritos en el código.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] CA-PUB008-1: GIVEN los textos `diaria` y `paso` WHEN se parsean THEN dan las dos cadencias.
- [ ] CA-PUB008-2: GIVEN `Diaria`, `PASO`, ` paso `, `semanal`, vacío o nulo THEN se rechazan con `FormatException` (nulo: `ArgumentNullException`) que nombra el texto (confirmado por el usuario, 2026-12-05: tipos y formatos admitidos).
- [ ] CA-PUB008-3: `default(PublicationCadence)` no es una cadencia válida (valor «sin declarar») y usarlo para publicar lanza `InvalidOperationException` (confirmado por el usuario, 2026-12-05).
- [ ] CA-PUB008-4: GIVEN un dato `diaria` y otro `paso` falsos THEN el diario va por referencia (forma B) y el de paso se copia (forma A) o por trozo (forma C).
- [ ] Determinismo: sin impacto.
- [ ] Rendimiento: la cadencia se resuelve al cargar, no por paso.

## Notas de implementación
- No se crean archivos de `data/` de ningún sistema: cada dueño declara sus cadencias en su épica. Aquí, el tipo y su uso con datos de prueba.

## Fuera de alcance
- Historia 015: `refresco_panel_hz`.

## Archivos
- src/Simulation/Publication/PublicationCadence.cs
- src/Simulation/Publication/PublicationWriter.cs
- tests/Simulation.Tests/Publicacion/PublicationCadenceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~PublicationCadenceTests"` → `Con error: 12, Superado: 0, Total: 12`; `PublicationCadences.Parse` y `PublicationWriter.Publish` lanzan `NotImplementedException`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-003-formas-referencia-y-trozo.md; production/stories/registro-de-contenido/historia-005-convenciones-de-esquema.md
- Desbloquea: las capas y el panel de las épicas de Presentación

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
