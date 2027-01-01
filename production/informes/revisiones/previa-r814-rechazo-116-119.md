# Revisión previa: r814-rechazo-116-119 (herramientas 119 y 116)

> **Rama revisada**: `sesion/r814-rechazo-116-119` en `30f01f52` (primera pasada en `af9fb134`) · **Revisor**: `r821-previa-r814` (Opus, solo lectura) · **Fecha**: 2026-12-25

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

La primera pasada dio tres hallazgos (M1, m1 y m2). La sesión original los ha cerrado en `86717e7d`, `ce4513fe` y `30f01f52`, solo con un test y fichas: `src/` y `data/` no han cambiado desde `af9fb134`.

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos en la primera pasada; el código de producción es el mismo. `comprobar-historia.ps1 -Rama`: 4 historias, sin problemas.
- Batería: vale la de las fichas (rápidas en verde también tras los arreglos; lentas y hash del día 1 a las 12:00 de antes, con el mismo código de producción). En el repaso no se ha ejecutado ningún test, tampoco el nuevo.
- El test (`501fd0a4`) va antes que la implementación (`4c2ab783`), con aserciones que fallan por la razón esperada.
- Árbol de la rama limpio. Se fusiona con `main` (`e4856bdc`) sin conflictos.

## Hallazgos cerrados

### M1 (medio, 119): en terreno irregular, B puede rechazarse aunque el ancla se resuelva
`src/Simulation/Roads/BuildRoadHandler.cs:36`, `src/Simulation/Roads/TerrainFollowingProfile.cs:453-469`.

- **Causa**: al partir S, el perfil de la parte se muestrea a otras distancias. Cambian un poco la altura del enlace, el movimiento de tierras y el coste, que entra en la huella. B se rechaza con `ResultChanged`.
- **Medido en la primera pasada** con un test desechable y encargos reales, en 4 relieves ondulados:

| Distancia del corte al ancla | Casos | B se aplica | B se rechaza |
|---|---|---|---|
| 12 a 45 m | 120 | 103 | 17, solo por el coste |
| 3 a 8 m | 72 | 0 | 72, porque B pasa a no construible |

- **Límite de la medida**: S se colocó construido sin allanar el terreno; en una partida la frecuencia puede ser otra.
- **No es un fallo de `AnchoredRoad`**, que elige bien la parte. El rechazo es seguro: el estado no cambia y el plano vuelve al jugador. Una tolerancia en la huella iría contra ADR-0003 D7.
- **Cierre comprobado**:
  - `Preview_AnchoredToASplitRoadOnUnevenGround_IsWhatTheHandlerWorksOut`: terreno ondulado, `RoadWorkOrders` real y S ya partido. Compara la huella de la publicación con la del estado, y exige que B se aplique y quede unido.
  - El límite está escrito en la ficha 119, junto a CA-H119-1.
  - CA-H115-8 pide ya terreno ondulado y el coste real de la obra.
- **Lo que queda** (B confirmado antes de aplicarse A) lo cierra la 115, que evaluará B con A ya aplicado.

### m1 (menor, 116): la 115 no decía que esperase a la captura de CA-H116-4
Cerrado: «Dependencias» de la 115 dice «No se integra sin la captura de CA-H116-4», con el motivo.

### m2 (menor, 116): la ficha 018b-2b-2 pedía el texto viejo
Cerrado: la captura y las notas llevan los textos nuevos en los dos idiomas. El texto viejo solo queda en el «Contexto» de la 116, donde describe el problema.

## Captura de CA-H116-4: no es un hallazgo, es un pendiente
- **Por qué no bloquea esta rama**: `sesiones.md` (revisión antes de integrar, punto 3) deja como pendiente lo que tiene que ver el usuario. La ficha lo declara y dice qué mirar.
- **Qué indica el código**: `ToolPanel.tscn:57` parte el texto por palabras, así que la etiqueta no ensancha el panel y el texto crece hacia abajo. Es lectura del código: que quepa no está comprobado en pantalla.
- **Qué hay que hacer**: la 116 sigue `Implementada` y no se cierra en lote. La principal toma la captura con el MCP **antes de integrar la 115**, que quita la forma de provocar el rechazo. Flujo F3 de `tests/visual/flujos-mcp.md`, en inglés y en español: en pausa, confirmar dos caminos que se cruzan, y reanudar.
- **Qué mirar**: que el texto se vea entero, que no quede en una columna demasiado estrecha y que los botones no se salgan de la pantalla. La acepta el usuario. Vale también para la 018b-2b-2.
- **Si no cabe**: se arregla en `ToolPanel.tscn` antes de cerrar la 116.

## Revisado y sin defecto
- **Una sola resolución del ancla**: `AnchorsStand` y `SectionEnds` usan `AnchoredRoad.Of`. El identificador desconocido se comprueba antes de leer el tramo.
- **Determinismo**: aritmética entera, candidatos en orden de identificador y desempate por el menor.
- **Partes muertas**: `RoadNetwork.SectionsNear` no devuelve tramos en estado final. Si la parte que contenía el punto ya no está, se rechaza (probado también a 1 m del corte).
- **`RoundingMm = 5`**: valor técnico justificado en su comentario.
- **Ancla a un camino retirado**: la vista previa puede darlo por construible y el manejador lo rechaza. Ya pasaba antes, y hoy no se llega desde el juego.
- **Textos**: coinciden con CA-H116-1 y CA-H116-2, y la clave no cambia.
- **`CurveNodeGame`**: el puerto de encargos es opcional y por defecto sigue siendo `AcceptingOrders`; los demás tests no cambian.

## Deuda
`comprobar-deuda.ps1 -Rama`: EXACTA TD-495 y TD-502 (`BuildRoadHandler.cs`), las dos de esfuerzo M. El cambio no toca las cuerdas de los arcos ni las pasarelas, así que no cumple sus disparadores. Las CARPETA tampoco obligan.

Queda apuntado, porque no se puede solucionar ahora:
- El rechazo por coste de M1: lo recoge la 115 (CA-H115-8), bloqueada por la 114.
- El soak de 10 días: va con la tanda.
