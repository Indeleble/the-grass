# Historia 045a: Datos del dibujo de las acequias estrechas

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (creada al partir la 045)

## Contexto
**Origen**: partición de la [045](historia-045-el-terreno-talla-acequias-estrechas.md), tras el [prototipo](../../../prototypes/ancho-minimo-acequia/INFORME.md) (filas AM5 y AM7 del «Destino»).
**Especificación**: `agua/obras-hidraulicas` (aprobada), «Requisitos visuales y sonoros».
**ADR**: ADR-0017 (aprobado), D5 y nota del 2027-01-01.
**Ensamblados**: Content · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] La vista del terreno carga la fracción del ancho del pie del talud (0,3) y la fracción del ancho que puede avanzar el rayo (0,25), con su esquema. Test antes (aserción que falla: el parámetro no existe).
- [ ] Valores fuera de (0; 1] se rechazan al arrancar con el diagnóstico de siempre.
- [ ] Los parámetros actuales siguen como están: los retira la 045, que es quien deja de usarlos. El dibujo del juego no cambia.

## Archivos
Producción: 4 (≤ 5).
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json
- src/Content/DitchView.cs
- src/Content/TerrainViewBinding.cs (solo si la lectura lo pide)
Tests: `tests/Simulation.Tests/Content/TerrainViewDitchTests.cs`.

## Fuera de alcance
- El sombreador y la textura (045).

## Qué cambia en el hash, la huella y el soak
Nada: datos de presentación (`data/game/terrain_view/**`).

## Dependencias
- Depende de: 043.
- Desbloquea: 045.

## Evidencias
**Tipo**: Datos.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
