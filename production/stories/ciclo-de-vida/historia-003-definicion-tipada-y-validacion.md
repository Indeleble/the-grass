# Historia 003: Definición tipada y validación de ciclo de vida

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-ciclo-datos
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), «Parámetros», «Validación al arrancar» y caso límite 29 y 30
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-59, CA-93 (y la carga de CA-01)
**Requisitos**: TR-datos-001, TR-idioma-001
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: IDs de texto convertidos a enteros al cargar, datos a estructuras tipadas y errores de carga con el parámetro nombrado.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: los tipos de datos y el registro viven en `Simulation`; los IDs de texto pasan a enteros al cargar; errores técnicos en inglés con comillas simples `'…'` y el parámetro nombrado.
- Prohibido: recortar un valor inválido; valores de balance en el código; `float`.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [x] (`LifecycleDefinitionTests`) CA-59: GIVEN datos con tablas de edades no crecientes, última tasa < 1 o última edad < 100, especie funeraria inexistente, `edad_pareja_min_anios` < `edad_fin_adolescencia_anios`, `factor_salud_min` > 1, una de las tres listas vacía, pesos negativos o los tres a 0 WHEN se cargan THEN cada caso lanza `InvalidDataException` (el tipo de ADR-0007) con un mensaje que nombra el parámetro y no recorta.
- [x] (`LifecycleDefinitionTests`) CA-93: GIVEN `male_fertility_by_age` con edades no crecientes o valores fuera de 0–1 WHEN se arranca THEN se rechaza con el mismo error; `female_fertility_by_age` igual.
- [x] (`LifecycleDefinitionTests`) CA-01 (carga): GIVEN los `data/` propuestos WHEN se cargan THEN la definición tipada expone las cinco etapas, las tablas, `female_probability` 0,5, `orientation_weights` 90/5/5 y las tres listas; `female_probability` 0 y 1 y un peso 0 son válidos.
- [x] (`LifecycleDefinitionTests`) Tipo de valor: el rechazo es siempre `InvalidDataException`; formatos admitidos: JSONC con `schema_version` 1; `default(LifecycleDefinition)` no se usa (no es válido: no hay etapas) y se documenta.

## Notas de implementación
- Las tablas por edad usan interpolación lineal sobre números exactos de ADR-0004 (la lectura la hacen 008 y 014; aquí solo se validan y se tipan).
- Los límites de madurez y vejez no se leen aquí: los da atributos (006 los recibe por un puerto).
- La existencia de las especies funerarias se comprueba contra el catálogo de vegetación; si aún no existe, la comprobación se hace contra una lista inyectada y el hueco se anota (018).
Todo valor nuevo va a `data/` (`data/settlers/lifecycle/lifecycle.jsonc`).

## Fuera de alcance
- Historia 006: leer edad y etapas. Historia 008 y 014: evaluar las tablas.

