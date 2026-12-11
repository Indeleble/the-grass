# Historia 023: Publicación de los datos del colono

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r1-ciclo
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: 2026-12-11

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
- [x] CA-83: GIVEN un colono con padres y pareja que muere WHEN se consultan sus datos años después THEN siguen publicados nombre, padres, pareja (congelada) y un id estable igual al de en vida, nunca reutilizado. — `Publish_AfterADeath_KeepsNameParentsPartnerAndId`
- [x] CA-67 y CA-17 (datos): GIVEN un colono publicado THEN el dato incluye sexo (la orientación se publica pero la interfaz no la muestra), estado «Embarazada» sin fecha de parto, y para un difunto el estado de su árbol (vivo, muerto, tocón, sin árbol, pendiente), fecha, edad y causa. — `Publish_APregnantSettler_SaysSoWithNoDueDate`, `Publish_ADeadSettler_SaysWhenAtWhatAgeOfWhatAndTheTree` (el árbol va «sin árbol» hasta 019 a 021)
- [x] CA-68 (datos): GIVEN la publicación del resumen THEN lleva colonos por etapa, nacimientos y muertes de ayer y la edad media al morir de los fallecidos, y nada que proyecte futuro. — `Publish_TheSummary_CountsStagesYesterdayAndTheMeanAgeAtDeath`, `Publish_OnTheFirstDay_CountsNoBirthOfTheFounders`
- [x] Determinismo: el hash coincide con y sin suscriptor de la publicación. — `Publish_DoesNotChangeTheHash`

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
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` OK; `dotnet test TheGrass.sln`: Presentation 627/627; Simulation 5340/5341. El fallo es `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo con la máquina cargada); aislado pasa.

**Desviaciones**: sin /soak-test (SimCli no existe). `publication_cadence` está en `data/` y en su esquema, pero **no se carga a un tipo**: el binding vive en `src/Content`, reclamado por otra sesión en esta ronda. Hoy la forma de cada dato la fija el código y cambiar el valor en `data/` no tiene efecto. No se toca `src/Simulation/Publication/`.

**Decisiones propias** `[PREGUNTA: aplicada la recomendada]`:
1. Lo que cambia por paso (edad, etapa, embarazo) va en una fila por vivo; las fichas de vivos y el registro de fallecidos son objetos inmutables que se rehacen solo cuando cambia una ficha (ADR-0010 D6), no una vez al día.
2. «Ayer» es el día de juego anterior según el contador de cada suceso. Un nacimiento lleva el contador del cierre, así que cuenta en el día que cierra; una muerte por sorteo se aplica en el paso siguiente y cuenta en el día que empieza.
3. La edad media al morir es un `double` en años (solo publicación, no entra en el estado).
4. Sin árboles todavía, todo fallecido se publica «sin árbol» (`FuneraryTreeState.None`).
5. El nombre se publica como texto (nombre propio) y la causa como `reasons.lifecycle.<causa>`.
6. `SettlerTable.Revision` (nuevo, derivado) avisa de que una ficha cambió.

**Archivos reales**: `SettlerPublication.cs`, `LifecycleSummary.cs`, `SettlerTable.cs`, `lifecycle.jsonc`, `lifecycle.schema.json`.

## Revisión de código
Autorrevisión (misma sesión que implementó). Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `SettlerPublication.cs`, `LifecycleSummary.cs`, `SettlerTable.cs`, datos
ADR-0010 D3 y D6: conforme; el publicador no escribe estado, no tira azar ni envía comandos; sin Godot; test antes que `feat`.
1. `publication_cadence` no se carga ni se lee — Consecuencia: quien la cambie en `data/` o en un mod no ve efecto — Propuesta: deuda (disparador: la próxima historia que toque `LifecycleBinding` o la del panel del colono).
2. La edad y la etapa de cada vivo se calculan dos veces por paso (filas y resumen) — Consecuencia: coste doble en la fase 7 — Propuesta: deuda (disparador: primera medida del coste de publicar con SimCli).
3. El registro de fallecidos y el resumen recorren todas las fichas tras cada cambio de ficha — Consecuencia: con miles de fallecidos, un paso con nacimiento o muerte cuesta más — Propuesta: deuda (disparador: la misma medida).
4. Nadie compone aún `SettlerPublication` (necesita `LifecycleSavableState.NameOf`) — Consecuencia: ninguna — Propuesta: descartar (lo hará la historia que monte la partida).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 004, 006, 009, 017; `production/stories/publicacion-a-la-vista/`
- Desbloquea: panel del colono (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (no existe SimCli); `publication_cadence` en `data/` sin cargar; `SettlerTable.cs` y el esquema además de la lista (5 de producción) · **Evidencias**: `SettlerPublicationTests`; test `5d520b48` antes que feat `6f661fe5`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-380, TD-381, TD-382

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
