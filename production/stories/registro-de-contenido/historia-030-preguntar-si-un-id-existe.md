# Historia 030: Preguntar si un ID de contenido existe

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-contenido-030
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: 2026-12-05 — sesión dev-contenido-030: cerrada con /story-done.

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007 y ADR-0003 (forma del comando)
**Requisitos**: TR-datos-001
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: `ContentSet` tipado e inmutable con IDs de texto traducidos a enteros.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la tabla sigue siendo inmutable.
- Prohibido: usar excepciones como control de flujo para saber si un ID existe.
- Límite: consulta sin asignaciones.

## Criterios de aceptación
- [x] TD-113: `IContentTable<T>` permite saber cuántas entradas hay y si un ID entero existe, sin excepción: el primero y el último válidos dan verdadero; el siguiente al último, uno negativo y `default` según la convención actual de IDs, lo que corresponda. — `ContentTableTests.Count_*` y `Contains_*`

## Archivos
- src/Simulation/Content/IContentTable.cs
- src/Simulation/Content/ContentTable.cs
- tests/Simulation.Tests/Datos/ContentTableTests.cs
- tests/Simulation.Tests/Entities/ContentRefColumnTests.cs (solo `ListedContent`: los miembros nuevos de la interfaz)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): 2026-12-05, con `Count` y `Contains` solo como firmas.
```
dotnet test TheGrass.sln --filter "FullyQualifiedName~ContentTableTests.Count_|FullyQualifiedName~ContentTableTests.Contains_" --logger "console;verbosity=minimal"
Con error ContentTableTests.Count_TableWithEntries_IsTheNumberOfEntries
Con error ContentTableTests.Count_EmptyTable_IsZero
Con error ContentTableTests.Contains_IdAroundTheEdgesOfTheTable_TellsWhetherItExists (id: 0, 2, 3, -1, int.MinValue, int.MaxValue)
Con error ContentTableTests.Contains_DefaultIdOnAnEmptyTable_IsFalse
   System.NotImplementedException : The method or operation is not implemented.
Con error! - Con error: 9, Superado: 0, Omitido: 0, Total: 9
```
**Verde final** (lo rellena /dev-story): 2026-12-05.
```
dotnet build TheGrass.sln            -> 0 advertencias, 0 errores
dotnet format --verify-no-changes    -> sin cambios
dotnet test TheGrass.sln             -> Simulation.Tests 2405 pasan, Presentation.Tests 55 pasan, 0 fallan
```
**Revisión de código** (/revisar-codigo, 2026-12-05, en la misma sesión): APPROVED WITH SUGGESTIONS.

## Desviaciones
- /soak-test aplazado hasta que exista SimCli (aceptado por el usuario).
- `IContentTable<T>` tiene `Count` y `Contains`, que el bloque de interfaces de ADR-0007 no recoge: ampliación aditiva pedida por la historia.

## Decisiones propias
- Nombres `Count` y `Contains(int)`; un ID válido es `0..Count-1` (confirmado por el usuario).
- `default(int)` es 0: existe en toda tabla con entradas y no existe en la tabla vacía; `ContentRefColumn.None` (-1) no existe.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-001-registro-por-id.md
- Desbloquea: el primer comando con un ID de contenido

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no ejecutado; desviación aceptada por el usuario
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Veredicto**: NOT ASSESSED (soak), cerrada aceptando las desviaciones · **Criterios**: 1 de 1 (aplazados: ninguno)
**Desviaciones** (aceptadas por el usuario):
- Sin /soak-test.
- Sin /story-readiness.
- Cuarto archivo: `tests/Simulation.Tests/Entities/ContentRefColumnTests.cs`.
- ADR-0007 no recoge `Count` ni `Contains`: la sesión principal añade una nota en el ADR (aprobada por el usuario; pendiente).
- Se lanzó por error un subagente vacío.

**Evidencias**: `ContentTableTests.Count_*` y `Contains_*`; al cerrar, build con 0 advertencias, `dotnet format --verify-no-changes` sin cambios y `dotnet test TheGrass.sln` con Simulation.Tests 2405 y Presentation.Tests 55 superados, 0 fallos (las pruebas de rendimiento salen como omitidas). En el historial, el test (c789c67) va antes que la implementación (12666f8); c11e9e5 ajusta después el test de la superficie pública.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Nombres `Count` y `Contains(int)`; un ID válido es `0..Count-1` (`src/Simulation/Content/IContentTable.cs`) · se queda, 2026-12-05
- `default(int)` (0) existe en toda tabla con entradas y no en la vacía; `ContentRefColumn.None` (-1) no existe · se queda, 2026-12-05