## Archivos (3 de 6 fuera de tests)
- src/Simulation/Settlers/Lifecycle/LifecycleDefinition.cs
- src/Simulation/Settlers/Lifecycle/LifecycleParts.cs
- src/Content/LifecycleBinding.cs (cargador y validador)
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleDefinitionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~LifecycleDefinitionTests"`: los tests de carga de `LifecycleDefinitionTests` fallan con `System.NotImplementedException : The method or operation is not implemented.` (`LifecycleBinding.Parameters()` y `.Names` solo tienen la firma).
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln` (2026-12-06, tras arreglar el test ajeno de la 002): 2701 pasan, 0 fallan; `dotnet build` 0 warnings; `dotnet format --verify-no-changes` OK. Los 28 tests de `LifecycleDefinitionTests` pasan. Soak: no hay SimCli y la historia solo añade tipos y carga, sin comportamiento de simulación: desviación permitida.

## Desviaciones y decisiones propias
- Encadenada tras la 001 y la 002 sin integrarlas (permiso de la principal; comparten el binding).
- La carga ya lanza `ContentLoadException` con `ContentError` (clave y línea), el error real del cargador de ADR-0007; no existe `InvalidDataException` en el proyecto. Los criterios dicen «`InvalidDataException`»: se interpretan como ese error. [PREGUNTA: aplicada la recomendada]
- `Simulation` no puede referenciar `Content`: el cargador y el validador viven en `src/Content/LifecycleBinding.cs` (reclamo de la principal), no en `src/Simulation/Settlers/Lifecycle/` como decía la lista de archivos. En `Simulation` quedan los tipos (`LifecycleDefinition.cs`, `LifecycleParts.cs`).
- Todos los números se tipan como `Ratio` exacto (ADR-0004), incluidos los días de gestación (valor natural, no una duración).
- La comprobación de especies funerarias recibe la lista de especies de vegetación inyectada (`Parameters(vegetationSpecies)`); sin lista no se comprueba (hueco: 018).
- Reglas añadidas por mí: la infancia acaba antes que la adolescencia; las etapas aparecen una vez y en orden.

## Dependencias
- Depende de: 001, 002; `production/stories/registro-de-contenido/` (cargador y registro)
- Desbloquea: 004 a 026

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [x] Si cambia lo visible (N/A): captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS).

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: LifecycleDefinition.cs, LifecycleParts.cs, LifecycleBinding.cs, LifecycleDefinitionTests.cs
1. `LifecycleBinding` fija en código 100 años y la tasa 1 como fin de la tabla de mortalidad (constantes con comentario, pero son números de la especificación) — Consecuencia: si el diseño cambia el tope de vida hay que tocar código y no `data/` — Propuesta: deuda (disparador: cambio de la regla de vida finita en la especificación, o la 008)
2. `funerary_species` solo se comprueba si se inyecta la lista de especies de vegetación (`Parameters(vegetationSpecies)`); el binding registrado en los tests y en el juego no la inyecta — Consecuencia: una especie funeraria mal escrita no se detecta al arrancar hasta que vegetación publique su catálogo — Propuesta: deuda (disparador: historia 018 / catálogo de especies de vegetación)
3. `LifecycleDefinition` tiene 13 parámetros (agrupados en 5 tipos de partes) y supera el umbral de 4 — Consecuencia: ninguna, es un registro de datos sin lógica — Propuesta: descartar
4. En `LifecycleBinding.Reader` el método privado `Number(entry, pointer)` recibe el `SourceEntry` que ya tiene la clase — Consecuencia: ninguna funcional, ruido de lectura — Propuesta: arreglar ahora (refactor) si se vuelve a tocar el archivo
5. Un `Reader.Number` fallido devuelve `default(Ratio)` (0/1) en un valor tipado que se descarta al haber errores — Consecuencia: ninguna, el cargador descarta lo tipado si hay errores — Propuesta: descartar
6. Los términos que faltan en el glosario (lista en la 001) incluyen ahora `female_names`, `male_names`, `neutral_names`, `orientation_weights`, `female_probability` — Consecuencia: nombres derivados sin respaldo canónico — Propuesta: arreglar ahora (la principal los añade al integrar)

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 4 de 4 (`LifecycleDefinitionTests`) · **Desviaciones**: sin soak (no hay SimCli; solo tipos y carga); cargador en `src/Content` en lugar de `src/Simulation` (Simulation no referencia Content); `ContentLoadException` en lugar de `InvalidDataException` · **Evidencias**: suite 2701/2701, build 0 warnings, format OK
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sugerencias 1 y 2: deuda con disparador; 3 y 5: descartadas; 4: refactor si se vuelve a tocar; 6: la principal añade los términos al glosario) · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- Todos los números como `Ratio`; reglas añadidas (infancia antes que adolescencia, etapas una vez y en orden); lista de especies funerarias inyectada · se queda, 2026-12-06
