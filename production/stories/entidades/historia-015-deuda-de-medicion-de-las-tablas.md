# Historia 015: Medición pendiente de las tablas

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-015
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado); criterios de ADR-0006
**Pruebas**: criterio 8 de ADR-0006
**Requisitos**: TR-determinismo-005
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado)
**Resumen del ADR**: tablas por columnas con presupuesto de compactación y recorrido.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation, tests
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: medir en `Release` y anotar máquina y cifras.
- Prohibido: meter la medida en la batería normal; cambiar resultados.
- Límite: 1,3-1,5 ns por fila medidos en la historia 002.

## Criterios de aceptación
- [x] TD-081: `Compact` e `IdAt` se vuelven a medir frente a los 1,3-1,5 ns por fila de la historia 002, con y sin índices enganchados. — `Compact_CostPerRow`, `IdAt_CostPerRow`; tablas en «Verde final»
- [x] TD-101: se mide `ColumnStorage.Append` a través de `InsertAt`; si el trabajo extra pasa de un 10 %, se optimiza sin cambiar el comportamiento. — `Append_OfIds_…`, `Append_OfMarks_…`; se superaba y se optimizó
- [x] Las cifras quedan anotadas en la historia. — «Evidencias»

## Notas de implementación
- Origen: revisiones de entidades 003 y 004; adelantada el 2026-12-05 sin esperar a SimCli (decisión del usuario: centrarse en la deuda).

## Fuera de alcance
- Soak y SimCli (historia 010).

## Archivos
- src/Simulation/Entities/ColumnStorage.cs
- tests/Simulation.Tests/Entities/TablePerformanceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: medida anotada; test xUnit si se optimiza.
**Fallo inicial** (lo rellena /dev-story):

Ejecutable de tests en `Release`, `DOTNET_TieredCompilation=0`: `TheGrass.Simulation.Tests.exe -explicit only -class TheGrass.Simulation.Tests.Entities.TablePerformanceTests -method "*Append*" -showLiveOutput`. El umbral del 10 % se supera:

```
Append_OfIds_CostsAtMostATenthMoreThanWritingTheRowDirectly [FAIL]
  Append of Id: median 9,06 ns/row · Direct append of Id: median 3,90 ns/row
  Append costs 132,3 % more than a direct write.
Append_OfMarks_CostsAtMostATenthMoreThanWritingTheRowDirectly [FAIL]
  Append of Boolean: median 7,75 ns/row · Direct append of Boolean: median 5,11 ns/row
  Append costs 51,5 % more than a direct write.
```

Esa referencia directa no tenía el ancho por fila del almacenamiento real, así que sumaba un coste ajeno a `InsertAt`. Se corrigió la referencia (segundo commit de test) y se repitió con el mismo código: sigue en rojo.

```
Append of Id: median 10,12 ns/row · Direct append of Id: median 5,41 ns/row
Append costs 87,1 % more than a direct write.
Append of Boolean: median 13,58 ns/row · Direct append of Boolean: median 8,57 ns/row
Append costs 58,5 % more than a direct write.
```
**Verde final** (lo rellena /dev-story):

`dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios · `dotnet test tests/Simulation.Tests`: 2005 superados, 0 con error, en Debug y en `Release` (las medidas son `Explicit` y salen como omitidas) · medidas explícitas en `Release`: 26 de 26.

**Máquina y método** (2026-12-05, equipo de desarrollo, i7-13700HX, `Release`, `DOTNET_TieredCompilation=0`, con otras sesiones posiblemente a la vez; mediana de 5 rondas; clase entera con `-parallel none`). Reproducible con `TablePerformanceTests`.

**`Compact`** (ns por fila; 10 % de bajas, una de cada diez; al menos 50 compactaciones y 20 M de filas por ronda; solo se cronometra `Compact`). Referencia de la historia 002: 1,3 / 1,3 / 1,5.

| Filas | Sin índices | `IdIndex` | `OwnerIndex` (10 filas por dueño) | Los dos |
|---|---|---|---|---|
| 1.000 | 3,88 | 12,17 | 14,66 | 21,69 |
| 100.000 | 3,17 | 14,56 | 9,94 | 21,91 |
| 1.000.000 | 3,42 | 43,76 | 26,28 | 72,95 |

Sin índices cuesta de 2,3 a 3 veces la cifra de la historia 002. La causa no se ha investigado y el código de aquella medida no se conservó, así que no se separa lo que es del cambio a `ColumnStorage` y lo que es del método. La historia no fija umbral para `Compact`: no se optimiza.

**`IdAt`** (ns por fila, lectura secuencial; entre corchetes, la misma lectura por el `Span` `Ids`). Los índices no cambian el camino.

| Filas | Sin índices | `IdIndex` | `OwnerIndex` | Los dos |
|---|---|---|---|---|
| 1.000 | 1,63 [0,45] | 1,29 [0,44] | 1,56 [0,34] | 1,22 [0,32] |
| 100.000 | 1,08 [0,34] | 1,09 [0,46] | 1,09 [0,31] | 1,27 [0,31] |
| 1.000.000 | 1,16 [0,31] | 1,15 [0,34] | 1,41 [0,48] | 1,23 [0,38] |

**`ColumnStorage.Append`** (ns por fila, capacidad ya reservada, 100.000 filas × 200 pasadas; «directa» es la réplica del test):

| Caso | Antes, por `InsertAt` | Directa (misma ejecución) | Trabajo extra | Después | Directa | Trabajo extra |
|---|---|---|---|---|---|---|
| ids | 10,12 | 5,41 | 87 % | 4,98 | 4,86 | 2,5 % |
| marcas (`bool`) | 13,58 | 8,57 | 58 % | 5,35 | 5,52 | −3 % |

El umbral del 10 % se superaba: se optimizó. Otras dos ejecuciones tras el cambio: ids 0,1 % y −4,8 %; marcas 8,7 % y −3,2 %. Con la compilación escalonada por defecto: ids 2,14 ns (−8 %) y marcas 1,92 ns (0,8 %). El código anterior no se midió con la compilación escalonada.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- Implementada por la propia sesión, sin subagente (`.claude/rules/sesiones.md`, «Sin subagentes por defecto»).
- `/story-readiness` no consta ejecutado.
- La referencia del test de `Append` se corrigió después del primer rojo (le faltaba el ancho por fila); el rojo se repitió con el código antiguo antes de volver a optimizar.
- `EntityTable.cs`, previsto en «Archivos», no ha cambiado.

## Decisiones propias
- Las medidas se versionan como tests `Explicit` de xUnit, fuera de la batería normal (`TablePerformanceTests.cs`).
- El «trabajo extra» de TD-101 se mide con la capacidad ya reservada, contra una réplica en el test del `Append` directo; las cifras con crecimiento solo se informan.
- El umbral del 10 % es una constante del test, tomada del criterio; solo se exige en `Release`.
- Con índices: «sin», `IdIndex`, `OwnerIndex` (10 filas por dueño, conjunto fijo de dueños) y los dos; tras cada compactación la tabla se rellena hasta su tamaño.
- No se optimiza `Compact` ni los índices: la historia solo fija umbral para `Append`.

## Dependencias
- Depende de: historias 006 y 014 de esta épica
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no hecho: no existe SimCli (desviación aceptada)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: no cambia nada visible
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 3 de 3 (aplazados: ninguno) · **Veredicto**: COMPLETE WITH NOTES
**Comprobado al cerrar**: `dotnet build` sin warnings; `dotnet test tests/Simulation.Tests` (Debug) 2005 de 2005; `dotnet format --verify-no-changes` sin cambios; en el historial, test (`3cf34fa`, `8d6fd89`) antes que `feat` (`d27af54`) y refactor aparte (`01cc606`).
**Desviaciones** (aceptadas por el usuario, 2026-12-05): soak no hecho (no existe SimCli); sin `/story-readiness`; la clase de medidas tiene unas 347 líneas, por encima del umbral orientativo de 300.
**Aviso nuevo del cierre** (posterior a la respuesta del usuario; no lo ha visto antes de cerrar): el umbral del 10 % de `Append` no se repite de forma estable. Tres ejecuciones de las medidas `*Append*` en `Release`, `DOTNET_TieredCompilation=0`, con otros cierres en marcha en el mismo equipo:

| Ejecución | ids, trabajo extra | marcas, trabajo extra |
|---|---|---|
| 1 | 13,1 % (rojo) | −0,1 % |
| 2 | 1,7 % | 11,0 % (rojo) |
| 3 | −2,5 % | 11,3 % (rojo) |

En cada ejecución falló una de las dos pruebas. Quedan lejos del 87 % y el 58 % de antes de optimizar. La causa de la variación no se ha investigado (la carga del equipo es una hipótesis).
**Evidencias**: `TablePerformanceTests` (medidas `Explicit`) y las tablas de «Verde final». Soak: no hay.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (en la sesión de desarrollo, sin cambios obligatorios). Sugerencias 1 (`Compact` 2,3-3 veces lo anotado) y 2 (coste con índices): las anota la sesión principal como deuda. Sugerencia 3: descartada. · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las medidas se versionan como tests `Explicit` de xUnit (`TablePerformanceTests.cs`) · se queda, 2026-12-05
- El umbral del 10 % solo se exige en `Release` (`TablePerformanceTests.cs`) · se queda, 2026-12-05
- `Compact` y los índices no se optimizan · se queda, 2026-12-05
