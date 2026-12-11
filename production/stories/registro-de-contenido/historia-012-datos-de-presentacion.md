# Historia 012: Datos de presentación con el mismo cargador

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/registro-de-contenido-012-datos-de-presentacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), parámetros en `data/`
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b; criterios de ADR-0007 (Decisión 11)
**Requisitos**: TR-datos-007
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0011 — Presentación sin Godot (estado: aprobado)
**Resumen del ADR**: mismo formato, cargador y validador; los consumen `Presentation` y `Game`; pueden leer datos de simulación para validar, nunca al revés. `Content` no referencia `Presentation`.
**Versión del ADR**: ADR-0007 2026-11-30; ADR-0011 2026-12-01
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: datos de presentación tipados que entrega `Game`.
- Prohibido: `Content` referencia `Presentation`; `Presentation` referencia `Content`.
- Límite: dentro de la carga de la historia 011.

## Criterios de aceptación
- [ ] CA-RC012-1: GIVEN una tabla marcada como de presentación THEN se valida con los mismos pasos y errores que las de simulación y se entrega aparte del `ContentSet` de simulación.
- [ ] CA-RC012-2: GIVEN una tabla de presentación que cita un ID de simulación THEN se valida; GIVEN una tabla de simulación que cita una de presentación THEN es un error.
- [ ] CA-RC012-3: GIVEN el cambio de un valor de presentación THEN el hash del contenido de simulación no cambia.
- [ ] Determinismo: la simulación no recibe datos de presentación.
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- De la 023 (2026-12-05): todo `.jsonc` de la carpeta de contenido tiene que tener cargador; los datos de presentación se enlazan en el mismo cargador o van en otra carpeta. La convención `.schema.json` está escrita en `ParameterBinding.cs` y en `TableBinding.cs`: unificarla si se tocan.
- Los tipos concretos de presentación los define quien referencia `Content` (`Game`); el mecanismo es genérico.
- CA-RC012-3: [decisión del usuario, 2026-12-03: confirmada la recomendada: los datos de presentación no entran en el hash de simulación; ADR-0007 solo excluye expresamente los ajustes del jugador]
- Los ajustes del jugador quedan fuera.

## Fuera de alcance
- Crear `src/Presentation` y sus datos.

## Archivos
- src/Content/ContentLoader.cs
- src/Content/PresentationData.cs
- tests/Simulation.Tests/Datos/PresentationDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~PresentationDataTests`
```
System.NotImplementedException : The method or operation is not implemented.   (13 de 13)
Con error! - Con error: 13, Superado: 0, Total: 13
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
