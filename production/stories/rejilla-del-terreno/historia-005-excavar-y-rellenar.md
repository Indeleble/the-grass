# Historia 005: Excavar y rellenar con volumen exacto

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-rejilla-2
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D3, D7 y D8
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-terra-003, TR-terra-010 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado); ADR-0003 D6 (aprobado); ADR-0004 (aprobado)
**Resumen del ADR**: se edita solo por `ITerrainEditor`, que valida sin mutar y aplica sin poder fallar, en orden canónico; el volumen es diferencia de alturas por área, en cm³.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ITerrainEditor` solo en manejadores de comandos.
- Prohibido: guardar una altura en `float`; modificar la base de la columna.
- Límite: aplicar es lineal en las celdas de la edición.

## Criterios de aceptación
- [ ] GIVEN el ejemplo de ADR-0008 D3 WHEN se aplican en orden excavar 2000 u, rellenar 5000 u de X, excavar 6000 u y rellenar con lo sacado THEN superficie, vista de la columna y volumen devuelto coinciden en cada paso con su tabla (1 u = 400 cm³).
- [ ] GIVEN un relleno del mismo sustrato y estado de suelo que el estrato de arriba WHEN se apila THEN se fusionan en una fila.
- [ ] GIVEN una edición de varias celdas con una bloqueada o fuera del mapa WHEN se comprueba THEN `CanApply` devuelve el motivo y no cambia ninguna celda.
- [ ] GIVEN `ITerrainEditor` WHEN corre el test de arquitectura THEN solo lo reciben manejadores de comandos (hereda de `IOwnerWriteAccess`).
- [ ] Determinismo: las celdas se recorren por índice creciente aunque lleguen en otro orden.
- [ ] Rendimiento: medir aplicar 10 000 celdas y anotar la cifra.

## Notas de implementación
- `TerrainEdit` es un `readonly struct` que se pasa por `in`; definir sus motivos de rechazo.
- Volumen en `long`, `checked` en Debug.
- Los comandos de terraformación (`editar_tramo`) no son de esta épica: aquí solo la operación del dueño.

## Fuera de alcance
- Historia 006: conjunto de cambios y versiones.
- Terraformación: comandos, acopios y trabajo.

## Archivos
- src/Simulation/World/Terrain/ITerrainEditor.cs
- src/Simulation/World/Terrain/TerrainEdit.cs
- src/Simulation/World/Terrain/TerrainEditor.cs
- src/Simulation/World/Terrain/FillStrata.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- tests/Simulation.Tests/World/Terrain/TerrainEditTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~TerrainEdit"`, con `TerrainEditor` sin implementar e `ITerrainEditor` sin heredar de `IOwnerWriteAccess`.

```
Con error TerrainEditTests.CanApply_AnAcceptableEdit_ChangesNothing
  System.NotImplementedException : 256
    at TheGrass.Simulation.World.Terrain.TerrainEditor.CanApply(...)
Con error TerrainEditorArchitectureTests.ITerrainEditor_IsAnOwnerWriteAccess
  Assert.True() Failure — Expected: True, Actual: False
Con error! - Con error: 28, Superado: 2, Omitido: 0, Total: 30
```

Los 2 que pasan en rojo son la búsqueda de arquitectura (aún nadie pide el editor) y el test que comprueba la propia búsqueda.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 004
- Desbloquea: historia 006; épica de terraformación

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
