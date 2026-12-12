# Historia 023: Balances, determinismo y soak

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/terraformacion-023-determinismo-y-soak
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4 y 16
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-05a, CA-05b, CA-05c (sin plantas), CA-37, CA-92a, CA-92b
**Requisitos**: TR-terra-003, TR-terra-004
**ADR**: ADR-0002 (estado: aprobado); ADR-0007 (estado: aprobado)
**Resumen del ADR**: secuencias con semilla fija y hash idéntico.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation y tools
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: azar con propósito declarado, solo en el generador de órdenes de la prueba.
- Prohibido: `Random` global.
- Límite: memoria del día 365 ≤ 1,1 × la del 30.

## Criterios de aceptación
- [ ] CA-05a, CA-05b, CA-05c: balances exactos tras cada paso.
- [ ] CA-37: 100 encargos en 365 días, mismo hash en dos ejecuciones.
- [ ] CA-92a, CA-92b: sin marcas de herramienta en el estado.

## Notas de implementación
- SimCli tiene que registrar los comandos, procesos y secciones de terraformación: es la raíz de composición de ADR-0029 y su historia de cableado, [montaje 020](../montaje/historia-020-terraformacion-en-la-raiz.md) (D2 del usuario, 2026-12-12). Esta historia no la amplía por su cuenta. `tools/SimCli/Program.cs` lo toca también la 001: no pueden ir a la vez.

## Fuera de alcance
- Capturas (CA-38).

## Archivos
- tools/SimCli/Program.cs (solo si SimCli aún no lee un fichero de comandos)
- tests/Simulation.Tests/World/Terraforming/TerraformingPropertyTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: tests y salida de /soak-test con semilla fija.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-022-guardado.md, production/stories/bucle-y-hash/historia-012-simcli.md y production/stories/montaje/historia-020-terraformacion-en-la-raiz.md (cableado en la raíz, ADR-0029)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
