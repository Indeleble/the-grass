# Historia 012b: Demoler muros

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (alcance: unos 10 archivos; ver «Comprobación de 2026-12-14»)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-012b-demoler-muros
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9 (demoler) y F3 (`horas_demoler_muro_m2`)
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-94a, CA-94b, CA-94c
**Requisitos**: TR-terra-002
**ADR**: ADR-0003 (estado: aprobado); ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado), D4; ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: la demolición es un encargo pedido por comando; el muro es una entidad que deja de existir al terminar.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comando con códec; motivos con ID estable en inglés.
- Prohibido: constantes de balance en el código.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-94a: al terminar el encargo de demoler un muro de piedra de 10 m y 1,5 m con el lado bajo rellenado, el muro deja de existir y su material va al acopio, con el trabajo de F3.
- [ ] CA-94b: la demolición de un muro que contiene limo incluye un talud que corta el lado alto (3,22 m ± una celda) y su tierra va al acopio.
- [ ] CA-94c: pedir demoler un muro cuyo encargo no ha terminado se rechaza con su motivo.
- [ ] Demoler por segmentos de muro: cada segmento es un tramo y el muro desaparece cuando no le queda ninguno.

## Notas de implementación
- Separada de la 012 el 2026-12-12 (la 012 era la historia más grande de la épica).
- `DemolishWall.cs` declara `terraforming.demolish_wall` (ID propuesto, va al glosario) y su `Register`; el códec va aparte. El registro real es de ADR-0029.

## Fuera de alcance
- Retirar muros sin lados al cancelar (015).

## Archivos
- src/Simulation/World/Terraforming/WallDemolition.cs
- src/Simulation/World/Terraforming/DemolishWall.cs
- src/Simulation/World/Terraforming/DemolishWallCodec.cs
- src/Simulation/World/Terraforming/DemolishWallHandler.cs
- tests/Simulation.Tests/World/Terraforming/WallDemolitionTests.cs

## Comprobación de 2026-12-14 (no implementada)
Las dependencias (012-1, 012-2, 012-3) están en `main`, pero los 4 archivos listados no bastan. Además de ellos hay que cambiar:
- `SegmentState.cs`: tipo de tramo de demolición y sus transiciones.
- `ApplySegmentHandler.cs`: ejecutar el tramo y bajar la celda.
- `ValidationModeExecutor.cs`: servir el tipo nuevo.
- `Walls.cs`: retirar segmentos y muros (hoy solo se añaden).
- `StockpileSurplus.cs`: llevar al acopio material de muro; `Deposit` solo admite volúmenes excavados.

Son unos 10 archivos; el límite es 6.

**Partición propuesta** (la decide la principal):
- **012b-1, pedir la demolición**: `WallDemolition.cs`, `DemolishWall.cs`, `DemolishWallCodec.cs`, `DemolishWallHandler.cs` y `SegmentState.cs` (5). Cubre CA-94c, CA-94b y el trabajo de F3. La validación excluye del talud y del apoyo el muro que se demuele.
- **012b-2, ejecutarla**: `ApplySegmentHandler.cs`, `ValidationModeExecutor.cs`, `Walls.cs`, `StockpileSurplus.cs` y `WallDemolition.cs` (5). Cubre CA-94a y el criterio de demoler por segmentos.

**Para 012b-2**: la piedra reservada por el tramo de muro sigue hoy en su acopio (nada la consume sin obras). Si la demolición deposita piedra nueva sin resolver esa reserva, se duplica.

[PREGUNTA] En CA-94a la celda del muro queda a la cota de su base entre dos lados a la altura de la coronación: una zanja de una celda. CA-94a dice «no hay talud». Recomendada: cumplirlo al pie de la letra y no tocar el terreno.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-012-1-muro-en-el-encargo.md, production/stories/terraformacion/historia-012-2-muro-terminado-y-talud.md y production/stories/terraformacion/historia-012-3-material-y-piedra-del-muro.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
