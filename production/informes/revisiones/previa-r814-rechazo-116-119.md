# Revisión previa: r814-rechazo-116-119 (herramientas 119 y 116)

> **Rama revisada**: `sesion/r814-rechazo-116-119` en `af9fb134` · **Revisor**: `r821-previa-r814` (Opus, solo lectura) · **Fecha**: 2026-12-25

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 0

Los tres se cierran con un test y con texto en fichas. No hay que cambiar el código de producción.

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas.
- Batería: vale la de las fichas (rápidas y lentas en verde, hash del día 1 a las 12:00 sin cambio). No se ha repetido.
- El test (`501fd0a4`) va antes que la implementación (`4c2ab783`), con aserciones que fallan por la razón esperada.
- Árbol de la rama limpio.

## Hallazgos

### M1 (medio, 119): en terreno irregular, B puede seguir rechazándose aunque el ancla ya se resuelva
`src/Simulation/Roads/BuildRoadHandler.cs:36`, `src/Simulation/Roads/TerrainFollowingProfile.cs:453-469`, `tests/Simulation.Tests/Roads/AnchorOnASplitSectionTests.cs`.

- **Causa**: la altura del enlace sale del perfil del tramo que lo contiene. Al partir S, el perfil de la parte se muestrea a otras distancias y se ancla en otros nodos, y la altura cambia un poco. Cambian con ella el movimiento de tierras y el coste, que entra en la huella en milisegundos. B se rechaza con `ResultChanged`.
- **Comprobado** con un test desechable en una copia temporal, con el puerto real de encargos: S de 160 m ya construido, B anclado a S y A cruzándolo antes. Fueron 192 casos: 4 relieves ondulados, S recto o sesgado, corte a entre 3 y 45 m.

| Distancia del corte al ancla | Casos | B se aplica | B se rechaza |
|---|---|---|---|
| 12 a 45 m | 120 | 103 | 17, solo por el coste |
| 3 a 8 m | 72 | 0 | 72, porque B pasa a no construible |

- **Ejemplo** (S sesgado, ondulación de 0,2 m, corte a 45 m): el coste pasa de 365 587 200 a 365 594 400 ms, 7 segundos en unas 100 horas.
- **Límite de la prueba**: S se colocó construido sin allanar el terreno. En una partida la obra lo allana y la frecuencia puede ser otra.
- **Por qué no lo ven los tests**: usan suelo plano y `AcceptingOrders`, que da un coste de obra fijo. CA-H119-1 queda probado solo en llano.
- **No es un fallo de `AnchoredRoad`**: elige bien la parte. El rechazo es seguro: el estado no cambia y el plano vuelve al jugador.
- **Arreglo de fondo**: la 115. Su vista previa evaluará B con A ya aplicado, y las dos huellas saldrán del mismo tramo partido. Una tolerancia en la huella iría contra ADR-0003 D7.
- **Qué hacer en la rama**:
  1. Test en terreno ondulado y con el puerto real: con S ya partido, la huella de B leída de la publicación es igual a la del estado, y B se aplica. Es lo que necesita la 115; CA-H119-3 hoy solo lo prueba en llano.
  2. Escribir el límite en la ficha 119, junto a CA-H119-1.
  3. Añadir a CA-H115-8 «también en terreno ondulado y con el coste real de la obra».

### m1 (menor, 116): la 115 no dice que tenga que esperar a la captura de CA-H116-4
`production/stories/herramientas-de-trazado/historia-115-la-vista-previa-cuenta-los-caminos-en-cola.md`, «Dependencias».
La 116 pide la captura antes de integrar la 115, que quita la forma de provocar el rechazo, pero la 115 no la nombra. Quien haga la 115 puede integrarla y dejar la captura sin escenario.
**Qué hacer**: añadir a «Dependencias» de la 115 la captura de CA-H116-4 como condición para integrarla.

### m2 (menor, 116): otra captura pendiente pide todavía el texto viejo
`production/stories/herramientas-de-trazado/historia-018b-2b-2-en-cola-y-rechazo-en-el-panel.md:69`.
Esa ficha sigue `Implementada`, con su captura pendiente, y manda comprobar «Rechazado: el terreno cambió desde que confirmaste». Quien la siga dará por malo el texto correcto.
**Qué hacer**: poner ahí los textos nuevos. Es la misma escena, así que una captura sirve para las dos historias.

Las fichas 115 y 018b-2b-2 no están en el diff de la rama: la sesión de arreglo tiene que reclamarlas, o editarlas la principal.

## Captura de CA-H116-4: no es un hallazgo, es un pendiente
- **Por qué no bloquea**: `sesiones.md` (revisión antes de integrar, punto 3) deja las capturas del usuario como pendiente. La ficha ya lo declara y dice qué mirar.
- **Qué indica el código**: `ToolPanel.tscn:57` parte el texto por palabras, así que la etiqueta ya no ensancha el panel y el texto crece hacia abajo. El panel está centrado en vertical y crece hacia los dos lados. Es lectura del código, no una comprobación en pantalla.
- **Qué hay que hacer**: la 116 sigue `Implementada` y no se cierra en lote. La principal toma la captura con el MCP antes de integrar la 115, en inglés y en español, con el flujo F3 de `tests/visual/flujos-mcp.md`: en pausa, dos caminos que se cruzan, y reanudar.
- **Qué mirar**: que el texto se vea entero, que no quede en una columna demasiado estrecha y que los botones no se salgan de la pantalla. La acepta el usuario.

## Revisado y sin defecto
- **Una sola resolución del ancla**: `AnchorsStand` y `SectionEnds` usan `AnchoredRoad.Of`. El identificador desconocido se comprueba antes de leer el tramo.
- **Determinismo**: aritmética entera, candidatos en orden de identificador y desempate por el menor.
- **Partes muertas**: `RoadNetwork.SectionsNear` no devuelve tramos en estado final. Si la parte que contenía el punto ya no está, se rechaza (probado también a 1 m del corte).
- **`RoundingMm = 5`**: valor técnico justificado en su comentario. Si no alcanzara, el resultado sería un rechazo, no una unión equivocada.
- **Ancla a un camino retirado**: la vista previa puede darlo por construible y el manejador lo rechaza. Ya pasaba antes, y hoy no se llega desde el juego: `src/Presentation` y `src/Game` no envían órdenes de borrar, mover ni desmantelar.
- **Textos**: coinciden con CA-H116-1 y CA-H116-2, y la clave no cambia.
- **Alcance**: `ToolPanel.tscn` no estaba en la lista de la 116, pero hace falta para CA-H116-4 y la ficha lo dice.

## Deuda
`comprobar-deuda.ps1 -Rama`: EXACTA TD-495 y TD-502 (`BuildRoadHandler.cs`), las dos de esfuerzo M. El cambio no toca ni las cuerdas de los arcos ni las pasarelas, así que no cumple sus disparadores. Las CARPETA tampoco obligan.

Queda apuntado, porque no se puede solucionar ahora:
- El rechazo por coste de M1: lo recoge la 115 (CA-H115-8), bloqueada por la 114.
- El soak de 10 días: va con la tanda.
