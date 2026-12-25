# Historia 050b: El muro levantado conserva el largo de su línea

> **Épica**: terraformacion · **Estado**: Lista (tras 050) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: TD-482, segunda parte de la [050](historia-050-cara-de-un-muro-oblicuo.md) (decisión del usuario del 2026-12-24: el muro sigue la línea que se dibuja)
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), reglas 9 y «Demoler», F3 y F5 · **ADR**: ADR-0016 (aprobado)

## Problema
La 050 mide bien el plano, pero la sección guardada del muro (`WallSection`) no lleva su largo: la demolición (`WallDemolition`) y la piedra comprometida (`CommittedEarth`) lo vuelven a sacar de la orientación.

## Criterios de aceptación
- [ ] CA-H050b-1: un muro oblicuo levantado con su material reservado: la reserva de cada tramo es la de su cara por la línea (largo × altura), y demolerlo entero deja libre esa misma cantidad y cuesta las horas de esa cara. Fallo inicial: la aserción de la cantidad reservada, que hoy sale de la orientación. Dónde acaba el material es de la 051.
- [ ] CA-H050b-2: demoler una parte devuelve la cara de esos segmentos; lo demolido más lo que queda suma la cara inicial.
- [ ] CA-H050b-3: con un muro oblicuo de piedra sin terminar, `CommittedEarth.WantedStone` es la suma de sus caras por la línea; con uno de madera, `WallNeeds` da esa misma cara en madera.
- [ ] CA-H050b-4: guardar y cargar conserva el largo de cada sección y el hash; un guardado de la versión anterior se lee midiendo por orientación. Se corrigen `A_section_of_a_version_it_does_not_know_is_rejected` (la versión desconocida pasa a 3) y el valor de `The_hash_of_a_state_already_covered_has_not_changed`; el informe dice los dos hashes. El guardado de la versión 1 se prueba con bytes de esa versión fijados en el test, no con el escritor nuevo. Un largo ≤ 0 en el guardado da `InvalidDataException` y no cambia nada.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/World/Terraforming/Walls.cs` (`WallSection` con su largo; escritura y lectura)
- `src/Simulation/World/Terraforming/WorkOrders.cs` (copia el largo al crear la sección)
- `src/Simulation/World/Terraforming/WorkOrders.Saving.cs` (versión de la sección del guardado)
- `src/Simulation/World/Terraforming/CommittedEarth.cs`
- `src/Simulation/World/Terraforming/WallDemolition.cs`

Si el largo necesita un sexto archivo, se para y se consulta. La versión del guardado puede cambiar el hash aunque no haya muros: la sesión lo comprueba con el punto del día 1 12:00 y lo dice.

## Dependencias
Depende de 050. Antes de cerrar la 088d3. Sus 5 archivos, recontados contra `82291af3` (r776), no coinciden con los de la 088d, 088d2 ni 088d3.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
