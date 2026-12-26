# Historia 075: Reutilizar solo la parte del trazo que va junto a un camino

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (por la 079 y la 079b-5, en curso en `r863-herr-079`, que reclama `RoadPlanTopology.cs` y `SectionEnds.cs`; la 079b, la 074 y `r847` ya están en `main`). Ficha completa: al integrarse la 079 se comprueban sus criterios ejecutándolos contra ese código y pasa a `Lista`. CA-H075-0 y P1 a P4 con la recomendada aplicada. Criterios revisados por `qa-tester` (r769, 2026-12-25), solo sobre el texto y el código actual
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

**Montaje común** (coordenadas `(x; y)` en metros): camino recto de tierra, 1,5 m, del nodo A `(0; 0)` al nodo B `(80; 0)`; trazo del mismo tipo y ancho. Un punto está «junto» si dista del eje **menos** de `s` (`d² < s²`), en la rejilla de 1 mm.
- **T1(y)**: `(0; y) → (20; y) → (30; y + 10)`.
- **T3**: `(0; 11) → (10; 1) → (30; 1) → (40; 11)`. Sus extremos distan 11 m del camino.

- [ ] CA-H075-0 `[PREGUNTA: aplicada la recomendada]` (qué es «ir a lo largo»): solo se reutiliza un tramo continuo del trazo a menos de `s` que contenga una cuerda cuyo ángulo con el camino, en su pie, sea menor que el ángulo mínimo. Una T y una X a 90°, 60°, 45° y al ángulo mínimo exacto conservan sus paradas, posiciones, clase y coste de hoy, sin `reused_road` (test que ya pasa y protege CU-01 y CU-02).
- [ ] CA-H075-1: T1(1,0) y T1(1,99). El inicio queda en el nodo A (`ExistingNode`): no parte el camino ni crea un nodo (con 1,0 m ya lo hace «Unión de extremos»; con 1,99 m no hay contacto y lo exige P4). La parada de separación es `OnSection` en `(20,999; 0)` con 1,0 m y en `(20,009; 0)` con 1,99 m (pie del último punto junto). El trozo A-parada reutiliza el camino y el posterior no. La clase es `Adjusted` con los motivos `joined_node` (por el nodo A) y `reused_road`, y ningún otro, y el coste es el del trozo nuevo. Hoy falla: ningún trozo reutilizado.
- [ ] CA-H075-2: T1(1,0) y T1(1,99) escritos a mano al revés (empiezan en `(30; y + 10)` y acaban en `(0; y)`) dan las mismas paradas en las mismas posiciones; se reutiliza el último trozo y no el primero.
- [ ] CA-H075-3: T3 da reutilización [no, sí, no], con dos paradas `OnSection` en `(9,001; 0)` y `(30,999; 0)`. Con el camino partido en un nodo en `(20; 0)`, da [no, sí, sí, no]: los dos tramos del camino salen reutilizados.
- [ ] CA-H075-4: camino como el del montaje y trazo, ambos de 3 m, el trazo recto de `(-10; y)` a `(90; y)`. Con y = 2 m y con y = 3 m da `overlap` sin `reused_road`; con 3,001 m, `Buildable`; con 1,999 m, `reused_road` sin `overlap`.
- [ ] CA-H075-5: al construir T1(1,0), el camino queda en 2 tramos y hay 1 tramo nuevo; al construir T3 (sin el nodo intermedio), 3 y 2. Ningún par de nodos tiene dos tramos. El trabajo cobrado es el de la longitud de los trozos nuevos del eje resuelto y coincide con el del plano.
- [ ] CA-H075-6: en T1(1,0), T1(1,99), T3, los trazos de CA-H075-4 y sus invertidos, las posiciones de las paradas coinciden al milímetro y la clase, los motivos y el coste son iguales.
- [ ] CA-H075-7: (a) T3 con el camino partido en un nodo en `(32,998; 0)`, a `s − 1` mm del pie `(30,999; 0)`: la parada se une a ese nodo. (b) `(0; 11,999) → (10; 1,999) → (10 + L; 1,999) → (20 + L; 11,999)`: solo los dos vértices del paralelo y lo que hay entre ellos están junto, así que las paradas distan L. Con L = 1,999 m da `node_spacing`; con L = 2 m es construible (`Adjusted`, `reused_road`).
- [ ] CA-H075-8 (tras la 079): `(0; 10) → (10; 0) → (30; 0) → (40; 10)` escrito como dos secciones del plano que comparten `(20; 0)`, exactamente sobre el eje (así el nodo del plano no se mueve: CA-H079-7b). El tramo reutilizado sale reutilizado en las dos, con una sola parada en `(20; 0)`, común a las dos secciones. Al construir no se crea ningún nodo en `(20; 0)` ni ningún tramo nuevo sobre el camino.
- [ ] CA-H075-9: T1(1,0) con tipo pasarela junto al camino no da `reused_road` ni pone paradas sobre el camino.

