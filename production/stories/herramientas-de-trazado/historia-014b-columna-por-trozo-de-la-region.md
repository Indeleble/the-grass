# Historia 014b: La columna completa de los trozos de la región

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-15

## Contexto
**Origen**: mitad de la [014](historia-014-columna-de-la-region-de-la-herramienta.md). D114: el coste de un camino necesita la columna de los trozos que toca el plano.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0010 (aprobado) D8 y nota del 2026-12-02; ADR-0016 (aprobado) D8.
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Formato de la columna** `[PREGUNTA: aplicada la recomendada]`: los trozos son de 256 valores fijos y la pila de rellenos es de largo variable. Una capa por trozo para capa superior (sustrato, grosor), fondo (sustrato, cota) y número de rellenos; y una capa por profundidad de relleno con `ColumnFill` (unmanaged: sustrato, grosor, `HasSoil`), tantas profundidades como el máximo de rellenos del trozo. Los ids de capa van en `TerrainViewLayers`. El nombre y el sitio del tipo auxiliar (`ColumnChunkSet`) los ajusta /dev-story.

## Criterios de aceptación
- [x] CA-H014-1: GIVEN una vista que declara los trozos 3 y 4 como región de la herramienta WHEN termina un paso THEN la publicación lleva la columna completa de esos dos trozos y de ningún otro.
- [x] CA-H014-2: si la columna de un trozo de la región no cambió desde la última publicación, se reutiliza (por versión de trozo, ADR-0010 forma C); si la región se vacía, se deja de publicar.
- [x] CA-H014-3: una región nueva se publica en el paso siguiente; en pausa, con la publicación de estar en su paso (`StandAt`), sin ejecutar ningún paso.
- [x] CA-H014-4: el hash es el mismo con y sin región; la región no se guarda ni se registra.

## Archivos
- src/Simulation/World/Terrain/ColumnChunkSet.cs y ColumnFill.cs (nuevos; junto al publicador y no en Publication, que no depende de World)
- src/Simulation/World/Terrain/TerrainPublisher.cs (existe)
- src/Simulation/Publication/TerrainViewLayers.cs o donde estén los ids (existe)
- tests/Simulation.Tests/Publication/ToolRegionColumnTests.cs (nuevo)

Si pasa de 6 archivos de `src/`, se parte otra vez.

## Fuera de alcance
Calcular la región (lo hace la herramienta en 015).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: `571c7c7c`, en rojo: faltaban las capas de columna y `ColumnFill`. · **Verde final**: `04878960`, integrada en `3a506c71` (la sesión no dejó cifras propias); batería completa del 2026-12-16 sobre `b12ea44a`, PASS (Presentation 1439/1439, Simulation 8893/8893; `production/informes/baterias/2026-12-16-bateria.md`).

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `ColumnChunkSet.cs`, `ColumnFill.cs`, `TerrainPublisher.cs`, `TerrainViewLayers.cs`, `ToolRegionColumnTests.cs`
Revisión del módulo en una pasada (r203), tras el filtro sin modelo. TDD: 571c7c7c antes que 04878960. Sin Godot, sin cambios de estado ni de hash; los cuatro criterios tienen test.
1. Que un trozo ha salido de la región solo se anota al publicar con la región nueva (`src/Simulation/World/Terrain/TerrainPublisher.cs:93`). Si la vista pasa de [3] a [] y otra vez a [3] antes de la siguiente publicación, la columna de 3 cuenta como ya enviada (línea 100) y no se reenvía. — Consecuencia: si la herramienta descarta su columna al cerrarse, al reabrirla en seguida se queda sin columna (y sin coste de tierras) hasta que se edite ese trozo. — Propuesta: deuda (disparador: herramientas 015, la primera que consume la columna: conservarla en la vista o identificar cada apertura de la región).

## Dependencias
- Depende de: 014a.
- Desbloquea: 015.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: datos del publicador sin parte visible; decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva
