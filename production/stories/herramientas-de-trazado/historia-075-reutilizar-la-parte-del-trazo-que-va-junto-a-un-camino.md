# Historia 075: Reutilizar solo la parte del trazo que va junto a un camino

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (tras integrar la 079b, la 079 y la 074). P1 a P3 con la recomendada aplicada. Antes de repartirla, la pasada de `qa-tester` sobre los criterios (`.claude/rules/sesiones.md`, «Revisión independiente», 2): la sesión r769, sin subagentes, no la ha hecho
> **Capa**: Simulación (topología del plano)
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/herramientas-075-reutilizar-la-parte-del-trazo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Origen**: TD-467.
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), regla 11, «Uniones especiales»: «Un trazo que va a lo largo de un camino existente, con su eje a menos de `separacion_nodos_min_m` del eje del camino, reutiliza esa parte, que se marca y no cuesta nada… Si va más lejos pero sus bandas se tocan, es un solape (no construible).»
**Pruebas**: `pruebas.md` del mismo subsistema (estado: borrador), CU-13 (coincidencia parcial: sus extremos son nodos de 3 ramas)
**ADR**: [ADR-0016](../../../docs/40-decisiones/adr-0016-geometria-compartida.md) — geometría compartida (estado: aprobado)
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Hoy**: `FindReused` (`RoadPlanTopology.cs`) exige que **todo** el trozo entre dos paradas esté a menos de la separación, y `SectionResolver` no pone ninguna parada donde el trazo se aparta del camino o se arrima a él. El trazo que solo va junto en parte sale en rojo (`overlap`), sin estado corrupto.

## Criterios de aceptación
- [ ] CA-H075-1: un trazo que empieza junto a un camino (eje a menos de `separacion_nodos_min_m`) y luego se aparta con un ángulo admitido: la primera parte se reutiliza (`reused_road`, sin coste), el resto es nuevo y hay un nodo sobre el camino donde se separan (P1). Construible.
- [ ] CA-H075-2: lo mismo en el sentido contrario (llega y sigue junto al camino hasta el final).
- [ ] CA-H075-3: un trazo que solo por el medio va junto da tres partes: nueva, reutilizada y nueva, con dos nodos sobre el camino.
- [ ] CA-H075-4: un trazo cuyo eje nunca baja de la separación, pero cuyas bandas se tocan, sigue dando `overlap`. A la separación exacta no se reutiliza.
- [ ] CA-H075-5: construir el plano parte el camino en esos nodos, no duplica el tramo reutilizado y cobra solo lo nuevo.
- [ ] CA-H075-6: el resultado es el mismo con el trazo en uno u otro sentido.
- [ ] Rendimiento: sin impacto esperado; no se muestrea el eje a paso fijo.

## Preguntas abiertas
- **P1** `[PREGUNTA: aplicada la recomendada]` ¿Dónde cae la unión? en el último punto del trazo que aún está a menos de la separación; la parada va en su pie sobre el camino y el tramo nuevo sigue desde ella.
- **P2** `[PREGUNTA: aplicada la recomendada]` ¿Y si desde ese punto el trazo se aparta con un ángulo menor que `union_angulo_min_grados`? No construible por `union_angulo`, como en la unión de extremos.
- **P3** `[PREGUNTA: aplicada la recomendada]` ¿Y si la parte que va junto, o la que queda nueva, mide menos que `separacion_nodos_min_m`? las reglas de nodos de hoy, sin excepción nueva (junto a un nodo se une a él; dos nodos nuevos demasiado juntos dan `separacion_nodos`).

## Notas de implementación
- La parada nueva es `OnSection` (o el nodo, con `SectionContext.OnSectionOrNode`): con ella `FindReused`, el evaluador, el coste y la construcción ya trabajan por trozo.
- Un recto tiene cuerdas largas: el punto de separación se busca a lo largo de la cuerda, no solo en los vértices, y en enteros.
- `SectionResolver.cs` ya pasa de 300 líneas: la búsqueda va en su propia clase.
- Las pasarelas no reutilizan caminos ni al revés (regla 9).

## Fuera de alcance
- La edición del camino existente cuando el ancho o el tipo difieren (segunda frase de la regla).
- La reutilización entre tramos del propio plano.

## Archivos
Producción: 3, contados contra `main` `124e3655`; recontar tras la 079b y la 079.
- src/Simulation/Roads/ReuseBoundaries.cs (nuevo: dónde el trazo se arrima o se aparta)
- src/Simulation/Roads/SectionResolver.cs (añade esas paradas)
- src/Simulation/Roads/RoadPlanTopology.cs (`FindReused`, solo si el trozo cortado no sale reutilizado tal como está)
- Test: tests/Simulation.Tests/Roads/PartialReuseTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación; `qa-tester` antes de `Lista` (historia de núcleo).

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 069 (integrada), 079b, 079 y 074 (comparte `SectionResolver.cs` y `RoadPlanTopology.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
