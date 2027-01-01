# Inventario de lo que falta para el MVP (2026-12-27)

Sesión `r1002-inventario-mvp`, contra `main` en `a1417ae1c`. Solo lectura de fichas, registros y reclamos: no se ha compilado, ejecutado ni jugado nada, ni leído el código. «Hecho» es lo que dicen las fichas. En curso y fuera de la cola: herramientas **088d** (`r998`) y **052a** (`r1001`).

## Resumen
- `plan-cierre-mvp-2026-12-25.md` está superado: sus 87 `Implementada` están cerradas. Queda 1 (herramientas 088d4).
- Falta, por orden de peso: **la orilla verde a la vista**, **la presa jugable**, **la pasarela** (cadena larga) y los remates de caminos.
- Muchas fichas «Bloqueada» ya no lo están (tabla al final).

## Por punto de la meta
### 1. Zanja desde el río y llega el agua
- **Funciona:** excavar y rellenar en el valle (088c), zanja sobre la línea (098), ancho por trazo (100b), cancelar (088e, 088e2), cola visible (117), río y lámina de agua.
- **Falta:** hidrología **046b** (`Lista`; tirones con agua honda, TD-490), **051** (`Lista`; agua fuera del cauce al empezar: medir antes, CA-051-6), herramientas **092** (tras 088d; mensaje del clic ignorado).
- **Sin ficha:** J4, zanja lejos del río con agua (`hallazgos-abiertos.md`, sin reproducir).

### 2. La vegetación reverdece en la orilla
- **Funciona en la simulación:** humedad por cercanía al agua (040), capas y paso diario de la hierba (027, 028), en la partida (029), verdor publicado y su aspecto en datos (030, 030b). Todas `Hecha`.
- **No se ve todavía.** Faltan **031** → **032** → **032b** (dependencias de la 031 cumplidas), **021b** (la hierba empieza en su sitio; la 029 ya está), **038** (tras 021b) y **039** (tras 032b y 038).
- **Fuera de esta cola:** la cadena de humedad del suelo (hidrología 033-039, vegetación 021 y 041), aplazada por decisión del 2026-12-25; el resto de especies, «solo hierba».

### 3. Presa: se acumula, se infiltra y aguanta el verano
- **Funciona en la simulación:** muro libre y muro oblicuo (terraformación 027, 050 a 050c); muro construido publicado (088d4, sin dibujo).
- **Falta:** 088d (en curso) → **088d2** → **088d3** → **088d4b**. La infiltración se representa con la cercanía al agua; la comprueba **038** (criterios de presa y de verano seco), con umbrales `[PREGUNTA]` en la ficha.
- **Sin comprobar:** que el embalse se forme en el juego con un tamaño real. Recomendado: prueba con el MCP tras la 088d3, junto con la medida de la 046b.

### 4. Caminos creíbles y versátiles
- **Funciona:** trazar con curvas, cruces y T, imán, anuncio, deshacer, confirmar en pausa y con cola, camino pintado (023c), editar y borrar (141), botones sin efecto apagados (152).
- **Falta, aspecto:** 052a (en curso) → **052b** → render **023d** (uniones con plataforma y esquinas redondeadas; hallazgo serio H2).
- **Falta, coste y fallos:** **056** → **076** (el fantasma pasa del presupuesto), **112** (las horas de acopios frenan la confirmación), **115** (J2, dos planos en cola que se cruzan), **083** (unir donde empieza una curva), **120** (contar archivos).
- **Versátil:** modo curva: geometría **025** → **051** → **048**, **051b**, **051c** → **048b**. `[PREGUNTA: aplicada la recomendada: entra en el MVP]`
- **Opcional, no está en la cola:** 090 (partir el evaluador), 075 (reutilizar trazo), 109 (arnés visual), render 042 (cursor sobre el agua), 020b (medida de GPU en reposo).
- **Por revisar antes de lanzar:** caminos **034** (rampas en curva cerrada) esperaba a la rama de la 079b, ya integrada; el plan del 24 dice que la 079b la absorbe. Comprobar y cerrarla o dejarla `Lista`. 068c, 153 y 080 son borradores.

### 5. Pasarela
- **Funciona:** nada jugable. El botón se ve; ver `pasarela-clics-2026-12-27.md`.
- **Falta (mínimo para verla):** **029d-1** → **029d-2**; **029c-1** → **029c-2** → **029c-3**; **010d-1** → montaje **031a**; **029g**; **110** → **111**; **037** → **038** (caminos).
- **No hace falta para verla** (rutas de colonos o pasarelas largas): caminos 018, 029a, 029b, 029e, 029f, montaje 031b, 010d-2.
- **Para el usuario:** la épica `pasarelas.md` dice «Aplazada (tras el primer hito visible)» y su regla pide cerrar antes la de caminos, pero la meta incluye la pasarela. Conciliar antes de lanzar la 029d-1.

