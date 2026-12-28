# Plan de la pasarela para el MVP (2026-12-28)

Sesión `r1070-pasarela`, contra `main` en `c67c6d930`. Lectura de fichas, especificación y código; no se ha compilado, probado ni jugado.

## 1. Qué hay hecho
**La geometría y la validación existen; el jugador no puede usar nada.**
- **Hecho:** datos de materiales y límites (`movement.jsonc`, caminos 002); validación del plano, tablero, pilares, paso sobre caminos y paso de colonos (017, 024a-c; `FootbridgePlan.cs`, `FootbridgePiers.cs`); piezas de tipo pasarela (`RoadPlanPieces.cs:322`); hierba en la partida (vegetación 029); botón «Pasarela» y sus textos.
- **No hay tipo de camino pasarela:** `types.jsonc` solo tiene tierra.
- **La partida no monta las reglas:** `SessionRoadRules.cs` («There are no footbridges yet»).
- **La herramienta no dibuja:** `roads_footbridge` no tiene el contexto `draw` (`controls.jsonc:58`) y el plano manda siempre el tipo 0 (`RoadPlanController.cs:188`).
- **Los pilares no se guardan, no hay malla** y no he encontrado código que calcule la altura propuesta (fórmula F2 de la interfaz).

## 2. Cadena mínima (12 historias, todas con ficha)
Archivos de producción según cada ficha; no los he recontado uno a uno contra el código.

| Orden | Historia | Qué aporta | Archivos | Espera a |
|---|---|---|---|---|
| 1 | caminos **029d-1** | tipo pasarela en `data/` (cambia el hash) | 5 | — (`Lista`) |
| 2 | caminos **029c-1** | la red guarda los pilares | 3 | — (`Lista`) |
| 3 | caminos **029g** | textos de los 9 motivos de rechazo | 3 | — (`Lista`) |
| 4 | caminos **029d-2** | no pasa sobre acopios ni edificios | 4 | 029d-1 |
| 5 | caminos **029c-2** | publica los pilares | 5 | 029c-1 |
| 6 | herramientas **110** | el plano admite trazos de pasarela | 5 | 029d-1 |
| 7 | caminos **029c-3** | confirmar fija los pilares | 3 | 029c-2 |
| 8 | caminos **037** | malla de tablero y pilares | 5 | 029c-2, 029d-1 |
| 9 | caminos **010d-1** | se construye recta, sin tocar el terreno | 2 (hasta 4) | 029d-2, 029c-3 |
| 10 | montaje **031a** | las reglas entran en la partida | 3 | 029d-1, 029d-2, 029c-3, 010d-1 |
| 11 | herramientas **111** | clic, Enter e imán con Pasarela; captura | 3 | 110, 031a |
| 12 | caminos **038** | se ve en el valle; captura | 3 | 037, 031a, 111 |

**Parejas que no comparten archivos** (máximo dos compilando): 029d-1 + 029c-1 → 029d-2 + 029c-2 → 029c-3 + 110 → 010d-1 + 037 → 031a → 111 → 038. La 029g entra en cualquier hueco.

**Series por archivo:** `BuildRoadHandler.cs` (029d-2, 029c-3, 010d-1); 029c-2 mejor tras herramientas 052b (publicación de la red); `terrain_view.jsonc` (037 con vegetación); `ValleyView.cs` (038 con 048). Ninguna toca lo que hoy reclaman `r1021-056`, `r1065` o `r1068`.

**No hacen falta para verla puesta:** 018, 029a, 029b, 029e, 029f, 010d-2, montaje 031b y terraformación 014b-3 (rutas, corte por agua, madera y obras ajenas). Aunque 018, 029a y 029f figuren `Lista`, no lanzarlas para el MVP.

**Consecuencias de ese recorte:** una crecida que tape el tablero no lo marca como cortado; la hierba de debajo crece igual que fuera (fila PA2 de la épica, falta el valor de sombra).

