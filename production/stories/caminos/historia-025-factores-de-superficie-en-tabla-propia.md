# Historia 025: Factores de superficie por sustrato en tabla propia

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] Una tabla de caminos (`road_surfaces`, id = sustrato, `x-ref` a `substrates`) da el factor de superficie de cada sustrato del juego base, con los valores de antes.
- [x] La carga rechaza un sustrato compuesto sin factor, nombrándolo, y un factor de un sustrato que no existe.
- [x] Un mod que añade un sustrato con su factor carga y entra en el contenido; uno que lo añade sin factor queda fuera.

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
**Verde final**: `dotnet build` sin warnings, `dotnet format --verify-no-changes` en verde y `dotnet test TheGrass.sln` al cerrar las tres historias: 7.666 pasan, 0 fallan, 1 omitido. SimCli `--seed 1 --days 1`: `total=0c0c57747ca2133c`, igual que antes; cambia el `data_hash`.

## Dependencias
- Depende de: historias 001 y 002
- Desbloquea: historias 026 y 012

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Desviaciones
- Implementada en `main`, sin rama de historia, por encargo de la sesión principal.
- Sin /soak-test: no cambia el estado de la simulación (mismo hash de estado); la batería completa se pasó una vez para las tres historias.

## Decisiones propias
- Nombres: tabla `road_surfaces`, archivo `logistics/roads/surfaces.jsonc`, validador `road_surfaces.complete`.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: RoadSurfaceBinding, surfaces.jsonc y esquema, SimCli/Program.cs, RoadSurfaceDataTests
1. El validador de «todo sustrato tiene factor» hay que registrarlo a mano en cada cargador (las tablas no traen validadores). — Consecuencia: una raíz de composición que lo olvide deja pasar el hueco sin error. — Propuesta: deuda (disparador: raíz de composición de ADR-0029, junto con el hallazgo 6).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
