# Plan de las rampas de pasarela (2026-12-30)

Sesión `r1154-plan-rampas`, sobre `4e89d7a85`. Lectura de código y especificación; no se ha compilado, probado ni jugado, ni he visto la captura del usuario.

## 1. Por qué sale «Demasiado lejos del suelo»
1. La herramienta manda todos los caminos como «seguir el terreno» (`RoadPlanAssembler.cs:263`).
2. Al engancharse a la pasarela, el camino toma la cota del tablero (regla 1): 0,5 m sobre el suelo, el valor por defecto (`drawing.jsonc:57`).
3. En ese modo no puede separarse más de 0,5 m del suelo (`movement.jsonc:46`), medido en todo su ancho (`TerrainFollowingProfile.IsApart`).

La altura por defecto está justo en el límite: en llano exacto pasa, y con una inclinación lateral mínima o el redondeo de la cota, ya no.

**La especificación ya lo preveía:** la regla 9 dice que esos tramos «se tratan como rasante fija y su terraformación es el acceso», y CA-36c lo prueba. Ningún código lo hace, y elegir rasante fija a mano está aplazado (herramientas 134 a 135b).

## 2. Por qué los extremos quedan en el aire
- Es lo especificado para una pasarela suelta: el tablero no toca el terreno (`RoadTerraformingRequest.cs:418`) y el escalón se queda hasta que llega un camino. Como ningún camino puede llegar, se queda siempre.
- **La rampa sola no basta.** El terreno tiene una altura cada 2 m. Si el extremo cae entre dos celdas, la tierra llegaría 0,38 m por debajo del tablero (calculado para 0,5 m de altura). Lo cierra la 042b.

## 3. Choque con la especificación aprobada: texto propuesto, sin aplicar
Lo aprobado es una pendiente uniforme entre los dos clics. Con un clic a 40 m saldría un terraplén de 40 m; el usuario pide bajar cuanto antes y seguir por el suelo.

**`logistica/caminos`, regla 9, «Extremos», última frase**
- *Antes:* «Los tramos que se unen a ellos toman su altura (regla 1), se tratan como rasante fija y su terraformación es el acceso: si se trazan con la pasarela, su coste se muestra junto a ella.»
- *Después:* «Los tramos que se unen a ellos toman su altura (regla 1). Un tramo que sigue el terreno sale del extremo en rampa, con la pendiente `min(pendiente_max_grados[tipo], límite del jugador)`, hasta tocar el suelo, y desde ahí sigue el terreno (regla 3). La rampa se rige por la regla 4: no cuenta para `ajuste_terreno_max_m` y su terraformación es el acceso, que puede rellenar bajo el tablero hasta una celda desde el extremo, sin pasar de él. Si el tramo termina antes de tocar el suelo, no es construible, salvo que su otro extremo sea también de una pasarela: entonces es una rampa uniforme entre los dos. Un tramo de rasante fija sigue la regla 4 entera. Si se trazan con la pasarela, su coste se muestra junto a ella.»

**`interfaz/herramientas-de-trazado`, regla 13, «Uniones coherentes con la física»**
- *Antes:* «El camino que llega a un extremo toma su cota (`logistica/caminos`, regla 1) y se trata como rasante fija: su terraformación es el acceso, […]»
- *Después:* «El camino que llega a un extremo toma su cota (`logistica/caminos`, regla 1) y baja en rampa hasta el suelo (`logistica/caminos`, regla 9): su terraformación es el acceso, […]» (el resto, igual)

**`pruebas.md` de caminos:** añadir CA-36d (extremo a 1,00 m en llano: el pie de la rampa, a 3,73 m) y CA-36e (camino de 3 m: no construible). La regla 4, CA-13b y CA-41 no cambian.

## 4. Historias
| Historia | Qué da | Archivos | Espera a |
|---|---|---|---|
| 042 | la rampa hasta el suelo, en la simulación | 3 | el texto de la sección 3 |
| 042b | la tierra llega al tablero, sin escalón; captura | 4 | 042 |
| 042c | motivo propio «alárgalo», en dos idiomas | 5 | 042 y `r1153` |
| 042d | dos o más caminos en el mismo extremo | 2 | 042b y el reclamo de `r1021-056` |
| 042e | los dos rótulos no se pisan | 4 | `r1153` (independiente de la 042) |

- Orden: 042 → 042b → 042c → 042d; la 042e, en cualquier hueco. La 042 y la 042b pueden ir en cadena.
- **Rampas a 15°:** 1,87 m para 0,5 m de altura, 3,73 m para 1 m y 5,60 m para 1,5 m, en llano.
- **Sin cubrir:** los colonos aún no recorren nada en la partida (la rejilla de rutas no está conectada, TD-498). El paso se comprueba con tests, no jugando.

## 5. Preguntas para el usuario
**1. ¿La rampa baja lo más rápido posible o repartida hasta donde haces clic?**
- A) Rápido: baja con la máxima inclinación del camino (15°) y luego sigue por el suelo. Poca tierra.
- B) Repartida: una cuesta suave hasta el clic, con un terraplén tan largo como el camino. Es lo que dice hoy el documento.

*Recomendada:* A, lo que pediste. Hay que aprobar el texto de la sección 3.

**2. ¿Puede la rampa meter un poco de tierra bajo la punta de la pasarela?** Son 2 m como mucho y nunca por encima del tablero. Sin eso, a veces quedaría un escalón de hasta unos 40 cm entre la tierra y la madera.
*Recomendada:* sí. Va en el mismo texto.

**3. Si el camino es demasiado corto para llegar al suelo, ¿lo rechazamos o lo alargamos solos?**
*Recomendada:* rechazarlo diciendo «alárgalo». Alargarlo solo pondría camino donde no hiciste clic.

**4. ¿Hace falta ya que salgan varios caminos de la misma punta?** Con las tres primeras historias, sale uno por punta; el segundo se rechazaría.
*Recomendada:* sí, pero la última (042d); mientras, se puede bifurcar pasada la rampa.
