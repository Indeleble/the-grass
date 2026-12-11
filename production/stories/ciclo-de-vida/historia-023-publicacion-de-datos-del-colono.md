# Historia 023: Publicación de los datos del colono

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/ciclo-de-vida-023-publicacion-de-datos-del-colono
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 25 y «Requisitos de interfaz» (solo los datos)
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-83 (completo), CA-17 (consulta), CA-67 y CA-68 (la parte de datos, no el panel)
**Requisitos**: TR-ciclo-003, TR-idioma-002
**ADR**: ADR-0010 — Publicación a la vista (estado: aprobado); ADR-0027 D5 (estado: aprobado)
**Resumen del ADR**: cada dueño publica solo lo suyo por `IStatePublisher` en la fase 7, en forma A, B, C o D según cadencia declarada en `data/`; los textos se publican como IDs, claves y parámetros; el sexo sale de la ficha para la concordancia.
**Versión del ADR**: ADR-0010 2026-12-01 · ADR-0027 2026-12-05
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: se publican por colono, también de los fallecidos: nombre, sexo y orientación, padres, pareja (congelada), id estable, edad (entera al mostrar), etapa, estado y causa como clave y parámetros; la cadencia (`daily` o `step`) de cada dato que lee el panel se declara en `data/`; resumen de la colonia: colonos por etapa, nacidos y muertos de ayer, edad media al morir; el hash es el mismo con y sin publicación.
- Prohibido: «esperanza de vida» proyectada, fecha de parto, previsiones; textos traducidos dentro de la publicación.
- Límite: coste de publicar por cadencia declarada; sin copia por paso de los miles de fichas de fallecidos (forma B o C).

## Criterios de aceptación
- [ ] CA-83: GIVEN un colono con padres y pareja que muere WHEN se consultan sus datos años después THEN siguen publicados nombre, padres, pareja (congelada) y un id estable igual al de en vida, nunca reutilizado.
- [ ] CA-67 y CA-17 (datos): GIVEN un colono publicado THEN el dato incluye sexo (la orientación se publica pero la interfaz no la muestra), estado «Embarazada» sin fecha de parto, y para un difunto el estado de su árbol (vivo, muerto, tocón, sin árbol, pendiente), fecha, edad y causa.
- [ ] CA-68 (datos): GIVEN la publicación del resumen THEN lleva colonos por etapa, nacimientos y muertes de ayer y la edad media al morir de los fallecidos, y nada que proyecte futuro.
- [ ] Determinismo: el hash coincide con y sin suscriptor de la publicación.

## Notas de implementación
- La interfaz (panel, lista, filtros y teclado, CA-67 a CA-69) es de Presentación; esta historia entrega el dato.
- Cadencia por dato en `data/settlers/lifecycle/lifecycle.jsonc` (clave `publication_cadence`; nombre por glosario).
- **Actualización 2026-12-08:** la causa se publica como clave y parámetros, nunca como frase: `natural_causes` (antes `risk`), `water_deprivation`, `food_deprivation`, `heat_deprivation` o la de un mod. Forma recomendada de la clave: `reasons.lifecycle.<causa>` (ADR-0027 D2); los textos son de la historia 029. La ficha de una muerte por sorteo muestra solo «Causas naturales».

## Fuera de alcance
- El panel y la lista de colonos (Presentación). Historia 022: aviso.

## Archivos
- src/Simulation/Settlers/Lifecycle/SettlerPublication.cs
- src/Simulation/Settlers/Lifecycle/LifecycleSummary.cs
- data/settlers/lifecycle/lifecycle.jsonc (cadencias; ya creado por la 001)
- tests/Simulation.Tests/Settlers/Lifecycle/SettlerPublicationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde; /soak-test (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SettlerPublicationTests"`: con las firmas vacías, 8 fallan y 0 pasan; 7 por `System.NotImplementedException` en `SettlerPublication.Publish` y `Data_DeclaresTheCadenceOfEachPublishedDatum` por `KeyNotFoundException` (no existe `publication_cadence`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 004, 006, 009, 017; `production/stories/publicacion-a-la-vista/`
- Desbloquea: panel del colono (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
