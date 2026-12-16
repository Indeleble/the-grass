# Historia 013b: Piedra del corte y referencia de roca

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-013b-piedra-del-corte
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
**Condición previa**: permisos de la historia 001. Sale de partir la 013 (decisión del usuario, 2026-12-15): la 013 conserva el volumen vivo de los afloramientos (CA-68 y CA-68b), esta lleva la piedra y la 013c, las paredes.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 7
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-10a, CA-10d, CA-46, CA-46b (sin agua)
**Requisitos**: TR-terra-009 (resuelto: la referencia se recalcula, no se guarda), TR-terra-005
**ADR**: ADR-0008 (estado: aprobado); ADR-0009 (estado: aprobado)
**Resumen del ADR**: la referencia de profundidad es fija: base del afloramiento o superficie inicial guardada.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: qué es roca sale del `tipo` del sustrato, nunca del nombre.
- Prohibido: un fondo para la roca.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-10a, CA-10d: la roca da piedra al cortarla, también la de un sustrato de mod; la piedra cuenta como tal en el corte.
- [ ] La referencia de roca es la superficie inicial que ya tiene la rejilla (`TerrainGrid`, de `InitialTerrain.ReferenceSurface`): no se copia ni se guarda y no cambia con las obras.
- [ ] CA-46: la piedra del corte llega al muro de su lote (el corte va antes que el muro en el servicio del lote).
- [ ] CA-46b (sin agua): sin agua en medio, el mismo orden.

## Notas de implementación
- El volumen vivo de los afloramientos es `LiveOutcrops` (013, hecho); la raíz de composición lo construirá en el montaje (ADR-0029).
- Si hace falta otro archivo de `src` o pasa de 6, parar y consultar.

## Fuera de alcance
- Cara de roca, validación de paredes (013c).
- Herramienta de cantero (MVP no la exige).

## Archivos
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- tests/Simulation.Tests/World/Terraforming/RockStoneTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: build roto, faltaban `TerrainGrid.ReferenceSurface` y `WorkOrders.AppendInServiceOrder(into, feedsWall)` (commit 5f573069).
**Verde final**: RockStoneTests 4/4 y Terraforming 546/546; rápidas ver informe de sesión.
**Hecho**: CA-10a/10d ya estaban cubiertos por `StockpileSurplusTests.Cut_OfRock_EntersAsStone` (la roca sale del `tipo`, sustrato "granite"). Referencia: `TerrainGrid.ReferenceSurface(cell)`, no cambia con las obras (no se añadió a `ITerrainReader`: otro archivo de `src`). Orden: la sobrecarga con predicado pone los cortes que dan piedra antes de los muros de su encargo o lote.
**Pendiente (cableado, fuera de los archivos de la historia)**: quien sirve el lote (`ValidationModeExecutor.cs` y el servicio real de Obras) debe pasar el predicado «corte de roca pendiente de un muro de piedra que espera piedra»; necesita terreno, sustratos y estado de los muros. También exponer `ReferenceSurface` en `ITerrainReader` cuando lo lea la 013c o la raíz de composición.

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: TerrainGrid.cs, WorkOrders.cs, RockStoneTests.cs
1. La sobrecarga con predicado recorría todas las filas por cada orden sin lote (O(n²)) — Consecuencia: coste por paso en cada llamada — Propuesta: arreglado en el commit de revisión de la 013b.
2. El predicado no está cableado en ningún servicio — Consecuencia: CA-46 solo se cumple con quien llame con predicado — Propuesta: deuda (disparador: historia que monte el servicio de Obras o la raíz de composición, ADR-0029).

## Dependencias
- Depende de: production/stories/terraformacion/historia-013-roca-y-paredes.md (parte hecha) y production/stories/terraformacion/historia-013a-datos-de-generacion-a-la-vista.md
- Desbloquea: historia 016 de esta épica, con la 013c

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
