# Historia 075: Reutilizar solo la parte del trazo que va junto a un camino

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (falta contar archivos y pasar /story-readiness)
> **Capa**: Simulación (topología del plano)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: TD-467. La spec (`interfaz/herramientas-de-trazado`, regla 11, «un trazo que va a lo largo de un camino existente… reutiliza esa parte») pide reutilizar la parte que va junto. Hoy la reutilización es por trozo entero entre nodos: un trazo que solo en parte va junto se rechaza como solape.

## Criterios de aceptación (borrador)
- [ ] CA-H075-1: un trazo cuya primera mitad va junto a un camino (eje a menos de `separacion_nodos_min_m`) y la segunda se aparta: esa mitad se reutiliza sin coste, la otra es nueva y la unión cae donde se separan.
- [ ] CA-H075-2: el caso de bandas que se tocan sin estar a menos de la separación sigue siendo solape.

## Archivos
Producción: 2 estimados, contados contra `main` `052469a5`; recontar tras la 079.
- src/Simulation/Roads/SectionResolver.cs (parar el tramo donde el trazo se separa del camino)
- src/Simulation/Roads/RoadPlanTopology.cs (`FindReused`, `:253-266`, ya reutiliza por trozo entre paradas)

## Triaje r722 (2026-12-23, TD-467)
El escenario sigue: `FindReused` exige que **todo** el trozo entre dos paradas esté a menos de la separación. El disparador se ha cumplido (desde la 045/046 el jugador dibuja sobre caminos construidos) y el plano sale rojo, sin estado corrupto. Para pasar a `Lista` falta: (1) la 079 integrada, que cambia cómo llegan los tramos; (2) `qa-tester` sobre los criterios, por ser núcleo (lo encarga la principal); (3) decidir dónde cae la unión. `[PREGUNTA: propuesta, sin aplicar: en el último punto del trazo que aún está a menos de la separación; la parada va en el pie sobre el camino y el tramo nuevo sigue desde ella]`.

## Fuera de alcance
La edición del camino existente cuando el ancho o el tipo difieren.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
