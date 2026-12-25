# Historia 075: Reutilizar solo la parte del trazo que va junto a un camino

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (tras integrar la 079b, la 079 y la 074). CA-H075-0 y P1 a P3 con la recomendada aplicada. Criterios revisados por `qa-tester` (r769, 2026-12-25)
> **Capa**: Simulación (topología del plano)
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/herramientas-075-reutilizar-la-parte-del-trazo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r769, pasada de `qa-tester`)

## Contexto
**Origen**: TD-467.
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), regla 11, «Uniones especiales»: «Un trazo que va a lo largo de un camino existente, con su eje a menos de `separacion_nodos_min_m` del eje del camino, reutiliza esa parte, que se marca y no cuesta nada… Si va más lejos pero sus bandas se tocan, es un solape (no construible).»
**Pruebas**: `pruebas.md` del mismo subsistema (estado: borrador), CU-13 (coincidencia parcial: sus extremos son nodos de 3 ramas)
**ADR**: [ADR-0016](../../../docs/40-decisiones/adr-0016-geometria-compartida.md) — geometría compartida (estado: aprobado)
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Hoy**: `FindReused` (`RoadPlanTopology.cs`) exige que **todo** el trozo entre dos paradas esté a menos de la separación, y `SectionResolver` no pone ninguna parada donde el trazo se aparta del camino o se arrima a él. El trazo que solo va junto en parte sale en rojo (`overlap`), sin estado corrupto.

## Criterios de aceptación
`s` = `separacion_nodos_min_m` (2 m). «Ángulo mínimo» = el de unión aplicable.

- [ ] CA-H075-0 `[PREGUNTA: aplicada la recomendada]` (qué es «ir a lo largo»): solo se reutiliza un tramo continuo del trazo a menos de `s` que contenga una cuerda cuyo ángulo con el camino, en su pie, sea menor que el ángulo mínimo. Una T y una X a 90°, 60°, 45° y al ángulo mínimo exacto conservan sus paradas, posiciones, clase y coste de hoy, sin `reused_road` (test que ya pasa y protege CU-01 y CU-02).
- [ ] CA-H075-1: camino recto de 80 m y trazo del mismo ancho (1,5 m), con el eje a 1,0 m (y otro caso a 1,99 m), que va paralelo 20 m y luego gira 45°. Hay una parada `OnSection` en el pie del último punto (en mm) que está a menos de `s`. El trozo anterior reutiliza el camino y el posterior no. La clase es `Adjusted` con el único motivo `reused_road` y el coste es el del trozo nuevo. El inicio no parte el camino ni deja un nodo suelto. Hoy falla: ningún trozo reutilizado.
- [ ] CA-H075-2: el trazo de CA-H075-1 escrito a mano al revés da la parada en la misma posición; se reutiliza el último trozo y no el primero.
- [ ] CA-H075-3: un trazo que llega a 45°, va paralelo 20 m a 1,0 m y se va a 45° por el mismo lado da reutilización [no, sí, no], con dos paradas `OnSection` en los pies del primer y del último punto a menos de `s`. Con un nodo del camino en medio, los dos tramos del camino salen reutilizados.
- [ ] CA-H075-4: camino y trazo de 3 m, paralelos, con los extremos del trazo más allá de los del camino. A 2000 mm y a 3000 mm da `overlap` sin `reused_road`; a 3001 mm, `Buildable`; a 1999 mm, `reused_road` sin `overlap`.
- [ ] CA-H075-5: al construir CA-H075-1, el camino queda en 2 tramos y hay 1 tramo nuevo; con CA-H075-3, 3 y 2. Ningún par de nodos tiene dos tramos. El trabajo cobrado es el de la longitud de los trozos nuevos del eje resuelto y coincide con el del plano.
- [ ] CA-H075-6: en los trazos de CA-H075-1 a 4 y en sus invertidos, las posiciones de las paradas coinciden al milímetro y la clase, los motivos y el coste son iguales.
- [ ] CA-H075-7: con el pie de la separación a `s − 1` mm de un nodo del camino, la parada se une a ese nodo; dos paradas nuevas a `s − 1` mm dan `node_spacing` y a `s` es construible.
- [ ] CA-H075-8 (tras la 079): un tramo reutilizado que atraviesa el nodo compartido por dos secciones del plano sale reutilizado en las dos, sin duplicarlo al construir.
- [ ] CA-H075-9: una pasarela junto a un camino no lo reutiliza.

## Preguntas abiertas
- **P1** `[PREGUNTA: aplicada la recomendada]` ¿Dónde cae la unión? Aplicado: en el último punto del trazo que aún está a menos de la separación; la parada va en su pie sobre el camino y el tramo nuevo sigue desde ella.
- **P2** `[PREGUNTA: aplicada la recomendada]` ¿Y si desde ese punto el trazo se aparta con un ángulo menor que `union_angulo_min_grados`? Aplicado: el ángulo se mide en el eje resuelto, desde el pie; justo por debajo del mínimo da `junction_angle`, como en la unión de extremos, y en el mínimo exacto, `Adjusted`.
- **P3** `[PREGUNTA: aplicada la recomendada]` ¿Y si la parte que va junto, o la que queda nueva, mide menos que `separacion_nodos_min_m`? Aplicado: las reglas de nodos de hoy, sin excepción nueva (junto a un nodo se une a él; dos nodos nuevos demasiado juntos dan `node_spacing`).

## Notas de implementación
- La parada nueva es `OnSection` (o el nodo, con `SectionContext.OnSectionOrNode`): con ella `FindReused`, el evaluador, el coste y la construcción ya trabajan por trozo.
- Un recto tiene cuerdas largas: el punto de separación se busca a lo largo de la cuerda, no solo en los vértices, y en enteros.
- `SectionResolver.cs` ya pasa de 300 líneas: la búsqueda va en su propia clase.
- Las pasarelas no reutilizan caminos ni al revés (regla 9).
- Rendimiento (lo comprueba la revisión, no es criterio): la búsqueda recorre pares de cuerdas, sin bucles de paso fijo sobre la distancia.

## Fuera de alcance
- La edición del camino existente cuando el ancho o el tipo difieren (segunda frase de la regla).
- La reutilización entre tramos del propio plano.
- La diferencia de ancho: `FindReused` no lo mira y no cambia (un trazo de otro ancho junto al camino reutiliza el camino tal como está).

## Archivos
Producción: 3, contados contra `main` `124e3655`; recontar tras la 079b y la 079.
- src/Simulation/Roads/ReuseBoundaries.cs (nuevo: dónde el trazo se arrima o se aparta)
- src/Simulation/Roads/SectionResolver.cs (añade esas paradas)
- src/Simulation/Roads/RoadPlanTopology.cs (`FindReused`, solo si el trozo cortado no sale reutilizado tal como está)
- Test: tests/Simulation.Tests/Roads/PartialReuseTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación (revisados por `qa-tester`).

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