## Sin historia
J4; la medida del embalse real en juego (cubierta solo en parte por CA-HID046-8). No he encontrado otro punto de la meta sin ficha. Acequias, suavizado del terreno y terraformación restante no están en la meta.

## Pendiente del usuario (no son lanzamientos)
`guion-pruebas-manuales-2026-12-27.md` (dos ratos, unos 35 min) y la captura de la 088d4, que solo se podrá ver tras la 088d4b.

## Cola de lanzamientos
✅ = se puede lanzar ya (sin dependencias abiertas ni archivos de 088d o 052a). Máximo dos compilando: hoy las ocupan 088d y 052a. Cada pareja no comparte archivos de producción. **Recontar tests al reclamar:** 052a tiene `tests/Simulation.Tests/Roads/*` y 088d `tests/Simulation.Tests/World/Terraforming/*`.

| Orden | Sesión A | Sesión B | Condición |
|---|---|---|---|
| 1 | ✅ vegetación 021b | ✅ vegetación 031 | — |
| 2 | ✅ hidrología 046b (Godot con ventana) | vegetación 032 | B tras 031 |
| 3 | vegetación 038 (solo tests) | vegetación 032b (revisa `godot-shaders-specialist`) | tras 021b / 032 |
| 4 | herramientas 056 | herramientas 052b | tras 052a integrada |
| 5 | herramientas 088d2 | herramientas 112 | A tras 088d; B tras 056 (mismo módulo y tests) |
| 6 | herramientas 076 | render 023d | tras 056 / 052b |
| 7 | herramientas 088d3 | ✅ geometría 025 | A tras 088d2 |
| 8 | herramientas 088d4b | herramientas 051 | tras 088d3 / 025 |
| 9 | caminos 029d-1 | caminos 029c-1 | tras 052a y conciliar la épica |
| 10 | caminos 029d-2 | caminos 029c-2 | tras 029d-1 / 029c-1 y 052b |
| 11 | herramientas 115 | herramientas 048 | A tras 029d-2 (`CaptureReaders.cs`); B tras 051 y 088d4b (`ValleyView.cs`) |
| 12 | caminos 029c-3 | herramientas 110 | tras 029c-2 / 029d-1 |
| 13 | caminos 010d-1 | caminos 037 | tras 029d-2 y 029c-3 / 029c-2 y 029d-1 |
| 14 | montaje 031a | caminos 029g | tras 010d-1 |
| 15 | herramientas 111 | caminos 038 | tras 110 y 031a / 037 y 031a |
| 16 | herramientas 051b | herramientas 051c | tras 051; B además tras 111 (`RoadToolInput.cs`) |
| 17 | herramientas 083 | herramientas 048b | A tras 056; B tras 048 |
| 18 | herramientas 092 | herramientas 120 | A tras 088d; B tras 010d-1 (`BuildRoadHandler.cs`) |
| 19 | hidrología 051 (si la medida la pide) | vegetación 039 | B tras 032b y 038, máquina en reposo |

- Se pueden adelantar si queda un hueco (✅): hidrología 051 (la medida) y herramientas 109.
- En serie: `ValleyView.cs` (032b, 088d4b, 048, 038 caminos); `terrain_view.jsonc` (031, 032b, 037); `BuildRoadHandler.cs` (029c-3, 010d-1, 120); `GameSession.cs` (021b, render 042).

## Fichas «Bloqueada» (o en espera) con las dependencias ya cumplidas
| Ficha | Esperaba | Acción |
|---|---|---|
| vegetación 021b, 031 | 029; 030 y 030b | pasar a `Lista` |
| herramientas 056 | 074 y 079b | `Lista` |
| herramientas 083 | r863 (079) | `Lista`; el primer paso es la medida |
| herramientas 112 | rama `r691` (ya no existe) | `Lista` |
| herramientas 115 | 114, 119, render 023c | recontar y `Lista` |
| herramientas 120 | 114 | contar archivos |
| herramientas 075, 090 | 079, 079b, 079b-5 | `Lista` (fuera de la cola) |
| caminos 034 | rama `r691` | comprobar si la 079b la absorbió |
| render 020b | 020a | `Lista`; medida en reposo |

`[PREGUNTA]` herramientas 037 sigue bloqueada porque hoy el defecto no se puede dar: recomendado dejarla fuera del MVP.
