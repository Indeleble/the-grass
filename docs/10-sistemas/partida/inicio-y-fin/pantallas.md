---
titulo: Pantallas de creación y de final de partida
sistema: partida/inicio-y-fin
estado: aprobado
fecha: 2026-11-30
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/10-sistemas/partida/inicio-y-fin/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md, docs/10-sistemas/interfaz/camara-y-controles/especificacion.md, docs/10-sistemas/interfaz/avisos/especificacion.md, docs/10-sistemas/partida/opciones-y-mods/especificacion.md, docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md, docs/10-sistemas/partida/guardado/especificacion.md]
---

# Pantallas de creación y de final de partida

## Resumen
Define lo que el jugador ve y elige en las dos pantallas de `partida/inicio-y-fin`: la **pantalla de creación** (semilla propuesta, tamaño fijo, «Crear», progreso y error de la creación, confirmación si hay otra partida) y la **pantalla de final** (resumen de la extinción y las tres opciones: seguir observando, nueva partida, salir al menú). Es un documento aparte dentro de `inicio-y-fin` (decisión del usuario, 2026-11-30), no un subsistema nuevo: **las reglas son de `especificacion.md`** (semilla, parámetros de creación, condiciones de final, contenido del resumen). Aquí solo se fija qué se ve, qué se elige y en qué orden. Sin puntuación, sin juicio, sin predicciones.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP` · Depende de: `partida/inicio-y-fin (reglas), mundo/generacion-del-mapa, partida/tiempo, interfaz/capas-de-informacion (reglas comunes de presentación), interfaz/camara-y-controles, interfaz/avisos (texto_min_px)` · Pilares: `Condiciones, no órdenes; el estado del mundo se ve en el mundo; Una comunidad de generaciones`

## Origen en la descripción
- §5 «Inicio configurable (D11, D19)»: el jugador elige semilla y tamaño del mapa; colonos, recursos y dureza son fijos y no se ofrecen.
- §3 «Fracaso (D4)» y §1 «Sin objetivo impuesto»: la extinción es el único final y no se mide ni se puntúa.
- `inicio-y-fin/especificacion.md`, reglas 1 a 3, 10 a 12 y caso 13, y «Requisitos de interfaz» (pide estas dos pantallas y la confirmación).

## Visión general
Dos pantallas cortas, sin adorno de gestión:
- **Creación:** un formulario de un solo campo. El jugador mira la semilla propuesta, la cambia o la acepta, y pulsa «Crear». Nada más (D19): ni colonos, ni recursos, ni dureza, ni mods, ni vista previa del valle.
- **Final:** un panel sobre el valle, no una pantalla que lo tape. Cuenta qué pasó (fecha, días, población, último colono) sin valorarlo, y ofrece tres salidas. El valle sigue ahí, mostrando lo que se hizo.

Ninguna de las dos calcula nada de la simulación: leen estados que ya existen y envían un comando («crear partida», «seguir observando», «salir»). Son solo presentación (`src/Game`).

## Fantasía del jugador
Entrar en una partida nueva se parece a abrir un mapa en blanco: una palabra, un clic y un valle que aún no conoce. Al final, nadie le dice que ha perdido: el valle queda en pausa, con el último árbol plantado, y una nota sobria cuenta cuánto duró y quién fue el último en irse. Puede quedarse a mirar.

## Diseño detallado
### Reglas
**Pantalla de creación**

1. **Contenido, en este orden de lectura y de foco** (Tab recorre en este orden):
   1. **Campo de semilla** (texto, una línea), con la propuesta aleatoria ya escrita y seleccionada al abrir la pantalla.
   2. **«Otra semilla»**: sortea una propuesta nueva y la escribe en el campo.
   3. **«Copiar semilla»**: copia al portapapeles el texto tal cual está escrito (sin normalizar; la normalización es de generación). Confirma con un texto breve junto al botón («Copiada») durante `confirmacion_copiada_s`.
   4. **Tamaño del mapa**: una línea de solo lectura, «4 km» (valor `tamano_mapa_m` formateado según el idioma), con la etiqueta del campo; no es un control (inicio-y-fin, regla 3). **D-A8 (revisión cruzada, 2026-11-30):** el tamaño es fijo (4 km) en el MVP; el rango de 4 a 8 km de la descripción (§5, D1, D19) entra con la versión completa, cuando generación lo saque del MVP (generación, reglas 1 y 10), y la línea pasa entonces a ser un selector (Partes aplazadas).
   5. **«Crear»** (acción principal) y **«Volver»** (al menú; si se llegó desde el panel de final, al panel con el foco en «Seguir observando»). Los mods activos no se eligen aquí: se gestionan en el menú principal (`partida/opciones-y-mods`, regla 16); la creación usa los que estén activos.
   El orden de foco inicial es el campo de semilla. Nada más se ofrece: no hay colonos, recursos, dureza, edades, mods, vista previa del valle ni resumen de parámetros.
2. **Semilla propuesta.** El sorteo se hace en `src/Game` (inicio-y-fin, regla 2) al abrir la pantalla y cada vez que se pulsa «Otra semilla». Formato: `semilla_propuesta_longitud` caracteres tomados de `semilla_propuesta_alfabeto` (letras y cifras sin las ambiguas 0/O y 1/l/I, para que se pueda dictar y copiar a mano). La propuesta es solo texto: el jugador puede borrarla y escribir cualquier otra cosa (palabras, frases, Unicode). (Decisión del usuario, 2026-11-30: propuesta de 8 caracteres alfanuméricos sin ambiguos, no palabras; el formato está en data/ y puede cambiarse.)
3. **«Repetir la propuesta»** (inicio-y-fin, «Requisitos de interfaz») se interpreta como **volver a sortear** («Otra semilla»); no hay historial de propuestas anteriores. (Decisión del usuario, 2026-11-30: «repetirla» = sortear otra; sin historial.)
4. **Longitud máxima.** El campo no admite más de `semilla_max_caracteres` caracteres (el texto no se recorta en silencio: el campo deja de aceptar al llegar al límite y un contador discreto «n / máx» aparece desde `semilla_contador_desde_caracteres` caracteres). (Decisión del usuario, 2026-11-30: 64 caracteres como límite del campo; propuesta a generación: confirmar que no impone otro.)
5. **Semilla vacía o solo espacios** (inicio-y-fin, regla 2 y caso 1). «Crear» **no crea**: repone en el campo una propuesta nueva y deja el foco en el campo para que el jugador la vea; no aparece ningún error alarmista. El botón «Crear» nunca se muestra deshabilitado por este motivo (un botón gris sin explicación se lee peor que reponer la propuesta).
6. **Crear.** «Crear» (clic, Intro con el foco en el campo o en el botón) envía el comando de creación con el texto tal cual y el tamaño fijo. La pantalla pasa a **Creando** (regla 7). Si hay otra partida en curso, antes se muestra la confirmación (regla 9).
7. **Creando** (estado de la partida, inicio-y-fin, estados). La pantalla bloquea sus controles y muestra **una sola línea con la fase actual**, tomada de la secuencia de la regla 4 de inicio-y-fin: «Comprobando los datos», «Generando el valle», «Asentando el agua», «Levantando el campamento», «Reuniendo a los fundadores». Sin porcentaje, sin tiempo restante, sin estimaciones (nada de predicciones) y sin botón de cancelar (la creación es una operación atómica determinista). (Decisión del usuario, 2026-11-30: sin cancelar durante Creando; si la generación tarda demasiado, es un asunto de rendimiento, no de interfaz.)
8. **Resultado de la creación.**
   - **Éxito:** la pantalla se retira y el jugador ve el valle al amanecer del año 1, primavera, día 1, 06:00, en pausa y a 1x (inicio-y-fin, regla 4.6; `hora_inicio_h`). Sin tutorial, sin texto de bienvenida, sin aviso de nada: el mundo y las pilas lo cuentan.
   - **Fallo** (datos inválidos, fallo de generación o de asentamiento; inicio-y-fin, casos 3 y 4): vuelve a la pantalla de creación con **el error visible** en una banda propia sobre «Crear», con la causa legible («Dato inválido: `edad_max_fundador` menor que `edad_min_fundador`»; «No se pudo generar el valle con esta semilla»). La semilla escrita se conserva. No queda partida a medias. El error se queda hasta que el jugador cambie la semilla o pulse «Crear» de nuevo.
9. **Confirmación al crear con otra partida en curso** (inicio-y-fin, caso 13). Diálogo modal con el texto «Empezar una partida nueva descartará la partida actual», botones «Cancelar» (foco por defecto), «Guardar y crear» y «Descartar y crear». Esc o clic derecho = Cancelar. «Guardar y crear» sigue `partida/guardado`, regla 9: guarda como «Guardar»; si abre «Guardar como…», cancelarlo cancela también la creación; se crea solo si el guardado termina bien. El diálogo **no aparece** si la partida está sin cambios (guardado, regla 17): entonces «Crear» crea directamente. Es un solo diálogo: no se suma el de salida de guardado (reglas 18 y 19; cambio admin 2026-12-03).
10. **Teclado y ratón** (el mando queda fuera del MVP; camara-y-controles). En esta pantalla no actúan los atajos globales de la partida (velocidad, capas, trazado): es una pantalla completa con sus teclas propias. En el campo, Intro = «Crear» y Esc = revertir el texto al que tenía al entrar al campo; fuera del campo, Esc = «Volver». Tab y Mayús+Tab recorren los controles; el foco siempre es visible.

**Pantalla de final**

11. **Cuándo aparece.** Cuando la partida pasa a Terminada (inicio-y-fin, regla 10), en el mismo paso en que el tiempo pasa a En pausa, a cualquier velocidad (caso 11), y al cargar una partida Terminada (caso 12). Aparece **sobre el valle**: la cámara no se mueve (queda sobre el campamento o el árbol funerario, según `interfaz/camara-y-controles`) y el panel se ancla a un lado, sin cubrir el centro del encuadre. (Decisión del usuario, 2026-11-30: panel lateral, no pantalla completa; el valle y el árbol se siguen viendo.)
12. **Título y tono.** El título es neutro y descriptivo: «La colonia se ha extinguido». Prohibido «Has perdido», «Fin del juego», estrellas, nota, rango, medallas, comparación con otras partidas o con un «récord» y consejos del tipo «prueba a…» (D4; pilares). Tampoco se muestra la causa de la muerte ni un análisis de qué salió mal: no se define en inicio-y-fin y sería juzgar.
13. **Contenido: exactamente el resumen de la regla 12 de inicio-y-fin**, en este orden y como lista etiquetada de líneas de solo lectura:
    1. **Último colono**: nombre y edad (años enteros) del último colono (en el caso 9, el de menor identificador entre los fallecidos en ese paso). Es la primera línea y la más destacada, la única con tamaño de letra mayor.
    2. **Fecha de la extinción**: «Año N, estación, día D».
    3. **Días de juego vividos**: el contador de días de la fecha (día entero en curso).
    4. **Máxima población alcanzada**.
    5. **Colonos nacidos** y **colonos fallecidos** (dos líneas). (Decisión del usuario, 2026-11-30: «nacidos» cuenta solo los nacidos en el valle (sin los `num_colonos_iniciales` fundadores) y «fallecidos» cuenta a todos, fundadores incluidos, de modo que fundadores + nacidos − fallecidos = 0; propuesta a inicio-y-fin para aclarar la regla 12.)
    6. **Semilla y tamaño** (al pie, con el botón «Copiar semilla» de la regla 1.3): permite repetir el mismo valle.
    Todos los números se formatean según el idioma. No se añade ninguna estadística nueva ni ningún cálculo (regla 12 de inicio-y-fin).
14. **Las tres opciones** (inicio-y-fin, regla 11), como botones del mismo peso visual, en este orden y con este foco inicial: **«Seguir observando»** (foco por defecto, la menos destructiva), «Nueva partida» y «Salir al menú».
    - **Seguir observando:** cierra el panel y **desbloquea los controles de tiempo**; el tiempo **sigue En pausa** hasta que el jugador lo reanude (1 a 5, espacio); la partida sigue Terminada y el resumen no cambia. (Decisión del usuario, 2026-11-30: la opción no reanuda sola el tiempo (regla 11: «el jugador reanuda el tiempo»); propuesta a pruebas de inicio-y-fin: CA-28 dice «el tiempo corre», precisarlo.)
    - **Nueva partida:** abre la pantalla de creación (con propuesta nueva) **sin pedir confirmación todavía**: la partida Terminada sigue existiendo hasta que se pulsa «Crear», y entonces rige la confirmación única de la regla 9 con el texto «Esta partida terminada se descartará» (con «Guardar y crear»; no aparece si está sin cambios). «Volver» devuelve al panel.
    - **Salir al menú:** pide la misma confirmación al pulsarlo, con «Cancelar» (foco), «Guardar y salir» y su botón de descartar, y vuelve al menú. Sin cambios (guardado, regla 17), sale sin preguntar. «Guardar y salir» sale solo si el guardado termina bien (guardado, reglas 9 y 19).
    Así cada descarte del valle que se estaba mirando pide una sola confirmación, justo antes de producirse. (Decisión del usuario, 2026-11-30: confirmación también desde Terminada; propuesta a inicio-y-fin: extender el caso 13; no se pide si la partida está sin cambios: `partida/guardado`, regla 17.)
15. **Mientras se observa** (tras «Seguir observando»). Quedan disponibles la cámara, las capas de información y los controles de tiempo. Con el panel cerrado, Esc abre el menú de pausa, con las ocho entradas de `partida/guardado`, regla 1, también en una partida Terminada: «Guardar» sigue la regla 22 de guardado (no sobrescribe sin querer un guardado anterior al final) y «Salir al menú» usa un solo diálogo, el de la regla 14; «Salir del juego» y cerrar la ventana siguen la regla 18 de guardado (cambio admin 2026-12-03). Un **rótulo fijo y discreto** en una esquina dice «Partida terminada · Año N, estación, día D» (la fecha corre mientras pasa el tiempo) y lleva un botón «Resumen» que reabre el panel; desde el panel se vuelve a elegir. Las herramientas de construcción, trazado, zonas y órdenes quedan **desactivadas y ocultas**: la partida Terminada no puede cambiar su resultado (regla 11 de inicio-y-fin). (Decisión del usuario, 2026-11-30: solo mirar: cámara, capas y tiempo; sin herramientas que modifiquen el mundo; propuesta a inicio-y-fin.)
16. **Con el panel abierto** se comporta como un panel modal (camara-y-controles): solo actúan sus teclas (Tab, Intro para la opción con foco, Esc = «Seguir observando»); espacio y 1 a 5 no reanudan el avance (inicio-y-fin, regla 10.2 y CA-27); un clic fuera no hace nada.
17. **Pulsación accidental.** Para que el jugador que estaba pulsando teclas o clics en el momento de la extinción no active una opción sin querer, los controles del panel ignoran la entrada durante `pantalla_final_gracia_ms` desde que aparece.
18. **Cargar una partida Terminada** muestra el mismo panel, con la misma información y las mismas opciones, en pausa (inicio-y-fin, caso 12; `partida/guardado`, regla 22). Al cargar otra partida desde ella rige la confirmación de guardado, regla 23, si tiene cambios.

**Comunes (accesibilidad y presentación)**

19. Rigen las reglas comunes de `interfaz/capas-de-informacion` (regla 11, no se redefinen): texto de al menos `texto_min_px` (parámetro de `interfaz/avisos`) y contraste WCAG 2.1 AA (4,5:1) sobre fondo propio (el panel de final no depende del valle de debajo); ningún dato se dice solo con color; foco de teclado siempre visible y todo operable con teclado y ratón; todos los textos traducibles, también los que llevan números (y los diálogos con «Guardar y …», cuyos requisitos comparte `partida/guardado`); paleta de «alto contraste» elegida en opciones (`partida/opciones-y-mods`, sin definir aquí). La semilla y los nombres de colonos son datos del jugador y del juego y no se traducen.
20. **Nada que se anticipe.** Ninguna de las dos pantallas muestra lo que podría pasar: ni estimación de la creación, ni «te quedan N días» en la partida, ni ayuda sobre qué hacer. La pantalla de final solo cuenta lo ocurrido.

### Estados y transiciones
Los estados de la partida son de `inicio-y-fin` (Sin partida, Creando, En curso, Terminada); aquí solo se dice qué pantalla se ve en cada uno.

| Estado de la partida | Pantalla | Entra por | Sale por |
|---|---|---|---|
| Sin partida | Menú → **Creación** (editable) | «Nueva partida» del menú; «Nueva partida» del final; fallo de creación | «Crear» (con confirmación si hay otra en curso) |
| Creando | **Creación** bloqueada, con la fase actual | «Crear» válido | Éxito → valle; fallo → Creación con error |
| En curso | Ninguna (el valle) | Éxito de la creación; cargar | Colonia extinta |
| Terminada, panel abierto | **Final** | Colonia extinta; cargar una Terminada | «Seguir observando»; «Nueva partida»; «Salir al menú» |
| Terminada, observando | Valle + rótulo «Partida terminada» | «Seguir observando» | «Resumen» (reabre el panel) |

### Interacción con otros sistemas
- **inicio-y-fin:** dueña de las reglas; estas pantallas son su cara visible y envían sus comandos.
- **generacion-del-mapa:** la semilla se pasa tal cual; la pantalla no valida más que «no vacía».
- **tiempo:** el panel de final bloquea el avance normal; «Seguir observando» devuelve los controles.
- **camara-y-controles:** teclas del campo y del panel modal; cámara quieta con el panel.
- **capas-de-informacion y avisos:** reglas comunes de texto y accesibilidad; la pantalla de final no usa el panel de avisos.
- **guardado:** «Guardar y crear», «Guardar y salir», marca «sin cambios», menú de pausa y carga de Terminada (sus reglas 1, 9, 17 a 19 y 22).
- **opciones-y-mods:** solo enlace: mods activos y paleta.

## Fórmulas
No hay fórmulas propias. El resumen es lectura de estados (inicio-y-fin, regla 12). Único invariante de presentación (decisión del usuario, 2026-11-30: comprobarlo como test): `fundadores + nacidos − fallecidos = 0` en el momento de la extinción, con `nacidos` sin fundadores (regla 13.5).

## Casos límite
1. **Semilla con solo espacios, tabuladores o saltos de línea:** igual que vacía (regla 5). El campo es de una línea: un salto de línea pegado se sustituye por un espacio al pegar.
2. **Semilla de más de `semilla_max_caracteres` pegada:** se admite hasta el límite y el contador lo muestra; no se recorta sin avisar.
3. **Semilla con Unicode, emoji o espacios internos:** se admite tal cual (la normalización es de generación).
4. **Semilla «abc» y « abc »:** dan el mismo valle (generación); la pantalla no lo avisa ni lo corrige.
5. **Doble clic en «Crear»:** la segunda pulsación se ignora (el estado ya es Creando).
6. **Fallo de creación:** vuelve con el error y la semilla conservados (regla 8).
7. **Cerrar la ventana durante Creando:** no queda partida a medias (inicio-y-fin, caso 4); el cierre del juego sigue las reglas generales de salida (no definidas aquí).
8. **Extinción a 50x:** el panel aparece en el paso de la extinción; la entrada de teclado queda ignorada `pantalla_final_gracia_ms` (regla 17).
9. **Todos mueren en el mismo paso:** el panel nombra una sola vez al último colono por el orden determinista del caso 9 de inicio-y-fin.
10. **Muerte del último colono con un hijo pendiente:** el hijo no se crea (caso 8 de inicio-y-fin); el panel cuenta solo los nacidos que existieron.
11. **Nombre del último colono muy largo:** se parte en dos líneas; no se recorta.
12. **Resolución pequeña o escala de texto grande:** el panel de final pasa de lateral a inferior si no cabe, sin tapar el centro; el texto no baja de `texto_min_px`.
13. **Cargar una partida Terminada tras «Seguir observando» y guardar:** el estado «observando» no se guarda; al cargar se ve el panel (regla 18). (Decisión del usuario, 2026-11-30: se confirma con guardado.)
14. **«Nueva partida» desde el final:** abre la creación sin confirmar; «Volver» devuelve al panel con el foco en «Seguir observando». En «Crear» la confirmación (regla 9) dice «Esta partida terminada se descartará»; «Cancelar» deja la creación como estaba. Con «Salir al menú» la confirmación va antes de salir y «Cancelar» vuelve al panel.
15. **Copiar semilla sin acceso al portapapeles:** el botón muestra «No se pudo copiar» y el campo queda seleccionado para copiar a mano.

## Dependencias
| Sistema | Tipo | Qué usa | Qué le da | Estado |
|---|---|---|---|---|
| partida/inicio-y-fin (especificacion.md) | Fuerte | Reglas 1 a 3, 10 a 12, caso 13 y estados | Cara visible y comandos | Aprobada |
| mundo/generacion-del-mapa | Fuerte | Semilla, tamaño, normalización | — | Aprobada |
| partida/tiempo | Fuerte | Pausa al terminar; controles de tiempo | Bloqueo y desbloqueo de controles | Aprobada |
| interfaz/camara-y-controles | Fuerte | Teclas de campo y panel modal; cámara quieta | Contexto de teclas de las pantallas | Aprobada |
| interfaz/capas-de-informacion | Débil | Reglas comunes de texto y accesibilidad | Capas disponibles al observar | Aprobada |
| interfaz/avisos | Débil | `texto_min_px` | — | Aprobada |
| colonos/ciclo-de-vida | Débil | Colonia extinta, nombre y edad del último colono, nacidos y fallecidos | — | Aprobada |
| partida/guardado | Débil | «Guardar y …», marca «sin cambios», menú de pausa | Confirmación al descartar; carga de Terminada | Aprobada |
| partida/opciones-y-mods | Débil | Paleta de alto contraste; mods activos | — | Borrador |

## Parámetros (van a data/)
Son valores de presentación; su dueño es este documento salvo `texto_min_px` (avisos).

| Parámetro | Valor inicial | Rango | Si es alto | Si es bajo | Se usa en |
|---|---|---|---|---|---|
| `semilla_propuesta_longitud` | 8 | 4–32 | Más difícil de dictar | Más colisiones entre propuestas | Regla 2 |
| `semilla_propuesta_alfabeto` | letras y cifras sin 0, O, 1, l, I | ≥ 16 símbolos | — | Menos variedad | Regla 2 |
| `semilla_max_caracteres` | 64 | 16–256 | Semillas más largas | Frases cortadas por el campo | Regla 4 |
| `semilla_contador_desde_caracteres` | 48 | 1–`semilla_max_caracteres` | El contador aparece tarde | El contador estorba | Regla 4 |
| `confirmacion_copiada_s` | 2 | 1–5 | El aviso estorba | No se llega a leer | Regla 1.3 |
| `pantalla_final_gracia_ms` | 500 | 0–2.000 | Opciones tardan en responder | Pulsación accidental | Regla 17 |

Validación: los rangos de arriba; el alfabeto sin duplicados. Todos provisionales hasta probar con el usuario.

## Requisitos visuales y sonoros
- **Creación:** sobre un fondo sobrio (greybox del valle desenfocado o color liso; lo decide el art-director); sin ilustración del valle real, que no existe aún.
- **Final:** panel semitransparente con fondo propio opaco suficiente para el contraste (regla 19), anclado a un lado; el valle, el campamento y el árbol funerario visibles (inicio-y-fin, «Requisitos visuales»).
- **Sonido:** silencio ambiental en el final, sin fanfarria ni música de derrota (decisión del usuario, 2026-11-29). Los clics de botón usan el sonido de interfaz genérico, si lo hay; no se define aquí.
- Verificación: capturas de ambas pantallas (creación, error, creando, final con y sin nombre largo, «observando») a la resolución mínima de soporte (`resolucion_min_soporte_px` = 1280×720, `camara-y-controles`; decisión del usuario, 2026-11-30) y a 1080p, y con paleta de alto contraste.

## Requisitos de interfaz
Este documento es el requisito de interfaz que pide inicio-y-fin. Lo que fija a otros: la asignación por defecto de teclas del contexto «pantallas de partida» (Intro, Esc, Tab; regla 10) en `camara-y-controles`, y la regla de que `interfaz/` no define estas pantallas.

## Referencias cruzadas
- inicio-y-fin: reglas 1 a 3, 4 (secuencia), 10 a 13, casos 1 a 4, 8, 9, 11 a 13, «Requisitos de interfaz» y «Requisitos visuales y sonoros».
- generación: regla 1 (semilla) y caso de semilla vacía.
- tiempo: reglas 7 y 9 (velocidades, pausa por aviso crítico).
- capas-de-información: regla 11 y F4. camara-y-controles: campo de texto exclusivo y panel modal.
- Descripción: §1, §3 (D4), §5 (D11, D19). Pilares: condiciones, no órdenes.

## Pendiente de arquitectura (→ ADR)
- Cómo `Game` observa el estado de la partida (Sin partida / Creando / En curso / Terminada) y las fases de la creación sin referenciar Godot (ya anotado en inicio-y-fin).
- Dónde vive el sorteo de la propuesta en `Game` y su prueba con una fuente de azar inyectable.
- Cómo se pasan a `Game` los datos del resumen (último colono, nacidos, fallecidos, población máxima).

## Partes aplazadas (fuera del MVP)
- Selector de tamaño de 4 a 8 km (generación, regla 10): entra con la versión completa (D-A8).
- Reservas, colonos y dureza configurables (D19: fijos por ahora).
- Selección de perfiles de datos en la creación. Los mods no se eligen en la creación: se gestionan en el menú principal (`partida/opciones-y-mods`, regla 16).
- Historial de semillas, semillas favoritas y compartir semilla por enlace.
- Mando (camara-y-controles: fuera del MVP).
- Menú principal: sin especificación propia; el de pausa lo detalla `partida/guardado` (regla 1), que aporta además «Cargar partida» al principal (regla 2). El menú de opciones y de mods es de `partida/opciones-y-mods` (se abre desde el menú principal y desde el de pausa); Estas pantallas solo suponen un menú principal con «Nueva partida» y «Salir».

## Propuestas a especificaciones aprobadas (no se editan aquí; las lleva la sesión principal)
1. **inicio-y-fin, regla 12:** aclarar que «nacidos» no incluye a los fundadores y «fallecidos» sí.
2. **inicio-y-fin, caso 13:** extender la confirmación a «Nueva partida» y «Salir al menú» desde Terminada, salvo partida guardada. La confirmación de «Nueva partida» se pide una sola vez, al pulsar «Crear» (no al abrir la creación).
3. **inicio-y-fin, regla 11 y CA-28:** «seguir observando» deja el tiempo En pausa hasta que el jugador lo reanude (CA-28 dice «el tiempo corre»).
4. **inicio-y-fin, regla 11:** en modo observando no hay herramientas que modifiquen el mundo.
5. **inicio-y-fin, «Requisitos de interfaz»:** apuntar a este documento (`partida/inicio-y-fin/pantallas.md`) y no a `docs/10-sistemas/interfaz/`; «repetirla» = sortear otra.
6. **generacion-del-mapa:** confirmar que no impone longitud máxima a la semilla (el campo limita a `semilla_max_caracteres`).
7. **camara-y-controles:** añadir a la tabla de contextos el de las pantallas de partida (regla 10).
8. **Índices y registro:** el README de `inicio-y-fin` y el mapa de sistemas deben enlazar este documento (sesión principal).

## Preguntas abiertas
Ninguna. Todas las decisiones aplicadas quedaron cerradas por el usuario el 2026-11-30 (aceptó todas las recomendadas); también las que no llevaban marca: Esc en el final = «Seguir observando»; foco inicial en «Seguir observando»; ignorar entrada `pantalla_final_gracia_ms`; «Copiar semilla» también en el final; sin vista previa del valle ni mods en la creación.
