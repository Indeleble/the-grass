# Historia 014b: La columna completa de los trozos de la región

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada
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
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 014a.
- Desbloquea: 015.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.
