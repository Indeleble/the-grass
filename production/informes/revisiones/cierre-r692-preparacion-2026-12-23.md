# Preparación del cierre en lote (r692, 2026-12-23)

Solo lectura. Fuentes: `contar-historias.ps1` (51 `Implementada` sin cerrar: 39 caminos, 10 render, 1 necesidades, 1 publicación, 1 rejilla; tope 20 superado), `comprobar-historia.ps1` (fichas de caminos y render completas, 0 problemas), `cerrar-lote.ps1` sin `-Cerrar` (todas «NOT ASSESSED»: `src`, `tests` o `data` cambiaron desde la batería `2026-12-19-bateria-b`), `comprobar-deuda.ps1 -Vencidas` (60 deudas abiertas con archivos tocados), `hallazgos-abiertos.md` y `decisiones-2026-12-23-capturas.md`.
**Límite:** he clasificado por la línea `Estado`, «Qué debe mirar» y el registro de hallazgos, no por una lectura completa de cada ficha. Lo que va en A debe confirmarlo `cerrar-lote.ps1` tras la batería. Fuera de caminos y render solo he mirado la línea de estado.
**Antes de cerrar nada:** pasar la batería completa (la última es del 2026-12-19 y el código ha cambiado) con `tools/registrar-bateria.ps1`, y luego `cerrar-lote.ps1 -Epica <épica>` por épica.

## (A) Se pueden cerrar ya (falta batería + `cerrar-lote.ps1 -Cerrar`)
Épica `herramientas-de-trazado` (sin captura ni medida pendiente en la línea de estado):
017b, 018b-2a, 018b-2b-1, 027b, 038, 039, 040, 042, 043, 044, 050, 058, 059, 061, 062, 063, 064, 065a, 066, 069, 070, 072, 073, 077.
- **065b**: su captura (CA-H065b-2) ya la revisó el usuario el 2026-12-21 (`caminosmal5.png`). Cerrable.
- **081a, 081b, 045, 082**: el usuario dijo «todo bien» el 2026-12-23 (`decisiones-2026-12-23-capturas.md`), pero ese informe dice que el cierre exige **listarlas y un sí explícito**. Falta ese sí; 081a y 081b aún llevan «captura pendiente» en su estado, que hay que reescribir como revisada.
- **046** (solo la parte 046a): cerrable; la 046b va en C.
Otras épicas, por la línea de estado: `render` 023b-0, 023b-1, 037-3; `publicacion-a-la-vista` 018; `rejilla-del-terreno` 013 (todas «Implementada» sin pendiente anotado; confirmar con el script).
**Dudosa:** `necesidades` 002 dice «sin cerrar; sin soak: no existe SimCli» (desviación antigua). Decidir con el usuario si se cierra con esa desviación o se pasa un soak.

## (B) Esperan captura o medida del usuario
| Historia | Qué mirar, en lenguaje llano | Cómo llegar en el juego |
|---|---|---|
| 017a selector | Barra de herramientas abajo al centro sin tapar el reloj; la herramienta elegida queda «pulsada»; el aviso «Plano pendiente» lleva icono y texto; los clics fuera de los botones llegan al valle | Abrir el valle; pulsar cada herramienta; hacer clic en el suelo |
| 018a-1 trazar | La franja del camino se apoya en la ladera (ni la atraviesa ni flota); ancho de camino de tierra; clics en la barra no ponen puntos; doble clic o Intro terminan el trazo | Herramienta de camino; dibujar sobre una ladera |
| 018a-2 validez | Plano azul liso (bien), rojo con aspas (mal), ámbar con rayas (ajustado), gris con puntos (calculando), con su texto encima | Dibujar planos buenos y malos (muy juntos, muy empinado) |
| 018b-1b sesión | El plano sale con el tiempo en marcha (en pausa se quedaba en «Calculando…», TD-359). Recompilar antes | Con el reloj corriendo, dibujar un plano |
| 018b-2b-2 cola y rechazo | El panel dice «en cola» tras confirmar y da el motivo del rechazo en texto legible | Confirmar un plano; luego uno inválido |
| 067 nada desaparece | Ningún tramo del plano se esfuma del dibujo (CA-H067-6) | Dibujar planos con cruces y bucles |
| 078 | Pendiente `a + 1°` (CA-H078-5, ver «Desviaciones» de la ficha) | Decisión o medida; mirar la ficha |
| 046b fantasma | Medida CA-H046b-3: coste del fantasma en el valle (sale con exceso de coste anotado, decisión 2026-12-22) | Mover el cursor largo rato con el camino fantasma |
| 026 agua | Lámina y movimiento del agua; medida CA-H026-6 | Ver el río con la partida en marcha (ver C: no aceptada) |
| 028b-2 colores | Colores por tipo de suelo en el valle (revisión visual) | Abrir el valle y recorrer laderas y ribera |
| 036 | CA-H036-3 y medida de `UploadFrame` con el valle en marcha | Valle en marcha, mover la cámara |
| 031, 035, 037-1, 037-2 | Remedir el coste por fotograma **en reposo** (se midió con la máquina cargada; 031 p99 2,9–3,6 ms); 037-2 además sin captura de mips | Con ninguna otra sesión compilando, abrir el valle y medir con la sonda; mover la cámara |

