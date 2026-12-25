# Historia 026: Dónde puede crecer algo

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-25)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-026-celda-libre
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (dado por el usuario el 2026-12-24).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Regla 18
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-05 (roca), CA-46
**Requisitos**: —
**ADR**: [ADR-0008](../../../docs/40-decisiones/adr-0008-rejilla-del-terreno.md) — rejilla del terreno (estado: aprobado)
**Resumen del ADR**: 0008: las capas por celda las posee su sistema, con el trozo de 16 × 16; cada capa densa nueva actualiza la tabla de D9 (tope 128 MB a 4 km).
**Versión del ADR**: 0008 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Una celda no es libre si es de roca, muro, pared, edificio, camino construido, acopio, obra en curso o tiene un montón suelto (CA-46). Al quitar el montón, vuelve a serlo. Bajo una pasarela la celda es libre (usuario, 2026-12-24: «crece hierba debajo pasarela pero menos si hay menos luz»; la reducción por luz no es de esta historia).
- [ ] Con agua visible no es libre.
- [ ] Una celda excavada hasta un fondo sin suelo sí es libre (CA-47).
- [ ] La respuesta sale de los dueños de cada dato: la vegetación no guarda copia.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Antes de empezar se comprueba qué lectores de `ITerrainReader`, caminos, montones y obras existen; lo que no exista entra como argumento con su neutro. Si hace falta tocar más de 5 archivos, se parte.
- El cultivo en curso (CA-64) llega con los cultivos. La excepción de las especies que germinan en agua (junco) llega con las plantas (037, después del MVP).

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/FreeCells.cs (nuevo)
- src/Simulation/Roads/RoadSurfaceCells.cs (nuevo, arreglo de la previa r766)
- src/Simulation/World/Terraforming/Stockpiles.cs
- src/Simulation/World/Terrain/StrataColumnView.cs
- src/Simulation/World/Terrain/TerrainPublisher.cs
- Test: tests/Simulation.Tests/Vegetation/FreeCellsRoadTests.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/FreeCellsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (commit `7ee2a530`, `IsFree` siempre cierto): `IsFree_OfAWalledCell_IsFalse`, `Assert.False() Failure Expected: False Actual: True`, y lo mismo en roca, camino, agua, obra en curso y edificio.
**Verde final**: `FreeCellsTests` 25/25; rápidas de la solución en verde (Simulation 9402 y 1 omitida, Presentation 2408). CA-05 roca (`…SubstrateOfTheTopLayer`, `…UnderAFill`), CA-46 (`…LoosePile…`), CA-47 (`…DugDownToTheBottom`), muro, agua, camino, acopio, obra y edificio, cada uno con su test.
**Arreglos de la previa r766**: S1, fallo inicial (commit `50ed9bd5`, `CoversGround` siempre falso) `IsFree_UnderTheWidthOfASection_FollowsWhetherItsWorksStarted` e `IsFree_OnBothPartsOfASplitRoad_IsFalse`, `Assert.Equal() Failure Expected: False Actual: True`. m1, `IsFree_OfAFloodedCell_IsFalse` (cobertura de código ya correcto): con `== Wet` en lugar de `>= Wet` falla solo ese test. Verde: `Vegetation` 104/104.

## Revisión de código
Autorrevisión (2026-12-24), tras `comprobar-premisas` (sin hallazgos) y `dotnet format --verify-no-changes`. Veredicto: APROBADA.
- Sin copia: cada respuesta sale del dueño (terreno, agua, montones, acopios, caminos, obras). Un dueño que un mundo no tiene no ocupa nada; los edificios no existen aún y entran por `IRoadObstacleReader`.
- Muro = subida de obstáculo de la celda (un muro enterrado hasta la coronación ya no cuenta); pared de roca y capa de roca = sustrato a la vista de tipo roca.
- Camino: solo bajo su ancho y con la obra empezada, leído de la red (`RoadSurfaceCells`), tenga encargo o no; en los taludes sí crece hierba. Bajo pasarela la celda es libre. La red aún no recuerda qué tramo es pasarela: entra por `IRoadDecks` y lo implementa caminos 010d-1 (CA-H010d-R4). Además, `NoSowing` y la celda de una acequia no son libres (ADR-0008, N1).
- Refactor aparte: `StrataColumnView.SubstrateInSight` (estaba privado en `TerrainPublisher`). `Stockpiles.Covers` evita reservar memoria por celda.
- Para 028 (criterio de coste): los caminos se resuelven una vez por cambio de la red, pero `WorkOrders.TryGetUnfinishedAt` recorre todos los encargos y `Stockpiles.Covers` todos los acopios en cada celda. La medida lleva caminos, encargos y acopios.
- Conectar los dueños reales en la raíz es de 028/029.

## Dependencias
- Depende de: Ninguna.
- Desbloquea: 028; después del MVP, 037.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario pide cerrarlas (2026-12-25); sin parte visible
