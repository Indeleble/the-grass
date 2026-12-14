# Historia 021: Secciones de la ficha que consultan la simulación (caminos)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 015 y 019)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114 (ficha de consulta).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 16: velocidad relativa en cada sentido con el desglose de sus factores, motivo si no se puede pasar, uso frente a `umbral_sendero`, escalón abierto con su causa, superficies bajo una pasarela y clima de hoy del sitio. «Todo sale de una consulta de la simulación».
**Requisitos**: TR-trazado-008
**ADR**: ADR-0016 (aprobado), D7, D8 y la nota del 2026-12-14 (D117): funciones de consulta puras de cada dueño sobre la captura, en el hilo de trabajo; ADR-0011 (aprobado).
**Ensamblado**: Simulation y Presentation · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-14)**: hay paso y coste (`Passability`, `RouteGrid`), uso (`WearLayer.UseThousandths`) y barro (`MudState`). No hay clima, y el escalón abierto es de terraformación 016.
`[PREGUNTA: aplicada la recomendada: esta historia da la sección de caminos; las de escalón abierto y clima se escriben cuando su dueño tenga qué consultar]`

## Criterios de aceptación
- [ ] CA-H021-1: la ficha de un sitio sobre un camino da la velocidad relativa en cada sentido y su desglose en texto («×0,6 barro, ×0,7 pendiente 10 %»), o el motivo si no se puede pasar.
- [ ] CA-H021-2: da el uso como barra y como fracción de `umbral_sendero`.
- [ ] CA-H021-3: la consulta corre sobre la captura con la interfaz de ejecutor de 012 y da lo mismo que contra el estado (test).
- [ ] CA-H021-4: mientras no llega, la sección muestra «calculando»; el resultado de un sitio ya deseleccionado se descarta.
- [ ] CA-H021-5: consultar no cambia el estado ni el hash.

## Archivos
- src/Simulation/Roads/RoadSiteQuery.cs (nuevo: la consulta del dueño sobre los lectores)
- src/Presentation/Tools/RoadSiteSection.cs (nuevo)
- src/Presentation/Tools/CaptureBuilder.cs (de 015: uso y barro de la región de la ficha)
- data/locale/en/tools.po y data/locale/es/tools.po
- tests/Simulation.Tests/Roads/RoadSiteQueryTests.cs y tests/Presentation.Tests/Tools/RoadSiteSectionTests.cs (nuevos)

Si publicar uso y barro para la captura no cabe en 6 archivos, se parte en 021a (publicar) y 021b (consultar y mostrar).

## Dependencias
- Depende de: 015 y 019; textos en serie con 017 y 020.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
