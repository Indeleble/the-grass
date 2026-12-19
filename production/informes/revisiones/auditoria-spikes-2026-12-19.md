# Auditoría de prototipos y spikes: del veredicto a la historia (2026-12-19)

Sesión `r417-auditoria-spikes`, solo lectura. Fuentes: `prototypes/indice.md`, `prototypes/catalogo.md`, los README e INFORME de `prototypes/`, las fichas de `docs/30-investigacion/spike-*.md` (por secciones: conclusión, preguntas), los 29 ADR (todos `aprobado`), las especificaciones y `production/epics` y `production/stories` (Grep por nombre del spike, palabras clave y parámetros). Clave: **A** todo vinculado hasta historia · **B** en ADR o especificación, sin historia · **C** sin vínculo · **D** descartado con motivo · **N/A** dato de medida ya aplicado.

## 1. Resumen por prototipo
| Prototipo / spike | Veredicto | ADR | Vinculación | Huecos |
|---|---|---|---|---|
| `alineacion-trazado` | PROCEED definitivo; A1–A4 y prueba del usuario 2026-11-29 («tiempo, comprensión sin texto y ruido OK») | 0016 D10 | **B**: especificación sí (reglas 10–11), ninguna historia de guías ni imán | 2 (H1, H8) |
| `geometria-uniones` | PROCEED con C, definitivo; K8 «aprueba el aspecto de las uniones» (2026-11-29); U1, U2 | 0016 D4, 0017 D7 | Simulación **A** (geometría 010–012 y 019, `data/logistics/roads/junctions.jsonc`); dibujo **B** | 3 (H2, H3, H11) |
| `duracion-del-dia` | PROCEED (debrief: «Proceed») 2026-11-24; día cambiado a 600 s el 2026-11-30 | 0002 | A (bucle-y-hash 002, 003, 007) | 0 |
| `guarda-pausa-auto` | PROCEED 2026-11-25 | — | A (bucle-y-hash 018; `auto_pause_cooldown_days`) | 0 |
| `vida-de-un-colono` | Índice: «decidido por el usuario: opción C, 600 s, adaptativo»; **el INFORME sigue diciendo «PENDIENTE DEL USUARIO»** | 0002, 0010 | A en el bucle (bucle-y-hash 021, 022); lo de colonos, sin épica (post-MVP, D129) | 1 (H9) |
| `spike-terreno-agua-caminos` (S1) | PARCIAL | 0008, 0009, 0017, 0018 | A/D: sus 7 `[PREGUNTA]` las cerraron S2–S5 y ADR-0001/0017 | 0 |
| Agua: `metodo-unico`, `gpu-multirresolucion`, `render-paso-local`, `optimizacion-tormenta`, `cfl-local-acequias`, `fotogramas-optimizacion` (S2–S5, spike 9) | PARCIAL / CONCLUYENTE | 0001 (y notas) | A (hidrología 004, 009, 029b; render 024, 026). `pack`/`shm`/`tb2`/`tb4`: **D** (<5 %) | 0 |
| `agua-subrejilla-embalses`, `agua-refinado-local` | PARCIAL / — | 0008 l. 109 | **D**: «ADR-0001 los descartó (P1, celda única de 2 m)» | 0 |
| `estabilidad-agua` (S-7f), `remedio-agua` (S-7g) | PARCIAL; remedio adoptado por el usuario (nota ADR-0001 2026-12-04, θ = 0,9; D12 2026-12-12: 0,7) | 0001, 0020 | A (`data/water/core/core.jsonc`, TR-agua-024; hidrología) | 0 (pregunta en §3) |
| Canales: `esquina-canales` (S-7), `coste-canales` (S-7b), `acequias-libres` (S-7c), `nucleo-canales` (S-7d), `compuerta` (S-7e) | PARCIAL / SUFICIENTE / CONCLUYENTE | 0020 D1–D6 (TR-ohid-003) | **B**: «Fuera de esta épica: canales de cara, conductos y compuertas» (`hidrologia.md:9`) y no hay épica de obras hidráulicas | 1 (H5) |
| `humedad-acuifero`, `-b` (SP-7, 7b) | PARCIAL | 0013, 0001, 0002 | A (hidrología 039a–039c) | 0 |
| `bucle-entidades` (SP-2, SP-3) | CONCLUYENTE | 0002, 0006, 0015, 0023 | A | 0 |
| `formato-datos` (SP-5) | CONCLUYENTE | 0007 | A (registro de contenido) | 0 |
| `numeros-deterministas` (SP-4) | CONCLUYENTE | 0004 | A (números exactos, épica hecha) | 0 |
| `generacion`, `generacion-b` (SP-1, 1b) | PARCIAL / CONCLUYENTE | 0009 D2 (b-corto), D5 (D0), N5 | A (generación 007 y siguientes) | 0 |
| `guardado` (SP-9) | «cabe con holgura» | 0012, 0025 | A (guardado-y-carga) | 0 |
| `mods` (SP-10) | CONCLUYENTE (memoria: SUFICIENTE) | 0021 (D11 runtime; rechazo de `.gd`/`.cs` en `.pck`) | A en la Base (cadena «Mods en el MVP», `indice.md:73-74`) | 0 |
| `rutas`, `-b`, `-c`, `-d` (SP-6…6d) | parcial / cumple | 0014, 0015, 0028 | Primitivas **A** (geometría 016, caminos 019); rutas a escala **B**: sin épica | 1 (H7) |
| `render` (SP-8) | parcial | 0017, 0018, 0019, 0001 | Terreno **A**; instancias y luz **B** (sin épica) | 1 (H6) |
| `traduccion-motor`, `icu-messageformat` | CONCLUYENTE | 0027 | A (textos traducibles) | 0 |
| `spike-mapa-visto-desde-arriba` | Sin veredicto: herramienta de diagnóstico (informes de `rendimiento/` del 2026-12-18/19) | — | N/A; su propuesta va por `decisiones/2026-12-19-formas-naturales-propuesta.md` (relieve aparcado) | 0 |

## 2. Huecos, de más a menos grave
**H1 · serio · la herramienta de caminos se queda en «clic = punto».** Ninguna historia lleva a la pantalla el imán, las guías A1–A4, los modos en planta (curva tangente, tres puntos, libre), el fantasma con las piezas y uniones, el anuncio antes del clic ni «trazar desde lejos». La geometría ya está hecha (geometría 004 curvas, 006 y 021 trazo libre, 009 y 020 punto del eje, 010–012 uniones), pero la épica de herramientas no la usa.
- Origen:
  - `prototypes/alineacion-trazado/INFORME.md:51-58`;
  - `production/informes/decisiones/2026-11-29-revisiones-y-prototipos.md:30-33`;
  - `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md:217, 225-247` (reglas 10–11);
  - `docs/40-decisiones/adr-0016-geometria-compartida.md:144-147` (D10), ADR-0017 D8 (malla del fantasma por pieza y clase);
  - el reparto que lo perdió: `production/epics/geometria-compartida.md:8` («las guías y el imán (épica de Presentación de las herramientas)»), `historia-011-plano-de-una-herramienta.md:38` («historias posteriores de la herramienta de caminos») y `historia-018a-1…md:40` («fantasma con imán», sin destino).
- Los parámetros `distancia_iman_px`, `paso_angulo_grados`, `paso_distancia_guia_m`, `captura_angulo_automatica_grados` y `longitud_visible_guia_m` no están en `data/`.
- Destino: épica `herramientas-de-trazado`, bloque nuevo «Trazar completo», detrás de 018b-2. Unas 8 historias de ≤ 5 archivos:
  1. parámetros del imán y de las guías en `data/` (Datos);
  2. imán en `Presentation`: candidatos, píxeles y topes en metros, ancla (Lógica);
  3. anillo del imán y anuncio (UI);
  4. modelo de guías, prioridad y referencia del ángulo A1 (Lógica);
  5. K bloquear y J campo de texto A2/A4 con las teclas Z, Y, K, J y Mayús (Lógica + UI; CA-52 y CA-58 de cámara);
  6. guías dibujadas cortas A3, con icono y candado (Visual);
  7. modos en planta en la herramienta: curva y trazo libre con su gesto (Lógica + UI);
  8. fantasma con las piezas del plano, uniones incluidas (Visual, ADR-0017 D8).
- Antes de `Lista`: `qa-tester` sobre los criterios (es núcleo de la interacción).

**H2 · serio · las uniones no se dibujan con su forma.** La red no guarda ni publica las piezas de ADR-0016 D4. Render 022 aplicó la recomendada: «el campo se calcula sobre el eje con su ancho (las uniones salen redondeadas, sin la plataforma de ADR-0016 D4); cuando las guarde, solo cambia la entrada del generador». Ninguna historia hace que «las guarde».
- Así, `junction_corner_radius_m` y `max_junction_tangent_m` deciden la huella y la cota en la simulación, pero no lo que se ve.
- Origen: `production/stories/render-del-terreno-y-camara/historia-022-campo-de-distancias-de-los-caminos.md:19-21`; ADR-0017 D7 (`adr-0017-render-del-terreno.md:143-147`: «campo… a partir de las piezas publicadas»).
- Destino: 2 historias:
  - publicar las piezas (vértices `Mm2` compartidos e id estable) con la red publicada, en `herramientas-de-trazado` (siguiente a 013a/013b) o en `caminos` (congelada: lo decide la principal);
  - «campo de distancias desde las piezas», en `render-del-terreno-y-camara` (022b), antes de 023c.

