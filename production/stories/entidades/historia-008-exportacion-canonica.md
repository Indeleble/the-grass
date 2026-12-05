# Historia 008: Exportación canónica de las tablas al hash

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-entidades-008
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), mismo estado al cargar; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterio 3 de ADR-0006
**Requisitos**: TR-determinismo-005 (orden de colecciones)
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D8; ADR-0002 D11; ADR-0012 D1
**Resumen del ADR**: `siguiente_id`, número de filas y columnas en orden de id con campos fijos; contenido como ordinal sobre una lista de textos escrita delante; `double` validados; nada derivado.
**Versión del ADR**: ADR-0006 2026-12-01; ADR-0012 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entidades en orden de id; escritor canónico; cada sistema exporta sus columnas; contenido como ordinal sobre una lista de IDs de texto; contador por tabla que se exporta; ids `long`; índices derivados fuera.
- Prohibido: guardar enteros de carga, filas o índices.
- Límite: sin presupuesto propio; MB/s anotados.

## Criterios de aceptación
- [ ] CA-E008-1: una tabla con columnas de dos sistemas escribe contador, recuento, ids y columnas en orden fijo; dos historias distintas de altas y bajas con el mismo resultado dan los mismos bytes.
- [ ] CA-E008-2: una columna de referencias a contenido escribe la lista de textos y ordinales; cargar el contenido en otro orden no cambia los bytes.
- [ ] CA-E008-3: la escritura en bloque de columnas de primitivos da los mismos bytes que campo a campo; un struct con relleno se rechaza (`InvalidOperationException`) y un NaN o infinito → `ArgumentException`. `[PREGUNTA: aplicada la recomendada: excepciones]`
- [ ] Exportar con filas marcadas sin compactar → `InvalidOperationException`; una tabla vacía exporta contador y recuento 0.

## Notas de implementación
- La capacidad, las marcas y los índices no se exportan.

## Fuera de alcance
- Historia 009: importación.

## Archivos
- src/Simulation/Entities/TableExport.cs
- src/Simulation/Entities/ContentRefColumn.cs
- tests/Simulation.Tests/Entities/TableExportTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
```
dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TableExportTests|FullyQualifiedName~ContentRefColumnTests|FullyQualifiedName~CanonicalBlockTests"
System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Entities.TableExport.WriteOwnedRows[TId](...)   (y WriteRows)
  at TheGrass.Simulation.Entities.ContentRefColumn.Write[TContent](...)
Assert.Throws() Failure: Exception type was not an exact match
Expected: typeof(System.InvalidOperationException) | typeof(System.ArgumentException)
Actual:   typeof(System.NotImplementedException)
  at TheGrass.Simulation.Hashing.CanonicalBlock.WriteBlock[T](...)
Con error: 33, Superado: 0, Omitido: 0, Total: 33
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 003, 004 y 005 de esta épica (production/stories/entidades/); production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md; production/stories/registro-de-contenido/historia-001-registro-por-id.md
- Desbloquea: historia 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
