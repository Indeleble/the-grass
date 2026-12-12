# Historia 025: Factores de superficie por sustrato en tabla propia

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: main (sesión admin, sin rama de historia)
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), Parámetros
**Requisitos**: TR-cam-009
**ADR**: ADR-0007 (aprobado), §8 (dueño único) y capas de mods
**Versión del ADR**: 2026-12-07
**Origen**: `production/informes/revisiones/codigo-caminos-001-002-2026-12-12.md`, hallazgo 1
**Ensamblado**: Content
**APIs de Godot**: Ninguna

Primera de tres historias de corrección de 001-002 (025, 026 y 027): juntas pasan de 6 archivos. Aquí nace la tabla; la 026 retira la lista vieja de `movement.jsonc`.

## Criterios de aceptación
- [ ] Una tabla de caminos (`road_surfaces`, id = sustrato, `x-ref` a `substrates`) da el factor de superficie de cada sustrato del juego base, con los valores de antes.
- [ ] La carga rechaza un sustrato compuesto sin factor, nombrándolo, y un factor de un sustrato que no existe.
- [ ] Un mod que añade un sustrato con su factor carga y entra en el contenido; uno que lo añade sin factor queda fuera.

## Fuera de alcance
- Retirar `substrate_surface_factors` de `movement.jsonc` (026).
- La lista de cargadores copiada en tres sitios (hallazgo 6, raíz de composición de ADR-0029).

## Archivos
- data/logistics/roads/surfaces.jsonc
- data/logistics/roads/surfaces.schema.json
- src/Content/RoadSurfaceBinding.cs
- tools/SimCli/Program.cs
- tests: RoadSurfaceDataTests, DataFolderTests, WorldTimeDataTests

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test que valida `data/` contra su esquema, en verde.
**Fallo inicial**:
`dotnet test TheGrass.sln --filter "FullyQualifiedName~RoadSurfaceDataTests"`: 9 tests, los 9 en error.
```
ContentLoadException : logistics/roads/surfaces.schema.json [$] the file is missing
System.IO.FileNotFoundException : Could not find file '...\data\logistics\roads\surfaces.jsonc'.
Con error: 9, Superado: 0, Total: 9
```
**Verde final**:

## Dependencias
- Depende de: historias 001 y 002
- Desbloquea: historias 026 y 012

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