## (C) Con hallazgo o deuda abierta
| Historia | Qué impide cerrarla |
|---|---|
| 026 agua | El usuario **no aceptó** la lámina: sobresale del mapa en los bordes (hallazgo medio, `decisiones-2026-12-23-capturas.md` n.º 1, sin historia aún). Crecida de primavera por medir |
| 018a-1 | M1 medio abierto: Enter no termina el trazo si un botón tiene el foco. Lo arregla la 055 (`Lista`); la 018a-1 no pasa a `Hecha` hasta integrarla |
| 018b-2a, 018b-2b-2 | H14 (medio, CA-H018b-7): con el diálogo de descartar abierto el teclado sigue actuando; hoy latente. Comprobar si la historia lo cubre antes de cerrar |
| 046b | Exceso de coste del fantasma: lo arregla la 076 (`Borrador`, bloqueada por 079 y 056). Aceptado como pendiente por el usuario el 2026-12-22 |
| 071 | CA-H071-2 trasladado a una 071b «propuesta» que no existe como ficha |
| 078 y 077 | Anillo no construible (`min_ring` con curvas, hallazgo medio de las capturas del 23-12): lo resuelve la 079 (`Lista`, espera a la 079b). Hay que añadir el caso a sus criterios |
| Render 023b-1 y relacionadas | 023b (campo de caminos) mantiene «serio abierto» en el registro (hallazgos 3-4, 023b Bloqueada) y 023c tiene medios abiertos (5 y 12): no se construye encima, pero no impide cerrar 023b-0/023b-1 si sus fichas están completas. Confirmar |
| 013 rejilla | Sin hallazgo detectado en lo que he mirado; TD-457/461/463/464 (carpeta `World/Terraforming`, Media S) siguen abiertas y son de CARPETA: no obligan |

**Deuda (`-Vencidas`):** 60 deudas abiertas con archivos tocados después de anotarse. Son aviso, no bloqueo. Las de **Alta**: TD-245 (`CompoundJunction.cs`, M) y TD-314 (carpeta `Settlers/Lifecycle`, M); ninguna es de las 51. Las de caminos con disparador posiblemente cumplido: TD-467 (`RoadPlanTopology.cs`, M), TD-472 (tests, M), TD-481 (`TerrainFollowingProfile.cs`, S, tocado por la 072), TD-495/502 (`BuildRoadHandler.cs`, M), TD-497/500 (carpeta `Roads`). **Sin analizar una a una**: la principal debe decidir cuáles pasan a historia antes de cerrar la épica de caminos (regla «Deuda técnica: nada se escapa», punto 4).

## Propuesta de orden
1. Batería completa + registro. 2. Lote A de caminos con la lista nominal que el usuario confirme. 3. Capturas B agrupadas en tres sesiones: caminos (017a, 018a-1, 018a-2, 018b-1b, 018b-2b-2, 067), render (026, 028b-2, 036) y medidas en reposo (031, 035, 037-1, 037-2, 046b-3). 4. Historias para los hallazgos de C sin destino (agua fuera del mapa, caso del anillo en la 079, 071b).
