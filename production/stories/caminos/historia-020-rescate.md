# Historia 020: Rescate del colono sin salida

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista (montaje 034 Hecha el 2026-12-17; /story-readiness del 2026-12-18 contra `main` en 10f30d6c: criterios, enlaces y 4 archivos en orden, todos nuevos en `src/Simulation/Roads/`, sin choque con otras historias)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-020-rescate
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8 (rescate)
**Pruebas**: `pruebas.md` (en borrador), CA-53a, CA-53b, CA-53e, CA-53f, CA-53g (sin la parte de la pasarela), CA-53h, CA-53i, CA-53n
**Requisitos**: TR-cam-003
**ADR**: ADR-0014 (aprobado); ADR-0002 (aprobado)
**Resumen del ADR**: `roads.rescue` corre al final de la fase 2 y emite una orden que se aplica en la fase 1 siguiente.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: desempate por índice de celda.
- Prohibido: mover al colono en el mismo paso.
- Límite: radio `radio_rescate_max_m`.

## Criterios de aceptación
- [ ] CA-53a y CA-53i: al sitio con salida más cercano de la zona de su destino.
- [ ] CA-53b: con salidas no hay rescate.
- [ ] CA-53f: radio inclusivo.
- [ ] ~~CA-53g, «nunca dentro de una pasarela»~~ **Aplazado a la épica [pasarelas](../../epics/pasarelas.md) (2026-12-16; no cuenta para cerrar esta historia):** no hay pasarelas que registrar hasta esa épica.
- [ ] CA-53n: una orden hacia un sitio que se cierra se descarta.
- [ ] CA-53e: con dos sitios a la misma distancia va al de menor índice de celda (ADR-0014, ya aprobado).
- [ ] CA-53h: el rescate no suma travesía al uso del día.

## Notas de implementación
- Posiciones y destinos de colonos por un puerto (doble de colonos).
- El radio se lee de `RoadMovementParameters` (`rescue_max_radius_m`), que añade [montaje 034](../montaje/historia-034-radio-de-rescate-en-datos.md): esta historia no toca `data/`, esquemas ni bindings y sigue en 4 archivos. `[PREGUNTA: aplicada la recomendada — el radio sale a una historia de datos pequeña; con clave, esquema y binding aquí, serían 8 archivos]`.
- `RescueCommand.cs` declara el comando y su `Register`; `roads.rescue` declara su `ProcessDeclaration` (final de la fase 2). Los dos registros reales son de [montaje 019c](../montaje/historia-019c-uso-barro-rejilla-y-rescate-en-la-raiz.md).

## Hash montado
No lo cambia (no está en la raíz hasta montaje 019c). El soak solo se compara.

## Fuera de alcance
- El aviso y el reintento diario con aviso (CA-53c, d). Lo de la pasarela.

## Archivos (4 de producción)
- src/Simulation/Roads/RescueProcess.cs
- src/Simulation/Roads/RescueCommand.cs
- src/Simulation/Roads/RescueCodec.cs
- src/Simulation/Roads/ISettlerPositions.cs
- tests/Simulation.Tests/Roads/RescueTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [montaje 034](../montaje/historia-034-radio-de-rescate-en-datos.md) (el radio en `data/`). Hechas: [019](historia-019-conectividad-por-sectores.md) y [014](historia-014-uso-y-senderos.md) (CA-53h).
- Desbloquea: [montaje 019c-2](../montaje/historia-019c-2-rescate-en-la-raiz.md). Fuera de la ruta hacia ver un camino construido.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
