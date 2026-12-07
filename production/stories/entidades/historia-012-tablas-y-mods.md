# Historia 012: Mods y tablas: reglas de los lectores de `ModApi`

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-012
> **Versión del manifiesto**: 2026-12-06d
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
- [x] CA-E012-1: GIVEN las interfaces lectoras de `ModApi` (`I*Reader`) THEN ningún miembro tiene setter ni devuelve un tipo ajeno a la BCL de valores y a `ModApi`, ni un array o colección mutable. — `ModApi_Readers_OnlyHandOutValues` (hoy `ModApi` no tiene ningún lector: pasa sin nada que mirar)
- [x] CA-E012-2: GIVEN interfaces de prueba que incumplen cada regla THEN el comprobador las detecta y nombra el miembro. — `ReaderViolations_BrokenRule_NamesTheMember`, `LifecycleViolations_DirectLifecycleOrStorage_NamesTheMember`
- [x] CA-E012-3: GIVEN la superficie de `ModApi` THEN no hay ningún miembro para crear, destruir o adjuntar columnas a entidades: las altas y bajas son comandos. — `ModApi_Surface_HasNoEntityLifecycleNorColumns`
- [x] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- El orden estable (por ID) de cada enumeración lo prueba la historia que añade ese lector.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: la historia entrega el test de reglas; ADR-0021 deja los lectores concretos a cada sistema]`
- Sin cambiar ADR-0006.

## Fuera de alcance
- Lectores concretos y fachadas de comandos. Carga de mods.

## Archivos
- tests/Simulation.Tests/Architecture/ModApiReaderRulesTests.cs
- tests/Simulation.Tests/Architecture/ModApiReaderFixtures.cs
- tests/Simulation.Tests/Architecture/ModApiReaderRules.cs (el comprobador, aparte como `ModApiSurface.cs`)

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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 2860 + 236 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK.
Segundo ciclo (hueco visto en la revisión): `ReaderViolations_BrokenRule_NamesTheMember(IGenericFixtureReader, "Find")` falló (1 de 31) en `9e7f124` y pasa en `8c24ed8`.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-023-suscriptores-de-mod.md (`ITimeReader`)
- Desbloquea: los lectores de cada sistema

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A: solo tests; además SimCli no existe.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ModApiReaderRules.cs, ModApiReaderRulesTests.cs, ModApiReaderFixtures.cs
La hizo la misma sesión que implementó (sin subagentes).
1. Los archivos están en `tests/Simulation.Tests/Arquitectura/`, la ruta de la historia y del reclamo, pero la carpeta del proyecto es `Architecture/` (ADR-0026) — Consecuencia: queda una carpeta en español, contra «Idioma» de `CLAUDE.md` — Propuesta: arreglar al integrar con `git mv` de los tres archivos (el espacio de nombres ya es `…Tests.Architecture`; no cambia ninguna línea).
2. De un struct devuelto por un lector se miran propiedades y campos, no métodos (`ModApiReaderRules.cs`, `ContentsAreValues`) — Consecuencia: un struct con un método que devuelva un array pasaría el test; solo lo vería la lista dorada en revisión — Propuesta: deuda (disparador: primer struct con métodos propios que devuelva un lector).
3. Las altas y bajas directas se reconocen por el verbo del nombre (`ChangesEntities`) — Consecuencia: un método que escriba con otro verbo (`Make…`, `Spend…`) pasaría — Propuesta: deuda (disparador: primera fachada de comandos de `ModApi`).
4. `CommandTicket` se reconoce por su nombre en texto porque el tipo aún no existe — Consecuencia: un tipo homónimo que no sea el recibo se daría por bueno — Propuesta: deuda (disparador: la historia que añada `CommandTicket`; usar `typeof`).

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 3 de 3 y rendimiento · **Evidencias**: `ModApiReaderRulesTests`
**Desviaciones**:
- Dependencia sin hacer: bucle-y-hash 023 (`ITimeReader`) sigue `Lista`. El comprobador se prueba con interfaces de prueba y recogerá `ITimeReader` cuando exista. [PREGUNTA: aplicada la recomendada: seguir asumiendo el riesgo]
- Manifiesto: la historia citaba 2026-12-03c; se releyó la sección `ModApi` de 2026-12-06d, sin contradicciones. [PREGUNTA: aplicada la recomendada: actualizar la versión]
- Cierre sin soak: no cambia `src/` ni `data/`, y SimCli no existe.
- Carpeta `Arquitectura/` (sugerencia 1 de la revisión).

**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
Cada una está en `ModApiReaderRules.cs` y obliga a las historias que añadan lectores.
- Valores admitidos: `bool`, enteros de 8 a 64 bits, `string`, enums y structs de `ModApi`, y sus `Nullable`. Sin `float`, `double` ni `decimal`. [PREGUNTA: aplicada la recomendada: la lista de ADR-0021 D7]
- La única colección admitida es `ImmutableArray<T>`; `IReadOnlyList<T>` e `IEnumerable<T>` se rechazan porque pueden ser vistas vivas. [PREGUNTA: aplicada la recomendada: solo copias inmutables]
- Un lector no tiene métodos `void`, eventos ni retornos `ref`, ni devuelve clases u otros lectores. [PREGUNTA: aplicada la recomendada: solo valores]
- En una interfaz, un método que empiece por `Add`, `Create`, `Delete`, `Destroy`, `Despawn`, `Insert`, `Kill`, `Remove` o `Spawn` debe devolver `CommandTicket`; `Attach` y `Detach`, nunca; ningún nombre público lleva `Column`, `Row` ni `Table`. [PREGUNTA: aplicada la recomendada: detección por nombre]
