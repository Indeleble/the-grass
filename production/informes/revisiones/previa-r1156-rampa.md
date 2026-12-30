---
titulo: Revisión previa de r1156-rampa
sistema: produccion
estado: borrador
fecha: 2026-12-30
relacionados:
  - production/stories/caminos/historia-042-rampa-automatica-desde-una-pasarela.md
---
# Revisión previa: r1156-rampa (caminos 042)

> Revisión independiente de solo lectura, sesión `r1157-revisar-rampa`, 2026-12-30 · Diff `main...sesion/r1156-rampa`, commits `c2f28a369`..`69b86f217` (3 archivos de producción).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 0

El caso del usuario funciona, también con la orden real. Los defectos salen alrededor: un talud tras la rampa, una unión cerca del extremo y dos bordes.

## Filtro sin modelo
- `comprobar-premisas`, `comprobar-historia` y `validar-docs`: limpios.
- `comprobar-deuda`: solo TD-481 es EXACTA. La parte de `PointAt` está pagada; queda abierta la de rehacer el perfil, con historia (herramientas 076).
- Tests de la historia y `TerrainFollowingProfileTests`: 49 de 49 en verde. No he repetido las rápidas, las lentas ni el hash: son los de la ficha.
- Historial: refactor, test, implementación y refactor, en commits separados. El traslado de `RoadPlanElevation` es literal y la búsqueda binaria da la misma cuerda que el bucle.
- Sin pasarelas no se entra en el código nuevo (`decks.Count > 0`), coherente con el hash igual de la ficha.

## Caso del usuario (test temporal, borrado)
Extremo a 0,5 m y camino de 1,5 m, en los dos sentidos del trazo.
- **Orden real** (`GameSession` + `BuildRoadHandler`): pendiente a lo largo de −20, −10, −5, 0, 5, 10 y 20 %, lateral de 0 y 10 %, con el nodo anclado y sin anclar. **56 de 56 aceptadas**, y la vista previa dice lo mismo que la orden.
- El terreno queda en rampa, igual en los dos sentidos. En llano, la celda que está a 1 m del extremo sube 0,232 m y la siguiente queda a ras.
- **Solo evaluación**, 20 m de camino: de −20 a +25 %, construible con lateral de 0 y 20 %. Con −25 % no: la rampa (26,8 %) no alcanza el suelo en 20 m. Es lo que pide la regla 9.

## Hallazgos

### H1 (medio): la rampa no se para si cruza el suelo entre dos muestras
`src/Simulation/Roads/AccessRamp.cs:50-67`. Solo cuenta como «tocar» que la muestra siguiente quede a un paso o menos. Si el suelo sube de golpe y la rampa pasa de estar encima a estar debajo, sigue subiendo en trinchera y queda libre de `max_terrain_adjustment_m`.
- **Escenario:** extremo a 0,5 m, llano y, a unos 3 m, un talud de 3 m de alto. Es **construible**, con unos 2,2 m de corte (a 5 m del nodo, suelo a 3,00 m y camino a 0,77 m). Con un talud de 2 m, más suave, **no** es construible.
- Con el extremo a ras, el mismo talud de 3 m tampoco lo es: subir el tablero 0,5 m salta la regla 3.
- **Incumple** la regla 9 («hasta tocar el suelo, y desde ahí sigue el terreno») y CA-H042-4.
- **Arreglo:** si el signo de `perfil − rampa` cambia entre dos muestras, ahí está el pie. El paso empinado lo marcará `slope_too_steep`. CA-H042-6 no cambia: allí el suelo está por encima desde el principio.
- **Test:** los taludes de 2 y 3 m, los dos no construibles.

### H2 (medio): con un camino que cruza cerca del extremo, el acceso no es construible
`src/Simulation/Roads/RoadPlanRamps.cs:252-264` (`Towards`), al que llega el perfil nuevo. Los 8 m de `junction_ramp_m` mezclan el perfil con el plano de la unión. Mezclar una rampa que ya va al máximo la hace pasar del máximo: `ramp_too_steep`, también en llano exacto y aunque la rampa toque el suelo mucho antes de la unión.

| Extremo | Camino existente a (medido) | Resultado |
|---|---|---|
| 0,50 m | 3, 3,5 y 4,3 m | no construible; desde 5 m, sí |
| 0,66 m | de 3 a 8 m | no construible; a 12 m, sí |
| 1,00 m | de 3 a **12 m** (la rampa mide 3,73 m) | no construible; a 14 m, sí |

- Igual si el camino cruza o si termina en T. No es una regresión: en `main` tampoco eran construibles.
- Unir la pasarela con un camino cercano es un uso normal, y la ficha no lo excluye.
- **Arreglo:** que la mezcla no actúe sobre las muestras de la rampa del tablero, solo entre su pie y la plataforma. Es un cuarto archivo de producción, dentro del límite. Si la rampa no cabe antes de la plataforma, sigue sin ser construible.
- **Test:** 1,00 m con caminos a 6, 8 y 12 m, construibles; a 3 m, no.

### H3 (menor): un tablero casi a ras cumple peor que uno más alto
`AccessRamp.cs:98-104`. Con el extremo a un paso o menos (0,134 m), la muestra del nodo no se marca como rampa y se le aplica `max_terrain_adjustment_m`.
- **Escenario:** camino de 3 m con lateral del 25 %. Con el extremo a 0,13 m no es construible (`terrain_adjustment(0,0)`); a 0,14 m, sí. Igual con 4 m de ancho y 19 %.
- **Arreglo:** marcar la muestra del extremo cuando su cota no es la del perfil. A ras exacto sigue sin haber rampa.

### H4 (menor): la rampa puede pasar por encima de un nodo que cae entre dos muestras
`src/Simulation/Roads/TerrainFollowingProfile.cs:210-213` y `:216-219`. El tope es la primera muestra **a partir** del nodo, no el nodo.
- **Escenario:** extremo a 0,66 m y camino existente a 2,1 m, a cota 0. Es construible y el perfil pasa por el nodo a 0,099 m. En `main` no era construible.
- La pendiente real hasta el nodo es mayor que el máximo y nadie la mide: la plataforma cubre todo el tramo y no queda rampa que comprobar.
- **Arreglo:** acabar en la última muestra antes del nodo y comprobar la pendiente desde ella hasta la cota del nodo.
- **Test:** ese caso, no construible.

## Comprobado y sin hallazgo
- Determinismo: enteros, `Int128`; el `HashSet` solo se consulta. Sin números de diseño en el código.
- La orden, el plano y la superficie usan el mismo perfil (`FollowingProfileOf`).
- Dos pasarelas enfrentadas, pasarela del mismo plano y límite del jugador: correctos.
- Las cinco decisiones `[PREGUNTA]` de la ficha son razonables. La segunda («tocar el suelo») cambia con H1.

## Apuntado, con destino (no bloquea)
- Hueco entre tablero y tierra: 042b. Motivo propio: 042c. Varios caminos en un extremo: 042d. Rótulos: 042e.
- Al integrar, la principal: J7 en `hallazgos-abiertos.md`, la fila 042 de `pasarelas.md` (dice «Lista») y TD-481 (parte pagada).
- Pendiente del usuario: probarlo en el juego.
