# Historia 003: Definición tipada y validación de ciclo de vida

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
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
- [ ] CA-59: GIVEN datos con tablas de edades no crecientes, última tasa < 1 o última edad < 100, especie funeraria inexistente, `edad_pareja_min_anios` < `edad_fin_adolescencia_anios`, `factor_salud_min` > 1, una de las tres listas vacía, pesos negativos o los tres a 0 WHEN se cargan THEN cada caso lanza `InvalidDataException` (el tipo de ADR-0007) con un mensaje que nombra el parámetro y no recorta.
- [ ] CA-93: GIVEN `male_fertility_by_age` con edades no crecientes o valores fuera de 0–1 WHEN se arranca THEN se rechaza con el mismo error; `female_fertility_by_age` igual.
- [ ] CA-01 (carga): GIVEN los `data/` propuestos WHEN se cargan THEN la definición tipada expone las cinco etapas, las tablas, `female_probability` 0,5, `orientation_weights` 90/5/5 y las tres listas; `female_probability` 0 y 1 y un peso 0 son válidos.
- [ ] Tipo de valor: el rechazo es siempre `InvalidDataException`; formatos admitidos: JSONC con `schema_version` 1; `default(LifecycleDefinition)` no se usa (no es válido: no hay etapas) y se documenta.

## Notas de implementación
- Las tablas por edad usan interpolación lineal sobre números exactos de ADR-0004 (la lectura la hacen 008 y 014; aquí solo se validan y se tipan).
- Los límites de madurez y vejez no se leen aquí: los da atributos (006 los recibe por un puerto).
- La existencia de las especies funerarias se comprueba contra el catálogo de vegetación; si aún no existe, la comprobación se hace contra una lista inyectada y el hueco se anota (018).
Todo valor nuevo va a `data/` (`data/settlers/lifecycle/lifecycle.jsonc`).

## Fuera de alcance
- Historia 006: leer edad y etapas. Historia 008 y 014: evaluar las tablas.

## Archivos
- src/Simulation/Settlers/Lifecycle/LifecycleDefinition.cs
- src/Simulation/Settlers/Lifecycle/LifecycleDefinitionLoader.cs
- src/Simulation/Settlers/Lifecycle/LifecycleDefinitionValidator.cs
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleDefinitionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~LifecycleDefinitionTests"`: los tests de carga de `LifecycleDefinitionTests` fallan con `System.NotImplementedException : The method or operation is not implemented.` (`LifecycleBinding.Parameters()` y `.Names` solo tienen la firma).
**Verde final** (lo rellena /dev-story):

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
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
