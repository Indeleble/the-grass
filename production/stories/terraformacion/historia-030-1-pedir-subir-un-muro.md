# Historia 030-1: Pedir subir un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 027)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D82, D83, D85 y D96.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9b y F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-105 (altura), CA-110 (subir), CA-120 (subir), CA-121
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] Un comando `terraforming.edit_wall` (subir) con una **cantidad** sobre un muro terminado, entero o por secciones contiguas, crea un encargo con un tramo por sección, cada una con la misma cantidad añadida y el trabajo de su cara añadida (D96).
- [ ] CA-105: subir hasta 3,01 m de piedra se rechaza con `wall_too_high` sin cambiar el estado; una cantidad ≤ 0 se rechaza por forma.
- [ ] CA-120 (subir): en el muro de 1 a 2 m, +0,5 m sube cada segmento 0,5 m; +1,01 m da `wall_too_high`.
- [ ] CA-110: con el encargo del muro sin terminar se rechaza con su motivo.
- [ ] CA-121: la huella del encargo incluye las celdas de sus secciones, así que otra edición o una demolición sobre ellas se rechaza por solape (`overlaps_work_order`).

## Notas de implementación
- Sigue el patrón de `DemolishWall` (comando, códec, manejador, evaluación sin mutar).
- Subir no cambia el material (M4, aplicada la recomendada). Un muro plano sigue plano porque todo sube lo mismo.

## Fuera de alcance
- Ejecutar (030-2a y 030-2b). El registro del comando en la raíz de composición es de su historia de cableado.

## Archivos
- src/Simulation/World/Terraforming/EditWall.cs
- src/Simulation/World/Terraforming/EditWallCodec.cs
- src/Simulation/World/Terraforming/EditWallHandler.cs
- src/Simulation/World/Terraforming/WallEditing.cs
- tests/Simulation.Tests/World/Terraforming/WallEditingTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-027-muro-libre.md (y, a través de ella, la 028)
- Desbloquea: 030-2a, 032-1, 033

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