**H3 · medio · el aspecto aprobado (K8) no es criterio.** Las capturas aprobadas tienen «borde irregular y textura de tierra» (`geometria-uniones/README.md:98`; ADR-0017 D7, «pinta la superficie del camino y su borde irregular»). `historia-023b-sombreador-de-caminos.md:29` (CA-H023b-2) solo pide «franja de su ancho con borde».
- Destino: un criterio más en 023b (está bloqueada y sin empezar), citando las capturas `prototypes/geometria-uniones/capturas/*-C-*.png`. Tamaño: nulo.

**H4 · medio · mismo patrón, sin prototipo detrás.** Alzado (regla 12: rasante fija, cota del nodo, cuentagotas), Sendero (14) y Editar caminos (15) no tienen historia de presentación. Solo existen muros 001–006, que son otra cosa.
- Origen: `especificacion.md:255-258, 268-279`.
- Destino: la misma épica, después de H1. Tamaño: 4–6 historias, por contar.

**H5 · medio · canales, conductos y compuertas sin épica.** S-7…S-7e están en ADR-0020 D1–D6 (y TR-ohid-003), pero:
- `hidrologia.md:9` los saca de la épica;
- `hidrologia.md:135-136` deja una condición de solver («periodo × salto máximo ≤ lado») «para la historia de canales (sin escribir)»;
- `indice.md:65` dice que «las compuertas no tienen historia todavía»;
- geometría 014 (acequia libre) está bloqueada.

Destino: crear ahora la épica aplazada `obras-hidraulicas`, con esa condición, `radio_curva_min_acequia_m` y la `[PREGUNTA]` de las soleras (`spike-acequias-libres.md:215`) como entrada. Tamaño: épica más unas 8 historias.

**H6 · medio · instancias y luz sin épica.**
- ADR-0018: bloque de 128 m, decisión R4 del usuario; plantas y montones. Hoy solo están recursos 017 y 018.
- ADR-0019: tonemap lineal (L6 PASS), sombras.
- `indice.md:115` ya lo reconoce para 0019 y 0028.

Destino: épicas aplazadas `render-de-instancias` y `luz-y-entorno`. Tamaño: épica más 5–8 historias cada una.

**H7 · menor · rutas a escala sin épica.** ADR-0014 y ADR-0028 dejan 6 `[PREGUNTA]` con disparador «primera historia de rutas» (`adr-0014…md:537-542`), y esa historia no existe. Es correcto por D129 (MVP sin colonos), pero el destino no está escrito.
- Destino: épica aplazada `rutas-y-transporte-de-colonos`, que cite SP-6…6d y los disparadores.

**H8 · menor · guías en Pasarela y al mover un nodo.** La especificación lo deja como «propuesta sin probar» (`especificacion.md:239`) y nadie lo recoge.
- Destino: una pregunta en la épica `pasarelas` (aplazada) o una fila «D» con su motivo.

**H9 · menor · veredicto desfasado.** `prototypes/vida-de-un-colono/INFORME.md:46-47` dice «PENDIENTE DEL USUARIO», mientras `indice.md:11` y la especificación de tiempo lo dan por decidido.
- Destino: la principal anota la decisión en el INFORME.

**H10 · menor · el índice no lista los spikes.** `prototypes/indice.md` lista 5 de las 38 carpetas. Los 33 spikes solo aparecen en `docs/30-investigacion/README.md`, sin columna de veredicto ni de destino, y `spike-mapa-visto-desde-arriba` no aparece en ninguno. Es la causa de que nadie viera H1.

**H11 · menor · uniones con tramos curvos sin validar.** `geometria-uniones/README.md:122` dice «sin curvas de tramo (solo rectas)»: el aspecto de una unión con un tramo curvo no se ha visto nunca.
- Destino: añadir a CA-H023c-4 la captura de una unión con un tramo curvo.

## 3. Pendiente de preguntar al usuario (condiciones o `[PREGUNTA]` sin cerrar)
1. **SP-8, capturas sin revisar** (`spike-render.md:213-222`): T3 costuras (P17, que tiene TR-render-001 en `parcial`), I7, I8, L3, L5 y L6.
2. **ADR-0001, tormentas repartidas en 1 y 3 h con el remedio** (`adr-0001…md:334`): ¿pasan también a la referencia de 0,5 m?
3. **Equipo de referencia** (ADR-0002 P9): sigue abierto en SP-2, SP-6…6d, SP-7b, SP-9 y SP-10. Todas las cifras son de una sola máquina.
4. **Guías**, lo que el prototipo dejó abierto y la especificación no recoge:
   - Y y Z por letra o por posición en QWERTZ (`alineacion-trazado/INFORME.md:46`);
   - la intersección de dos guías (paralela ∩ ángulo), que no se probó (`:34`).
