# Historia 030-1: Pedir subir un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 027 y 028)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D82, D83 y D85.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9b y F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-105 (altura), CA-110 (subir)
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] Un comando `terraforming.edit_wall` (subir) sobre un muro terminado, entero o por secciones contiguas, crea un encargo con un tramo por sección, con el trabajo de la cara añadida.
- [ ] CA-105: subir a 3,01 m de piedra se rechaza con `wall_too_high` sin cambiar el estado; también una altura que no sube.
- [ ] CA-110: con el encargo del muro sin terminar se rechaza con su motivo.

## Notas de implementación
- Sigue el patrón de `DemolishWall` (comando, códec, manejador, evaluación sin mutar).
- Subir no cambia el material (M4, aplicada la recomendada).

## Fuera de alcance
- Ejecutar (030-2). El registro del comando en la raíz de composición es de su historia de cableado.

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
- Depende de: historia-027-muro-libre.md, historia-028-lado-que-sujeta-el-muro-libre.md
- Desbloquea: 030-2, 032-1, 033

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
