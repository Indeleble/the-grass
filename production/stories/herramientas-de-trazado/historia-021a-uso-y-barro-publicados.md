# Historia 021a: Uso y barro de la región de la ficha, publicados

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 013b, montaje 019c-1 y render 029)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-021a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Origen**: primera mitad de la [021](historia-021-secciones-de-la-ficha-que-consultan-la-simulacion.md) (D114, ficha de consulta).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 16: uso frente a `umbral_sendero` y factores de la velocidad
**Requisitos**: TR-trazado-008
**ADR**: ADR-0016 (aprobado) D8 y nota del 2026-12-14 (D117): lo que una consulta lee tiene que estar publicado; ADR-0010 (aprobado); ADR-0029 (aprobado).
**Versión del ADR**: ADR-0010 2026-12-01; ADR-0016 2026-12-02; ADR-0029 2026-12-12
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Comprobado en el código (2026-12-16)**: el uso está en `WearLayer` y el barro en `MudState` (`src/Simulation/Roads/`); ninguno se publica. La región de la herramienta ya llega a los publicadores, también en pausa (014a).

## Criterios de aceptación
- [ ] CA-H021a-1: GIVEN una vista que declara unos trozos como región THEN la publicación lleva el uso (en milésimas) y el barro de las celdas de esos trozos, con los mismos valores que el estado en ese paso, y de ningún otro trozo.
- [ ] CA-H021a-2: un trozo de la región sin cambios de uso ni de barro reutiliza lo ya publicado; con la región vacía no se publica nada.
- [ ] CA-H021a-3: en pausa, una región nueva se publica con `StandAt`, sin ejecutar ningún paso.
- [ ] CA-H021a-4: el hash es el mismo con y sin región; lo publicado no se guarda.

`[PREGUNTA: aplicada la recomendada: se reutiliza ViewInterest.ToolRegionChunks para la región de la ficha, porque ficha y herramienta no están abiertas a la vez (019, CA-H019-1 y 5); no se añade otra región]`

## Archivos
Producción: 4, con tope de 5.
- src/Simulation/Publication/RoadGroundViewLayers.cs (nuevo: ids y forma de las capas)
- src/Simulation/Roads/RoadGroundPublisher.cs (nuevo)
- src/Simulation/Session/SessionRoads.cs (de montaje 019)
- src/Simulation/Session/SessionProcesses.cs (existe: registro)
- tests/Simulation.Tests/Roads/RoadGroundPublisherTests.cs (nuevo; no cuenta)

## Fuera de alcance
La consulta (021b-1) y su sección en la ficha (021b-2); clima y escalón abierto (sin dueño que consultar todavía).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 013b (registro de publicadores de caminos, mismos archivos: en serie; también con 024 por `SessionProcesses.cs`); montaje [019c-1](../montaje/historia-019c-1-uso-barro-agua-de-sitio-y-rejilla-en-la-raiz.md) (sin ella no hay uso ni barro en la partida); [render 029](../render-del-terreno-y-camara/historia-029-viewmirror-tolera-capas-que-no-replica.md) (publica capas de trozos que la réplica del valle no tiene); 014a (hecha).
- Desbloquea: 021b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
