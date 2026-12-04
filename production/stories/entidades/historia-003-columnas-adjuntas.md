# Historia 003: Columnas adjuntas con un dueño cada una

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-entidades-003
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md` (estado: aprobado), atributos por colono; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e2 (cada proceso escribe lo suyo); criterio 7 de ADR-0006
**Requisitos**: TR-colonos-001
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D2, D4
**Resumen del ADR**: la tabla tiene un dueño de la identidad; otros sistemas tienen columnas adjuntas alineadas fila a fila, cada una con un único escritor; el valor inicial lo pone el dueño de la columna.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: reglas como funciones puras sobre `ref`/`in` de structs; el proceso es el adaptador; columnas de plantas y montones solo `unmanaged`.
- Prohibido: escribir columnas de otro sistema; altas, bajas o compactación durante un recorrido; guardar una fila entre pasos.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-E003-1: tras altas, bajas y compactación aleatorias, todas las columnas tienen la longitud de la tabla y cada fila sigue con su id.
- [ ] CA-E003-2: una columna adjunta se declara con su sistema dueño y valor inicial; las filas nuevas y las ya existentes lo reciben; los demás obtienen solo la vista de lectura.
- [ ] CA-E003-3: columna ancha de `filas × ancho` con ancho fijado al crearla (atributos × categorías), alineada igual; ancho ≤ 0 → `ArgumentOutOfRangeException`.
- [ ] Tipo de valor: sistema dueño vacío → `ArgumentException`; añadir columnas con el registro de la tabla cerrado → `InvalidOperationException`; sin valor inicial, la fila nueva recibe `default`. `[PREGUNTA: aplicada la recomendada]`

## Notas de implementación
- Los mods no adjuntan columnas: su estado es privado (ADR-0021 D7; historia 012).
- Esta historia fija la regla de recorrido de las columnas (de la revisión de la 002, TD-062): los `Span<T>` de 0 a `Count` incluyen las filas marcadas y no están protegidos, así que o se recorre con `LiveRows`, o se consulta `IsRemoved` mientras haya marcas pendientes.
- Si las columnas admiten structs con referencias, `Column.RemoveRows` tiene que limpiar la cola que queda libre al compactar, que hoy conserva valores antiguos (TD-063).

## Fuera de alcance
- Tablas hijas (historia 004).

## Archivos
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/Column.cs
- src/Simulation/Entities/WideColumn.cs
- tests/Simulation.Tests/Entities/AttachedColumnTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~AttachedColumnTests" --logger "console;verbosity=minimal"` con las firmas sin comportamiento:
```
Con error AttachedColumnTests.AddColumn_OnATableWithRows_GivesTheInitialValueToOldAndNewRows
   System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.Entities.EntityTable`1.AddColumn[T](String ownerSystemId, T initialValue)
Con error AttachedColumnTests.AddWideColumn_WidthNotPositive_Throws(width: 0)
   Expected: typeof(System.ArgumentOutOfRangeException)
   Actual:   typeof(System.NotImplementedException)
Con error! - Con error: 24, Superado: 2, Omitido: 0, Total: 26
```
Los 2 que pasan en rojo son `ReadOnlyViews_OfferNoWayToWrite` (dos tipos): comprueban la superficie pública de las vistas, que ya fijan las firmas; guardan contra que se les añada escritura.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/entidades/historia-002-bajas-y-compactacion.md
- Desbloquea: historias 004 y 008 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
