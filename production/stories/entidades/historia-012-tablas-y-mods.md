# Historia 012: Mods y tablas: reglas de los lectores de `ModApi`

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-012
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), mods de código
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e; ADR-0021 «Pautas de implementación» (Llamadas)
**Requisitos**: TR-mods-002
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D7; ADR-0006 «Determinismo y mods» y P6 (estado: aprobado)
**Resumen del ADR**: un lector de `ModApi` devuelve valores (enteros, tipos de `ModApi.Numerics`, IDs de entidad `long`, IDs de contenido en texto) en orden estable; nunca tablas, tipos de `Simulation`, colecciones vivas ni el entero de carga. Un mod no adjunta columnas: su estado es privado. Cada lector concreto llega con la historia de su sistema.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0006 2026-12-01
**Ensamblado**: ModApi (solo el test)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ModApi` no expone tablas, filas ni columnas internas.
- Prohibido: interfaces de escritura de estado ajeno.
- Límite: —

## Criterios de aceptación
- [ ] CA-E012-1: GIVEN las interfaces lectoras de `ModApi` (`I*Reader`) THEN ningún miembro tiene setter ni devuelve un tipo ajeno a la BCL de valores y a `ModApi`, ni un array o colección mutable.
- [ ] CA-E012-2: GIVEN interfaces de prueba que incumplen cada regla THEN el comprobador las detecta y nombra el miembro.
- [ ] CA-E012-3: GIVEN la superficie de `ModApi` THEN no hay ningún miembro para crear, destruir o adjuntar columnas a entidades: las altas y bajas son comandos.
- [ ] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- El orden estable (por ID) de cada enumeración lo prueba la historia que añade ese lector.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: la historia entrega el test de reglas; ADR-0021 deja los lectores concretos a cada sistema]`
- Sin cambiar ADR-0006.

## Fuera de alcance
- Lectores concretos y fachadas de comandos. Carga de mods.

## Archivos
- tests/Simulation.Tests/Arquitectura/ModApiReaderRulesTests.cs
- tests/Simulation.Tests/Arquitectura/ModApiReaderFixtures.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~ModApiReaderRulesTests`, con el comprobador solo en firmas:
```
ModApiReaderRulesTests.ModApi_Readers_OnlyHandOutValues [FAIL]
ModApiReaderRulesTests.ReaderViolations_BrokenRule_NamesTheMember(IListFixtureReader, "Ids") [FAIL]
ModApiReaderRulesTests.LifecycleViolations_DirectLifecycleOrStorage_NamesTheMember(ICreatingFixture, …) [FAIL]
System.NotImplementedException : The method or operation is not implemented.
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-023-suscriptores-de-mod.md (`ITimeReader`)
- Desbloquea: los lectores de cada sistema

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