5. **Acequia con tramos de pendiente distinta**: ¿un trazo o varios? (`spike-acequias-libres.md:215`). Entra en H5.
6. **SP-9** (`spike-agua-fotogramas-optimizacion.md:196-198`): presupuesto de agua por fotograma durante el reparto, y tolerancia de la equivalencia entre G y la gemela con obstáculos. Comprobar si ADR-0001 ya los cierra; no lo he podido confirmar.
7. **SP-9, guardado**: presupuestos de TR-guardado-004, exportación compacta de plantas y ruido de la humedad (`spike-guardado.md:186-188`). Sin destino escrito.
8. **SP-1, hallazgo 7** (caudal de primavera que desborda el cauce de 3 m): «para hidrología» (`spike-generacion-b.md:217`). No encontré dónde se cerró.

Las `[PREGUNTA]` de las fichas de mods, rutas, generación y estabilidad tienen su respuesta en el ADR (0021 D11, 0014 con disparadores, 0009 D2/D5/N5, TR-agua-024 y TR-ohid-003). Las fichas no se actualizan y siguen marcándolas como abiertas.

## 4. Propuesta de proceso para que no se repita
**Regla (la escribe la principal en `.claude/rules/` y en las skills `/prototype` y `/spike`):**
1. Todo prototipo o spike termina con una sección `## Destino`. Es una tabla con una fila por decisión, condición, parámetro propuesto o `[PREGUNTA]`, con estas columnas: `| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado A/B/D/N-A |`. La columna B solo vale con «épica aplazada: <archivo>»; la D lleva su motivo.
2. Un veredicto PROCEED, CONCLUYENTE, SUFICIENTE o PARCIAL adoptado no está **cerrado** hasta que ninguna fila quede vacía. `prototypes/indice.md` pasa a listar **todas** las carpetas (también los spikes), con las columnas `Veredicto · Decidido por el usuario (fecha) · Destino completo (sí/no)`.
3. `/create-epics` y `/create-stories` leen el Destino de los spikes que cita cada ADR de la épica. Un «Fuera de esta épica: X (épica Y)» exige que Y exista, con una fila de pendiente que cite el spike. Un «historias posteriores…» en «Fuera de alcance» exige el enlace a una historia o a una fila del bloque pendiente de la épica.
4. `/story-done` de la última historia que cierra una fila marca la fila como A.

**Script `tools/comprobar-spikes.ps1` (sin modelo; lo llaman `integrar.ps1` cuando la rama toca `prototypes/`, `docs/30-investigacion/` o `production/epics/`, y `cerrar-lote.ps1`).** Lee:
- `prototypes/*/` (salvo `base/`): `README.md` o `INFORME.md`;
- `docs/30-investigacion/spike-*.md`;
- `prototypes/indice.md`;
- `docs/40-decisiones/adr-*.md` (cabecera `estado:`);
- `production/epics/*.md`;
- `production/stories/**/*.md`;
- `data/**/*.jsonc`;
- `docs/20-arquitectura/glosario-de-identificadores.md`.

Falla (código ≠ 0) si:
1. Una carpeta de `prototypes/` no tiene fila en `prototypes/indice.md`, o una fila apunta a una carpeta que no existe.
2. El veredicto del INFORME o README no coincide con el de su fila del índice (la palabra clave: PROCEED, PIVOT, KILL, PARCIAL, CONCLUYENTE, SUFICIENTE o PENDIENTE). Así habría salido H9.
3. Un veredicto distinto de KILL o PENDIENTE no tiene `## Destino`, o tiene una fila con una celda vacía, o una fila B sin «épica aplazada: <archivo>» que exista, o una fila D sin motivo.
4. Una ruta de la tabla Destino (ADR, especificación, épica o historia) no existe, o el ADR no está `aprobado`.
5. Una historia o épica cita `prototypes/<x>` o `spike-<x>` y no existe ni la carpeta ni la ficha.
6. Una épica dice «Fuera de esta épica: … (épica <nombre>)» y `<nombre>` no coincide con ningún archivo de `production/epics/`. Así habría salido el origen de H1 (`geometria-compartida.md:8`).

Avisa, sin fallar, si:
- un parámetro en `snake_case` con comillas invertidas de las secciones «Límites propuestos», «Parámetros» o «Cambios propuestos» de un spike con Destino no está en `data/` con su nombre inglés del glosario, ni marcado N/A o D (habría señalado `distancia_iman_px` y los cuatro parámetros de las guías);
- una historia tiene «historias posteriores» o «historia posterior» en «Fuera de alcance» sin un enlace `historia-*.md`;
- una ficha de spike tiene un `[PREGUNTA]` sin `aplicada` que no está repetido en la tabla Destino.
