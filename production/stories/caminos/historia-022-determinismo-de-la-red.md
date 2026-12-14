# Historia 022: Determinismo de la red con SimCli

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Bloqueada (espera a la 021 y a montaje 019)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-022-determinismo-simcli
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 14
**Pruebas**: `pruebas.md` (en borrador), CA-56
**Requisitos**: TR-cam-011
**ADR**: ADR-0002 — Bucle y determinismo (aprobado)
**Resumen del ADR**: mismo hash con la misma semilla y órdenes.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: tools
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comandos desde un fichero fijo en `tests/`.
- Prohibido: azar sin semilla.
- Límite: percentil 95 del último trimestre ≤ 1,2 veces el del primero.

## Criterios de aceptación
- [ ] CA-56: semillas 1, 42 y 1000, 365 días, dos veces: mismo hash; memoria del día 365 ≤ 1,1 veces la del 30.

## Notas de implementación
- Necesita que SimCli registre los procesos, comandos y secciones de caminos. Eso es la raíz de composición de ADR-0029 (D2 del usuario, 2026-12-12: una sola raíz compartida por SimCli y el juego) y su historia de cableado: esta historia **no** amplía SimCli por su cuenta; espera a esa historia. Si al empezar no existe, se para.

## Fuera de alcance
- Línea base general del soak (permiso del usuario).

## Archivos
- tools/SimCli/Program.cs (solo si SimCli aún no lee un fichero de comandos; el registro de caminos es de la historia de cableado)
- tests/Simulation.Tests/Roads/road-commands.json
- tests/Simulation.Tests/Roads/RoadsDeterminismTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: ejecución de SimCli anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-021-guardado-y-hash.md (sin hacer; con ella, 010b-1, 010b-2, 010b-3, 016 y 023, sin hacer); production/stories/montaje/historia-019-caminos-en-la-raiz.md (cableado de caminos en la raíz, sin hacer). Ya disponible: production/stories/bucle-y-hash/historia-012-simcli.md (implementada)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
