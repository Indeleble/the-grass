# Historia 015: Cancelar un encargo

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 012-1, 012-2 y 012-3; permisos de la historia 001 y `src/Simulation/Resources/`)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-015-cancelar
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-21a, CA-23, CA-47, CA-62, CA-63, CA-73
**Requisitos**: TR-terra-004
**ADR**: ADR-0003 (estado: aprobado); ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: la cancelación es un comando atómico.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo no salido vuelve a su origen.
- Prohibido: deshacer lo terminado (salvo el muro sin lados).
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-23: cancelar sin empezar no cambia nada.
- [ ] CA-21a, CA-63: los terminados se quedan; el trabajo en ejecución se pierde; lo reservado vuelve y lo que va en camino llega al acopio más cercano.
- [ ] CA-62, CA-47 y CA-73: el muro sin lados se retira (por tramo de muro: el que tiene un tramo terminado a un lado se queda) y su material va al acopio.

## Notas de implementación
- `CancelWorkOrder.cs` declara `terraforming.cancel` y su `Register`; el códec va en `CancelWorkOrderCodec.cs`. El registro real es de ADR-0029.
- Cancelar un encargo Bloqueado (CA-65c) es de la 025.
- Lo reservado y lo comprometido (011a, 011b) se devuelve por `IStorageSites`: hará falta ampliarla con la cancelación de una reserva (`src/Simulation/Resources/StorageSites.cs` y `CommittedEarth.cs`, dentro de los 6 archivos).

## Fuera de alcance
- Taludes de cierre (016).

## Archivos
- src/Simulation/World/Terraforming/CancelWorkOrder.cs
- src/Simulation/World/Terraforming/CancelWorkOrderCodec.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- src/Simulation/Resources/StorageSites.cs
- tests/Simulation.Tests/World/Terraforming/CancelWorkOrderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-011a-reservas-desde-acopios.md, production/stories/terraformacion/historia-011b-tierra-comprometida.md, production/stories/terraformacion/historia-012-1-muro-en-el-encargo.md, production/stories/terraformacion/historia-012-2-muro-terminado-y-talud.md y production/stories/terraformacion/historia-012-3-material-y-piedra-del-muro.md
- Desbloquea: historias 016 y 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
