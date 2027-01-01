# Historia 023: Balances, determinismo y soak

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (espera a la 022a, la 022b y montaje 020b)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/terraformacion-023-determinismo-y-soak
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4 y 16
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-05a, CA-05b, CA-05c (sin plantas), CA-37, CA-92a, CA-92b
**Requisitos**: TR-terra-003, TR-terra-004
**ADR**: ADR-0002 (aprobado); ADR-0007 (aprobado); ADR-0029 (aprobado)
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
- [ ] CA-COSTE-R1 (revisiones «m2, m3» y previa de r878): en una partida montada con caminos construidos y con encargo, se mide el coste por paso de `RoadWorkProcess` y el de una consulta `IRoadFootprintReader.IsRoad` y `At`, que montan de nuevo la huella y los niveles de cada tramo vivo con encargo (`IRoadWorkOrderReader.TryGetFootprint`). Los datos (número de tramos, µs y memoria reservada) se anotan en Evidencias, y la sesión o escribe la historia de arreglo en `Lista` o descarta con el motivo escrito. No se queda apuntado.

## Hash montado
No lo cambia (solo tests). El soak se compara con la línea base renovada tras montaje 020b.

## Notas de implementación
- El registro de comandos, procesos y secciones de terraformación es de [montaje 020b](../montaje/historia-020b-terraformacion-montada.md). Esta historia no amplía la raíz.
- **Aviso: SimCli no lee ficheros de comandos.** Los encargos de CA-37 los da el propio test, que monta el mundo con `GameSession.Build` y los envía por `PlayerInbox`; no se toca `tools/SimCli/`. [Caminos 022](../caminos/historia-022-determinismo-de-la-red.md) tiene el mismo problema: el arnés de test (montar, enviar comandos de una lista, avanzar N días, leer el hash) es el mismo, y la que se haga segunda lo reutiliza. `[PREGUNTA: aplicada la recomendada — arnés en xUnit sobre la raíz; la alternativa es añadir --commands a SimCli, que es una historia admin aparte]`
- 365 días con agua montada pueden no acabar en tiempo de test (ver montaje 018, desviaciones): si ocurre, la prueba monta con el solver de prueba que ya usen los tests de `Session` y lo anota.

## Fuera de alcance
- Capturas (CA-38). Leer ficheros de comandos desde SimCli.

## Archivos (0 de producción)
- tests/Simulation.Tests/World/Terraforming/TerraformingPropertyTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: tests y salida de /soak-test con semilla fija.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [022a](historia-022a-guardado-de-encargos-tramos-y-muros.md), [022b](historia-022b-guardado-de-acopios-y-afloramientos.md) y [montaje 020b](../montaje/historia-020b-terraformacion-montada.md). Hecha: `bucle-y-hash` 012.
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
