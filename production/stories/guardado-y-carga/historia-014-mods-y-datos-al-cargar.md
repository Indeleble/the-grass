# Historia 014: Conjunto de mods y hash de `data/` al cargar

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r2-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 25; `partida/opciones-y-mods` (aprobada), reglas 19 y 20
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-36; criterios de ADR-0012 (validación 10)
**Requisitos**: TR-guardado-001, TR-guardado-012
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D12; ADR-0021 (estado: aprobado), D4, D9
**Resumen del ADR**: el orden y el conjunto de mods son los del guardado; mod ausente, de otro mayor o con error bloquea; hash de `data/` distinto con los mismos mods avisa y deja entrar. El ID es ASCII en minúsculas, dígitos y `_`; la versión, `MAYOR.MENOR.PARCHE`; la misma versión con otra huella de contenido avisa y deja entrar.
**Versión del ADR**: ADR-0012 2026-12-02; ADR-0021 2026-12-03
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el guardado registra mods con versión, orden y huella.
- Prohibido: sustituir un ID ausente.
- Límite: —

## Criterios de aceptación
- [ ] CA-36 (inicio y fin): GIVEN una partida con mods activos WHEN se guarda THEN registra semilla, tamaño, mods y versiones.
- [ ] CA-GUA014-1: mod ausente o de otro mayor bloquea; misma mayor con otra versión avisa y deja entrar; los mods activos no usados se desactivan para la partida.
- [ ] CA-GUA014-2: un ID que no sea ASCII en minúsculas, dígitos y `_`, o una versión que no sea `MAYOR.MENOR.PARCHE`, en la cabecera o en la lista recibida, se rechaza (`InvalidDataException` en la cabecera). `[decisión del usuario, 2026-12-03: confirmada la recomendada: el tipo de excepción]`
- [ ] CA-GUA014-3: GIVEN el mismo ID y versión con otra huella THEN avisa «el contenido del mod ha cambiado desde que se guardó» y deja entrar o cancelar; no bloquea por sí sola.
- [ ] Determinismo: mismo orden de carga que el guardado.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- `data/` la carga el anfitrión con `TheGrass.Content`; `Simulation` decide y recibe el `ContentSet`.
- En el MVP no hay cargador (ADR-0021 D12): la lista de mods presentes, con sus huellas, la entrega el anfitrión o el test. La huella real es de registro-de-contenido 014.

## Fuera de alcance
- Diálogo de mods: Presentación. Estado `mod:<id>` (historia 016). Recarga de mods de código (cargador, vertical slice).

## Archivos
- src/Simulation/Saving/ModSetCheck.cs
- src/Simulation/Saving/ILoadDecisions.cs
- src/Simulation/Saving/SaveHeader.cs
- tests/Simulation.Tests/Guardado/ModSetCheckTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ModSetCheckTests`: fallan con `System.NotImplementedException` (`ModSetCheck.Compare`, `Accept`, `AcceptData`); los de la cabecera y la escritura, con `Assert.Throws() Failure: No exception was thrown`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-006-cabecera.md; production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Desbloquea: historia 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
