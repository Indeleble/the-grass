# Historia 015: Refresco limitado de lo mostrado (`refresco_panel_hz`)

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/publicacion-a-la-vista-015-refresco-limitado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md` (estado: aprobado), regla 18, F6 y Parámetros
**Pruebas**: criterios de ADR-0010 (validación 8)
**Requisitos**: TR-panel-005
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado), D6
**Resumen del ADR**: panel y lista salen de la misma publicación; el texto mostrado cambia como mucho a `refresco_panel_hz`, tomando el valor vigente al vencer el intervalo, sin encolar viejos.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Game (`TheGrass.Presentation`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tiempo (`IRealTimeSource`) inyectado; panel y lista de la misma publicación.
- Prohibido: valores de diseño en el código; `DateTime`/`Stopwatch`.
- Límite: `refresco_panel_hz` 2 (rango 1–4).

## Criterios de aceptación
- [ ] CA-PUB015-1: GIVEN `refresco_panel_hz` = 2 y publicaciones a 50x con reloj inyectado WHEN pasan 10 s THEN el valor mostrado cambia como mucho 20 veces y es siempre el de la publicación vigente al vencer el intervalo.
- [ ] CA-PUB015-2: GIVEN varios campos leídos en un refresco THEN todos tienen el mismo `Step`.
- [ ] CA-PUB015-3: GIVEN la partida en pausa THEN se mantiene la última publicación.
- [ ] CA-PUB015-4: un valor de refresco fuera de 1–4 lanza `ArgumentOutOfRangeException`; el límite y el valor llegan como dato tipado (confirmado por el usuario, 2026-12-05: tipo de excepción; la validación de `data/` es del panel).
- [ ] Determinismo: no toca la simulación.
- [ ] Rendimiento: sin asignaciones por fotograma.

## Notas de implementación
- La publicación vigente se retiene: lo que dure más que su `Release` se copia.

## Fuera de alcance
- El panel y la lista (épica del panel). `capa_agua_refresco_hz` (épica del agua).

## Archivos
- src/Presentation/View/RefreshThrottle.cs
- src/Presentation/View/IRealTimeSource.cs
- tests/Presentation.Tests/View/RefreshThrottleTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/View/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md; production/stories/publicacion-a-la-vista/historia-001-contrato-de-publicacion.md
- Desbloquea: panel y lista (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