## Preguntas abiertas
- **P1** `[PREGUNTA: aplicada la recomendada]` ¿Dónde cae la unión? Aplicado: en el último punto del trazo que aún está a menos de la separación; la parada va en su pie sobre el camino y el tramo nuevo sigue desde ella.
- **P2** `[PREGUNTA: aplicada la recomendada]` ¿Y si desde ese punto el trazo se aparta con un ángulo menor que `union_angulo_min_grados`? Aplicado: el ángulo se mide en el eje resuelto, desde el pie; justo por debajo del mínimo da `junction_angle`, como en la unión de extremos, y en el mínimo exacto, `Adjusted`.
- **P3** `[PREGUNTA: aplicada la recomendada]` ¿Y si la parte que va junto, o la que queda nueva, mide menos que `separacion_nodos_min_m`? Aplicado: las reglas de nodos de hoy, sin excepción nueva (junto a un nodo se une a él; dos nodos nuevos demasiado juntos dan `node_spacing`).
- **P4** `[PREGUNTA: aplicada la recomendada]` ¿Y si el trazo empieza o acaba junto al camino, en una parte reutilizada, sin que su superficie lo toque (entre la semisuma de anchos y `s`)? Aplicado: el extremo va a su pie sobre el camino (o al nodo a menos de `s`, `OnSectionOrNode`), como la parada de P1; fuera de una parte reutilizada, «Unión de extremos» no cambia.

## Notas de implementación
- La parada nueva es `OnSection` (o el nodo, con `SectionContext.OnSectionOrNode`): con ella `RoadReuse.Of`, el evaluador, el coste y la construcción ya trabajan por trozo.
- Un recto tiene cuerdas largas: el punto de separación se busca a lo largo de la cuerda, no solo en los vértices, y en enteros.
- `SectionResolver.cs` ya pasa de 300 líneas: la búsqueda va en su propia clase.
- Las pasarelas no reutilizan caminos ni al revés (regla 9).
- Rendimiento (lo comprueba la revisión, no es criterio): la búsqueda recorre pares de cuerdas, sin bucles de paso fijo sobre la distancia.

## Fuera de alcance
- La edición del camino existente cuando el ancho o el tipo difieren (segunda frase de la regla).
- La reutilización entre tramos del propio plano.
- La diferencia de ancho: `RoadReuse.Of` no lo mira y no cambia (un trazo de otro ancho junto al camino reutiliza el camino tal como está).

## Archivos
Producción: 4, contados contra `main` `124e3655` y recontados por r856 contra `42b37fe0` (con la 079b y la 074: `FindReused` sigue en `RoadPlanTopology.cs:300-313`, con la misma condición; `SectionResolver.cs` 298 líneas). Recontado por r864 contra `07349c36` (con `r847`): siguen siendo 4; `FindReused` sigue en `RoadPlanTopology.cs:300`, `SectionResolver.cs` 298 líneas y `SectionEnds.cs` 279. Recontar tras la 079. En serie con la 079b-5 (`RoadPlanTopology.cs`, `SectionEnds.cs`).
- src/Simulation/Roads/ReuseBoundaries.cs (nuevo: dónde el trazo se arrima o se aparta)
- src/Simulation/Roads/SectionResolver.cs (añade esas paradas)
- src/Simulation/Roads/SectionEnds.cs (P4: el extremo de una parte reutilizada va a su pie)
- src/Simulation/Roads/RoadReuse.cs (solo si el trozo cortado no sale reutilizado tal como está; antes `FindReused` en `RoadPlanTopology.cs`, movido por la 079b-5, que además rechaza hoy el trazo que va junto y se aparta)
- Test: tests/Simulation.Tests/Roads/PartialReuseTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación (revisados por `qa-tester`).

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 079 (abierta); 069, 079b y 074 (integradas).
- Antes de `Lista`: con la 079 integrada, comprobar los criterios ejecutando contra ese código y recontar «Archivos».

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
