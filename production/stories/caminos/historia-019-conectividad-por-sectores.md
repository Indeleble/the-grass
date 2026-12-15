# Historia 019: Conectividad por sectores y zonas

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Implementada
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/caminos-019-conectividad
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8 (islas, tierra firme)
**Pruebas**: criterios de validación de ADR-0014; `pruebas.md` (en borrador), CA-85 y CA-99 (la parte de zonas)
**Requisitos**: TR-cam-003, TR-cam-007
**ADR**: ADR-0014 — Rutas (aprobado), D5, D8
**Resumen del ADR**: conectividad incremental por sectores; zona de un sitio; «no hay ruta» sin buscar.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: «reconstruido = incremental»; identificadores de zona deterministas.
- Prohibido: recorrer la rejilla entera en un paso normal.
- Límite: presupuesto por paso de D8, en datos.

## Criterios de aceptación
- [ ] La zona de un sitio es la misma que la de otro si y solo si hay camino de pasos entre ellos (comprobado contra un llenado por fuerza bruta).
- [ ] Abrir o cerrar pasos actualiza solo los sectores tocados.
- [ ] La tierra firme es la zona más grande.
- [ ] `ZoneOf` e `IsMainland` de `IPassability` (016) dan la zona real.
- [ ] CA-85 (zonas): un acopio que ocupa la única celda de unión separa la zona en ese paso, sin otra obra ni cambio de agua, y al vaciarse vuelve a unirla. El aviso de isla es de la épica de avisos.
- [ ] CA-99 (etiqueta): la etiqueta de zona de dos sitios coincide si y solo si están conectados, antes y después de unir o partir zonas, e igual en dos ejecuciones. La huella de la isla para el aviso es de avisos.

## Notas de implementación
- Detalle (tamaño de sector, presupuesto) en ADR-0014 D5 y D8 y en `prototypes/spike-rutas-c` y `-d` (se reescribe).

## Fuera de alcance
- Avisos de islas.

## Archivos
- src/Simulation/Roads/ConnectivitySectors.cs
- src/Simulation/Roads/ConnectivityZones.cs
- src/Simulation/Roads/RouteGridProcess.cs
- tests/Simulation.Tests/Roads/ConnectivityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): commit e35e36be, 6 de 6 en rojo (todos los sitios en la zona 0; `SectorsRelabelledThisStep` en 0).
**Verde final** (lo rellena /dev-story): ConnectivityTests y RouteGridTests 24/24; rápidas 7889/7889; `dotnet format --verify-no-changes` limpio. Sin soak (decisión del usuario, sesión sin ventana).
**Desviación**: se tocó también `Passability.cs` (no estaba en la lista de archivos) y `RouteGrid.cs` (`SectorOf` pública y `SectorSide`, `SectorsAcross`); el reclamo de `Passability.cs` se hizo en la propia sesión. `RouteGridProcess.cs` no cambia.
**Nota de coste**: tras cada cambio se reetiquetan solo los sectores tocados y se reenlazan ellos y sus vecinos; la unión de zonas recorre las piezas de los sectores (no las celdas). El tamaño de sector sale de `RouteGridRule`.

## Dependencias
- Depende de: production/stories/caminos/historia-016-rejilla-de-rutas.md
- Desbloquea: historia 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