## 3. Fichas y épicas que sobran o se contradicen
| Dónde | Problema | Arreglo (lo hace la principal) |
|---|---|---|
| `epics/pasarelas.md` | «Aplazada» y «no se lanza ninguna» hasta cerrar hito y épica de caminos, pero sus fichas dicen «MVP: sí» | decisión 1 |
| `epics/pasarelas.md` | la tabla lista las partidas (029c, 029d, 010d) y le faltan las hijas, 037 y 038; el orden pone 018 antes de 010d; pide escribir un montaje que ya existe (031a/b); «seis motivos» son 9 | reescribir tabla y orden |
| `epics/caminos.md`, `indice.md`, `herramientas-de-trazado.md:313` | caminos sigue listando 029c-1 a 029d-2 y 010d-1/2; el índice cuenta 8; herramientas la da por aplazada | alinear tras la decisión 1 |
| 029c, 029d, 010d, 024, montaje 031 | partidas: no se ejecutan | dejarlas como referencia |
| montaje 031a, 010d-1 | condicionan a «si vegetación 029 ya está hecha» (lo está) y citan un reclamo de `r323` que ya no sale en la lista | 3 archivos fijos, con `SessionVegetation.cs` |
| herramientas 110 | pone los extremos a ras de suelo; la interfaz (F2) propone 0,5 m por encima, decidido el 2026-11-26 | decisión 2 |
| herramientas 111 | la especificación pide dos clics, un extremo y otro, en un solo tramo; la ficha no lo exige y podría salir una pasarela de varios puntos | añadir el criterio; recontar archivos |
| 029c-3 + `EditRoadHandlers.cs:308` | una pasarela terminada no se puede borrar y, con obra al instante, toda pasarela nace terminada | decisión 3 |

## 4. Huecos sin historia
- **Borrar una pasarela puesta** (decisión 3).
- **Excavar, rellenar o dejar un acopio debajo:** las obras ajenas ignoran las pasarelas (`RoadFootprints.cs:105`) y el juego no rechaza el acopio. 014b-3 cubre las obras; el acopio no tiene ficha.
- **Vista previa:** no he visto dibujo propio para la pasarela antes de confirmar (ni pilares ni nivel del agua, que la especificación pide). Sin probar en el juego.

## 5. Decisiones para el usuario
**1. ¿Se reactiva la pasarela para el MVP, solo con las 12 historias de arriba?** Hoy la épica prohíbe lanzarlas y la meta del MVP la pide.
*Recomendada:* sí; el resto de la épica sigue aplazado y no se espera a cerrar caminos.

**2. ¿A qué altura queda el tablero?**
- A) A ras de las dos orillas: enlaza con los caminos sin escalón y sin obra. Si la orilla tiene un bulto que sobresale, el juego la rechaza y hay que mover un extremo.
- B) 0,5 m por encima, como dice la especificación: pasa bultos, pero cada extremo necesita una rampa de tierra; sin ella se ve un escalón. Necesita al menos una historia más.

*Recomendada:* A para el MVP, sabiendo que se aparta de lo que aprobaste; elegir la altura queda para después.

**3. ¿Se puede borrar una pasarela ya puesta?** Hoy no: si el jugador la pone mal, se queda para siempre.
*Recomendada:* sí, al instante en el MVP, con una historia nueva antes de la 038 (unos 3 archivos: `EditRoadHandlers.cs`, `RoadEditMarks.cs`, textos). La especificación dice que desmantelar cuesta trabajo; sin colonos ese coste no se puede pagar.

**4. ¿Importa que se pueda excavar o amontonar tierra bajo la pasarela?** Podría quedar un pilar en el aire o el tablero enterrado.
*Recomendada:* dejarlo así en el MVP y anotarlo en la épica con destino 014b-3 (añadiéndole el caso del acopio).

**5. ¿Basta con ver la pasarela después de confirmar?** Antes de confirmar probablemente se vea como una franja en el suelo.
*Recomendada:* sí; decidirlo con la captura de la 111 y, si confunde, hacer su historia.

**6. ¿La pasarela sale gratis?** Muestra la madera que gastaría, pero no hay colonos ni reservas que la den (ya aplicado en 010d-1).
*Recomendada:* confirmar que sí en el MVP.

## Respuestas del usuario (2026-12-28)

**2. Alturas (sustituye a la A/B).** Los dos extremos tienen altura configurable; por defecto, 0,5 m sobre el punto elegido. El segundo admite: la altura del primero, sobre el terreno o a mano. Más adelante, también con la pipeta de alturas, cuando exista. Sustituye a la `[PREGUNTA]` aplicada en la herramientas 110.

**Dónde se pone.** En cualquier sitio, no solo de orilla a orilla: sobre algo que aún no existe (un estanque previsto), sobre un camino o entre dos colinas. Ya lo dice la regla 9 («se puede trazar en cualquier sitio»); ninguna herramienta puede exigir agua ni cauce.

**4. Excavar bajo una pasarela ya puesta (usuario, 2026-12-28): C, después del MVP.** El pilar queda en el aire. Destino: fila PA4 de `production/epics/pasarelas.md`, con la preferencia por A (el pilar se alarga) como recomendación, sin decidir.

**3. Borrar una pasarela (usuario, 2026-12-28): A, al instante.** Historia caminos 040.

**5. Ver antes de confirmar (usuario, 2026-12-28): A, en 3D.** Historia herramientas 155. La elección de alturas es la 156.

**6. Madera (usuario, 2026-12-28): A, gratis.** Regla general del MVP: nada consume materiales ni recursos.
