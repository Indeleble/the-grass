---
titulo: Cámara y controles
sistema: interfaz/camara-y-controles
estado: borrador
fecha: 2026-11-22
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
---

# Cámara y controles

## Resumen

La cámara de órbita libre con la que el jugador recorre el valle de 4 km, desde el valle entero hasta un colono a ras de suelo; la selección de un objeto con un clic; y la asignación de teclas y botones a todas las acciones del juego, por contextos y validada desde `data/`. Es solo presentación: no cambia el estado de la simulación.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP` · Depende de: `mundo/generacion-del-mapa, agua/hidrologia (débil), sistemas con ficha (débil), partida/guardado (provisional)` · Pilares: `Principio transversal. El estado del mundo se ve en el mundo; Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes`

## Origen en la descripción

- §1, D1: mapa local de 4 a 8 km. La cámara tiene que abarcar esa escala.
- §2, principio transversal: el estado del mundo se lee en el mundo, así que hay que poder acercarse a mirarlo.
- §4: las herramientas de trazado son una parte fundamental del juego; aquí se asignan sus acciones.
- Mapa de sistemas: orden 6, MVP, Presentación. README del subsistema: "cámara, selección y atajos".
- Requisitos de otras especificaciones: `mundo/generacion-del-mapa` (cámara centrada en el punto de inicio, límites del mapa) e `interfaz/herramientas-de-trazado` (regla 2 y su 📌 de requisitos de interfaz).

## Visión general

La cámara y los controles son la forma en que el jugador mira el valle y actúa sobre él. El subsistema abarca tres cosas:
- **Cámara:** una órbita totalmente libre (elección del usuario, 2026-11-22). El jugador desplaza, rota, inclina y acerca la vista por separado, desde el valle entero de 4 km hasta un colono a ras de suelo. Así puede leer el estado del mundo en el propio mundo (principio transversal): el verde de una ribera, el agua de un vado, un colono cansado. Los únicos límites son los bordes del mapa y el terreno.
- **Selección:** un clic sobre algo del mundo (un colono, una planta, un camino, un encargo…) lo selecciona y abre su ficha. Qué muestra cada ficha lo decide su sistema; aquí se decide cómo se selecciona.
- **Asignación de acciones:** todas las acciones del juego tienen nombre, y cada una tiene asignada una tecla o un botón de ratón. Incluye las de las herramientas de trazado y los atajos globales (pausa, velocidad, capas). La asignación por defecto vive en `data/`. El jugador podrá cambiarla cuando llegue `partida/opciones-y-mods`; en el MVP usa la asignación por defecto (regla 17).

En el MVP se juega con ratón y teclado; el mando queda fuera (elección del usuario, 2026-11-22).

La cámara y los controles son solo presentación: no cambian el estado de la simulación ni su determinismo. Las acciones que sí lo cambian (confirmar un plano, cancelar un encargo) las envía su sistema como comandos. Los atajos globales solo se asignan aquí; lo que hacen es de sus sistemas.

Sin este subsistema, el jugador no puede ver ni tocar el juego. Es la puerta de todo lo demás.

## Fantasía del jugador

El jugador usa la cámara directamente y todo el tiempo. Lo que debe sentir: **del valle al colono, sin cortes** (elección del usuario, 2026-11-22). Con un solo gesto se aleja hasta ver el valle entero (dónde verdea, por dónde corre el agua, dónde se han abierto caminos) y con otro se acerca hasta un colono que cruza el arroyo con el agua por las piernas. La cámara nunca estorba a esa curiosidad. No hay vistas bloqueadas, ni saltos de escala, ni paneles que sustituyan a mirar. El estado del mundo se lee en el mundo (principio transversal), y los efectos son locales y visibles (pilar 1): para saber por qué un campo amarillea, el jugador baja a mirarlo.

Momento de referencia: tras un verano seco, el jugador se aleja y ve una mancha parda junto a la acequia. Se acerca sin soltar el ratón, rodea la ladera y descubre que la terraza de arriba desvía el agua. Gira para ver el perfil y traza la corrección allí mismo.

## Diseño detallado
### Reglas

**A. Cámara**

1. **Estado de la cámara.** Cuatro valores independientes (órbita libre):
   - el **pivote**, un punto del terreno;
   - la **distancia** al pivote;
   - la **rotación** alrededor de la vertical;
   - la **inclinación**, de casi horizontal a cenital.
2. **Desplazar.** Mueve el pivote sobre el terreno, en el plano de la vista.
   - Con el teclado (W, A, S, D o las flechas), la velocidad crece con la distancia (F1): de cerca se mueve despacio y de lejos se cruza el valle en pocos segundos.
   - Arrastrar con el botón derecho "agarra" el terreno: el punto que estaba bajo el cursor se queda bajo el cursor (elección del usuario, 2026-11-22). Un clic derecho sin arrastre (por debajo de `umbral_arrastre_px`) sigue siendo "volver".
   - Llevar el cursor al borde de la pantalla desplaza la cámara solo si el jugador activa esa opción; por defecto está desactivada (elección del usuario, 2026-11-22).
3. **Orbitar.**
   - Arrastrar con el botón central rota (movimiento horizontal) e inclina (movimiento vertical) alrededor del punto del terreno donde empezó el arrastre, y ese punto pasa a ser el pivote (elección del usuario, 2026-11-22).
   - Con el teclado, Q y E rotan y R y F inclinan, alrededor del pivote.
   - La inclinación va de `inclinacion_min_grados` a 90° (cenital).
4. **Zoom.**
   - La rueda acerca o aleja hacia el punto del terreno bajo el cursor, que se queda bajo el cursor (elección del usuario, 2026-11-22).
   - Con el teclado, + y − acercan o alejan hacia el pivote.
   - Cada paso cambia la distancia en una proporción fija (F2), entre `distancia_min_m` y `distancia_max_m`. Así el zoom se siente igual de cerca que de lejos.
5. **Límites.**
   - El pivote nunca sale del mapa (`tamano_mapa_m`, de `mundo/generacion-del-mapa`).
   - La cámara nunca queda a menos de `altura_min_sobre_suelo_m` sobre el terreno o sobre la superficie del agua.
   - Si el terreno se interpone entre la cámara y el pivote, la cámara se acerca al pivote hasta tener la vista libre; no atraviesa el terreno ni se queda detrás de una ladera.
6. **Inicio y carga.**
   - Al empezar una partida, el pivote está en el punto de inicio (`mundo/generacion-del-mapa`, requisitos de interfaz), con `distancia_inicial_m`, `inclinacion_inicial_grados` y la rotación que deja el río de lado.
   - Al cargar una partida, la cámara vuelve a la posición guardada (elección del usuario, 2026-11-22).
7. **Llevar la vista a un punto** (elección del usuario, 2026-11-22).
   - Es un servicio que usan otros sistemas: siguiente problema, avisos.
   - La cámara vuela al punto en `duracion_transicion_s`, conservando la rotación, la inclinación y la distancia.
   - Si el jugador mueve la cámara durante el vuelo, el vuelo se interrumpe.
8. **Seguir** (elección del usuario, 2026-11-22).
   - Con un colono o un animal seleccionado, la acción "seguir" hace que el pivote lo acompañe.
   - Mientras se sigue, se puede orbitar y hacer zoom. Desplazar la cámara, o que lo seguido desaparezca, termina el seguimiento.
9. **Tiempo real.** La cámara se mueve igual en pausa y a cualquier velocidad de juego. No usa el tiempo de la simulación.
10. **Servicios para otros sistemas.** La cámara da el punto del terreno bajo el cursor (o "fuera del mapa") y cuántos metros mide un píxel en ese punto. El imán de las herramientas de trazado los usa (→ ADR: proyección).

**B. Selección**

11. **Resaltado.** Sin herramienta activa, lo que se seleccionaría con un clic se resalta al pasar el cursor, con un contorno y no solo con color.
12. **Clic.**
    - Un clic izquierdo selecciona lo que hay bajo el cursor y abre su ficha. Qué muestra la ficha lo decide el sistema dueño.
    - Si hay varias cosas superpuestas, un clic más en el mismo punto (a menos de `umbral_arrastre_px`) pasa a la siguiente, en este orden: colonos y animales, edificios, obras y encargos, caminos, plantas y, por último, el sitio (la ficha del terreno).
    - Solo se selecciona una cosa a la vez; no hay selección por caja (elección del usuario, 2026-11-22; pilar 2, sin microgestión).
13. **Soltar.** "Volver", o un clic en el vacío fuera del mapa, suelta la selección y cierra la ficha.
14. **Con una herramienta activa**, el clic izquierdo es de la herramienta: la selección general no actúa. Las herramientas tienen su propia selección (`interfaz/herramientas-de-trazado`, regla 15).

**C. Asignación de acciones**

15. **Contextos.** Cada acción pertenece a un contexto: global, cámara, selección, herramienta de caminos o de terreno (y su subherramienta) o campo de texto.
    - Con un campo de texto activo, solo actúan las teclas del campo (Intro, Esc, Tab).
    - Si no hay campo de texto activo, una tecla busca su acción en este orden: subherramienta activa, herramienta activa, selección, cámara y global.
    - Una misma tecla puede tener acciones distintas en contextos que nunca están activos a la vez, por ejemplo Trazar y Editar.
16. **Asignación por defecto en `data/`.** Se valida al arrancar: cada acción tiene al menos una asignación, y no hay dos acciones con la misma tecla en contextos que pueden estar activos a la vez. Si la validación falla, el juego no arranca y dice qué acción falla.
17. **Sin reasignación en el MVP** (elección del usuario, 2026-11-22). El jugador usa la asignación por defecto. La reasignación llegará con `partida/opciones-y-mods`, y la asignación por acciones con nombre ya la deja preparada.
18. **Alternativas a mantener pulsado y a arrastrar** (accesibilidad; `interfaz/herramientas-de-trazado`, regla 2): el primer clic empieza y el segundo termina (trazo libre, rectángulo, mover un nodo). Orbitar y desplazar tienen teclas propias.
19. **Asignación por defecto propuesta.** La tabla completa va en Parámetros (→ `data/`). Resumen:

    | Contexto | Teclas |
    |---|---|
    | Cámara | W A S D o flechas: desplazar · arrastre con el botón derecho: desplazar · Q E: rotar · R F: inclinar · arrastre con el botón central: orbitar · rueda, + −: zoom |
    | Global | Espacio: pausa · 1 2 3: velocidades (las define `partida/tiempo`) · C: herramienta de caminos · T: herramienta de terreno · L: capas · Tab: llevar la vista al siguiente problema o aviso · B: norte arriba · F12: ayuda de controles · Esc o clic derecho: volver |
    | Selección | clic: seleccionar y recorrer lo superpuesto · G: seguir · Supr: cancelar el encargo o el camino seleccionado |
    | Herramientas (común) | clic: colocar punto · doble clic o Intro: terminar trazo · Ctrl+Intro: confirmar · Ctrl+Supr: descartar · Ctrl+Z / Ctrl+Y: deshacer / rehacer paso · Ctrl+Mayús+Z: cancelar el último plano confirmado · F1–F6: subherramientas · I: alternar imán · Alt (mantener): suspender imán · P: cuentagotas (Mayús+P: superficie del agua) · N: escribir altura · AvPág RePág: subir y bajar un paso · Ctrl+rueda o Ctrl+AvPág/RePág: ancho · O: forma · U: borde · V: cambiar tipo de cruce |
    | Trazar | M: modo en planta · X: curva de tres puntos · H: modo en alzado · Mayús+rueda o Mayús+AvPág/RePág: límite de pendiente |
    | Editar | arrastrar o M: mover nodo · clic sobre un tramo: añadir nodo · Supr: borrar nodo · Mayús+Supr: borrar segmento · K: dividir · M y clic sobre otro nodo suelto: reunir |
    | Terreno | Ctrl+R: respetar caminos · Ins: colocar acopio |

### Estados y transiciones

**Cámara**

| Estado | Pasa a | Cuándo |
|---|---|---|
| Libre | Arrastrando | Empieza un arrastre con el botón derecho o el central, por encima de `umbral_arrastre_px` |
| Arrastrando | Libre | Se suelta el botón |
| Libre o Siguiendo | En vuelo | Otro sistema pide llevar la vista a un punto |
| En vuelo | Libre | Termina el vuelo, o el jugador mueve la cámara |
| Libre | Siguiendo | "Seguir", con un colono o un animal seleccionado |
| Siguiendo | Libre | El jugador desplaza la cámara, o lo seguido desaparece |

Orbitar y hacer zoom no cambian el estado: se puede hacer en Libre y en Siguiendo.

**Selección:** nada seleccionado → seleccionado con un clic sobre algo; seleccionado → lo siguiente superpuesto, con otro clic en el mismo punto; seleccionado → nada seleccionado, con "volver", al desaparecer lo seleccionado o al activar una herramienta.

### Interacción con otros sistemas

| Sistema | Entra a cámara y controles | Sale de cámara y controles | Dueño |
|---|---|---|---|
| mundo/generacion-del-mapa | Tamaño del mapa, punto de inicio, altura del terreno | — | Generación |
| agua/hidrologia | Cota de la superficie del agua (altura mínima de la cámara) | — | Hidrología |
| interfaz/herramientas-de-trazado | Su lista de acciones con nombre; peticiones de llevar la vista | Teclas de cada acción; punto bajo el cursor y metros por píxel | Herramientas: las acciones. Cámara y controles: la asignación |
| interfaz/avisos, interfaz/capas-de-informacion | Peticiones de llevar la vista; sus acciones | Teclas de sus acciones | Ellos: las acciones. Aquí: la asignación |
| partida/tiempo | Sus acciones (pausa, velocidades) | Teclas de esas acciones | Tiempo |
| Sistemas con ficha (colonos, vegetación, caminos, terraformación, obras…) | Qué objeto hay en un punto y su ficha | El objeto seleccionado | Cada sistema: su ficha |
| partida/guardado | Posición guardada | Posición actual de la cámara | Guardado: el formato. Aquí: qué se guarda |
| partida/opciones-y-mods | (Futuro) reasignación, sensibilidad, inversión de ejes, desplazamiento por el borde | — | Opciones |

Nada de esto cambia el estado de la simulación. Seleccionar y mover la cámara no son comandos.

## Fórmulas

Valores iniciales propuestos para un mapa de 4 km; se ajustan con playtest.

### F1. Velocidad de desplazamiento con el teclado

La fórmula v_desplazamiento se define como:

`v_desplazamiento = factor_desplazamiento_s × distancia`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| factor_desplazamiento_s | float | 0,2–2 | 1/s | data/ | Fracción de la distancia que se recorre por segundo |
| distancia | float | `distancia_min_m`–`distancia_max_m` | m | calculado | Distancia actual de la cámara al pivote |

**Rango de salida:** con 0,5 y una distancia entre 5 y 5000 m, de 2,5 m/s (paso de un colono) a 2500 m/s (el valle de 4 km se cruza en unos 1,6 s). Nunca vale 0, porque `distancia_min_m` es mayor que 0.
**Ejemplo:** a 200 m del pivote, 100 m/s.

### F2. Paso de zoom

La fórmula distancia' se define como:

`distancia' = clamp(distancia × factor_zoom^(−pasos), distancia_min_m, distancia_max_m)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| factor_zoom | float | 1,05–2 | — | data/ | Proporción por paso de rueda o pulsación |
| pasos | int | — | pasos | calculado | Positivo al acercar y negativo al alejar |
| distancia_min_m, distancia_max_m | float | ver Parámetros | m | data/ | Límites de la distancia al pivote |

**Rango de salida:** de `distancia_min_m` a `distancia_max_m`. Con 1,25, ir de 5 a 5000 m son 31 pasos de rueda. El valor 1 dejaría el zoom sin efecto; por eso el mínimo del rango es 1,05.
**Ejemplo:** a 100 m, un paso hacia dentro deja la cámara a 80 m y uno hacia fuera a 125 m.

### F3. Metros por píxel en un punto

La fórmula m_px se define como:

`m_px = 2 × d_punto × tan(campo_vision_grados / 2) / alto_vista_px`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| d_punto | float | > 0 | m | calculado | Distancia de la cámara al punto del terreno bajo el cursor |
| campo_vision_grados | float | 30–90 | ° | data/ | Campo de visión vertical de la cámara |
| alto_vista_px | int | > 0 | px | calculado | Alto de la vista en píxeles lógicos (escala de la interfaz) |

Es geometría de una cámara en perspectiva (constante universal), aproximada en el centro de la vista.
**Rango de salida:** > 0. Con 50° y 1080 px: a 10 m, 0,009 m/px; a 2000 m, 1,7 m/px. Con `distancia_iman_px` = 12 de herramientas de trazado, eso da 0,1 m y 20 m, que su regla 11 limita entre 2 y 5 m.
**Ejemplo:** a 100 m, 0,086 m/px.

Rotar e inclinar con el teclado y orbitar arrastrando son velocidades simples (grados por segundo o por píxel): van como parámetros, sin fórmula propia.

## Casos límite

- **Si la rueda acerca hacia un punto fuera del mapa o hacia el cielo:** el zoom va hacia el pivote, como con el teclado.
- **Si el pivote llega al borde del mapa:** se detiene en el borde. La cámara puede seguir rotando e inclinándose para mirar hacia fuera, donde se ve el entorno del mapa, pero no se puede trazar ni seleccionar.
- **Si al acercarse la cámara quedaría bajo el terreno o el agua:** se para a `altura_min_sobre_suelo_m` sobre la superficie. Al inclinarse casi horizontal sobre una ladera, la cámara sube en lugar de atravesarla.
- **Si la superficie del agua sube bajo la cámara:** la cámara sube con el agua para mantener la altura mínima.
- **Si una terraformación termina bajo la cámara y sube el terreno:** la cámara sube para mantener la altura mínima; el pivote se queda en su posición horizontal.
- **Si se pide llevar la vista a un punto fuera del mapa:** el punto se recorta al borde.
- **Si llegan dos peticiones de llevar la vista seguidas:** manda la última; el vuelo en curso cambia de destino desde donde está.
- **Si lo seguido entra en un edificio o queda oculto:** se sigue su posición. Si desaparece del mundo (muere o se retira), el seguimiento termina y la cámara se queda donde estaba.
- **Si lo seleccionado desaparece:** la selección se suelta y la ficha se cierra.
- **Si el clic cae fuera del mapa o en el cielo:** no selecciona nada y suelta la selección.
- **Si un arrastre empieza sobre un control de la interfaz:** es del control, no de la cámara.
- **Si se pulsan a la vez dos teclas de desplazamiento opuestas (W y S):** se anulan.
- **Si se mueve la cámara mientras se arrastra un nodo o se dibuja en modo libre:** la herramienta sigue usando el punto del terreno bajo el cursor (regla 10), así que el trazo sigue al cursor sobre el terreno nuevo.
- **Si la validación de la asignación de `data/` encuentra una acción sin tecla o un conflicto:** el juego no arranca y dice qué acción y qué tecla (regla 16).
- **Si la posición guardada queda fuera de los límites al cargar** (por ejemplo, con otra versión de los datos): se recorta a los límites (regla 5).
- **Si el juego está en pausa:** la cámara, la selección y los atajos funcionan igual (regla 9).
- **Si el jugador usa otra distribución de teclado (por ejemplo, AZERTY):** las teclas se asignan por su posición física, no por la letra, para que W, A, S y D caigan en el mismo sitio (→ ADR).

## Dependencias

**Cámara y controles depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (borrador) | Fuerte | Tamaño del mapa, punto de inicio, altura del terreno | — |
| agua/hidrologia (borrador) | Débil | Cota de la superficie del agua (altura mínima) | — |
| Sistemas con ficha (colonos, vegetación, caminos, terraformación, obras…) | Débil | Qué objeto hay en un punto; su ficha | Sin ficha: se selecciona y se muestra su nombre |
| partida/guardado | Débil | Guardar y cargar la posición de la cámara | *Provisional:* sin guardado en el MVP, la cámara arranca en el punto de inicio |

**Dependen de cámara y controles:**
- `interfaz/herramientas-de-trazado` (borrador): asignación de sus acciones, llevar la vista, punto bajo el cursor y metros por píxel;
- `interfaz/avisos` e `interfaz/capas-de-informacion`: llevar la vista y asignación de sus acciones;
- `partida/tiempo`: asignación de pausa y velocidades;
- `partida/opciones-y-mods`: más adelante, la pantalla de reasignación y las opciones de cámara.

Generación y herramientas de trazado ya la nombran. Hidrología no: es una dependencia débil de lectura, y se añadirá cuando se toque hidrología. Los sistemas sin especificación tendrán que nombrarla cuando la tengan.

## Parámetros (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `factor_desplazamiento_s` | 0,5 | 0,2–2 | La vista salta y se pierde el sitio | Cruzar el valle es lento | F1 |
| `factor_zoom` | 1,25 | 1,05–2 | Saltos de escala bruscos | Decenas de pasos para alejarse | F2 |
| `distancia_min_m` | 5 | 2–20 | No se ve de cerca a un colono | La cámara entra en los objetos | F2, regla 5 |
| `distancia_max_m` | 5000 | ≥ `tamano_mapa_m`; hasta 10000 | Coste de render (→ ADR) | No se ve el valle entero | F2, generación |
| `distancia_inicial_m` | 150 | 20–1000 | El inicio no se distingue | No se ve el entorno del campamento | Regla 6 |
| `inclinacion_min_grados` | 5 | 0–30 | No se puede mirar a ras de suelo | Horizonte vacío, cámara contra el suelo | Regla 3 |
| `inclinacion_inicial_grados` | 45 | 20–90 | Vista de mapa, se pierde el relieve | Se ve poco terreno | Regla 6 |
| `altura_min_sobre_suelo_m` | 1,5 | 0,5–5 | No se ve a la altura de un colono | La cámara roza el suelo y lo atraviesa | Regla 5 |
| `campo_vision_grados` | 50 | 30–90 | Deformación en los bordes | Efecto de teleobjetivo, poco contexto | F3 |
| `velocidad_rotacion_grados_s` | 90 | 30–360 | Giro incontrolable | Rotar es tedioso | Regla 3 |
| `velocidad_inclinacion_grados_s` | 60 | 20–180 | Giro incontrolable | Inclinar es tedioso | Regla 3 |
| `sensibilidad_orbita_grados_px` | 0,25 | 0,05–1 | Pequeños gestos giran mucho | Hay que arrastrar media pantalla | Regla 3 |
| `umbral_arrastre_px` | 4 | 2–15 | Los arrastres cortos se toman por clics | Un clic tembloroso se toma por arrastre | Reglas 2 y 12 |
| `duracion_transicion_s` | 0,5 | 0,1–2 | Esperar a la cámara | Salto que desorienta | Regla 7 |
| `desplazamiento_borde` | desactivado | sí / no | — | — | Regla 2 |
| `margen_borde_px` | 8 | 2–40 | Se desplaza sin querer | Cuesta activarlo | Regla 2 |
| Asignación por defecto de acciones | Tabla de la regla 19 | Sin conflictos entre contextos activos a la vez (regla 16) | — | — | Reglas 15–19 |

Se usan sin duplicarlos `tamano_mapa_m` (`mundo/generacion-del-mapa`) y `distancia_iman_px` y `distancia_iman_max_m` (`interfaz/herramientas-de-trazado`).

La sensibilidad, el desplazamiento por el borde y el campo de visión son candidatos a opciones del jugador cuando llegue `partida/opciones-y-mods`. La asignación por defecto es la que más interesa a los mods: un mod que añade acciones necesita poder añadir sus teclas a `data/`, con la misma validación (regla 16).

## Requisitos visuales y sonoros

- **Resaltado al pasar el cursor** (regla 11): un contorno alrededor de lo que se seleccionaría, que se lea sobre cualquier terreno y no dependa solo del color.
- **Seleccionado:** un contorno más marcado que el del resaltado, más una marca en el suelo (un anillo bajo un colono o una planta) para encontrarlo al alejarse.
- **Siguiendo:** un indicador fijo en pantalla ("Siguiendo a …") con la forma de salir de ese modo.
- **Llevar la vista:** el vuelo se ve continuo, sin cortes. Al llegar, el punto de destino se marca un momento (un pulso en el suelo).
- **Pivote:** mientras se orbita, se ve una marca discreta en el pivote, para saber alrededor de qué se gira.
- **Cerca del borde del mapa:** fuera del mapa se ve el entorno (lo decide el arte del terreno), y el borde se distingue para saber dónde termina lo jugable.
- **Lo que necesita la vista:** la altura del terreno y la cota del agua bajo la cámara (altura mínima), qué objeto hay bajo el cursor y la posición de lo seguido.
- **Rendimiento:** ver el valle entero a `distancia_max_m` depende del LOD del terreno, la vegetación y los caminos (→ ADR, spike R-06).
- **Sonido:** un clic de selección discreto. El sonido ambiente cambia con la distancia de la cámara (de cerca, el río y los colonos; de lejos, el viento). Lo especifica el sound-designer.

## Requisitos de interfaz

- **Ayuda de controles:** una lista de las teclas del contexto activo, que se abre con una tecla (F12) y sale de la asignación de `data/`, así nunca queda desactualizada. Cada control de la interfaz muestra su atajo al pasar el cursor (`interfaz/herramientas-de-trazado`, requisitos de interfaz).
- **Indicador de "Siguiendo"** con su botón para dejar de seguir.
- **Brújula**, que al pulsarla (o con B) pone el norte arriba. Con rotación libre, ayuda a no perderse.
- **Ficha de lo seleccionado:** un sitio fijo en pantalla donde se abre. Su contenido es de cada sistema.
- **Accesibilidad:** nada solo por color; todo arrastre tiene alternativa de teclado (regla 18); textos traducibles.
- **Opciones futuras** (`partida/opciones-y-mods`): reasignación, sensibilidad, invertir ejes y desplazamiento por el borde.

📌 Interfaz: `partida/opciones-y-mods` debe especificar la pantalla de reasignación y las opciones de cámara cuando llegue su turno; `interfaz/avisos` y `interfaz/capas-de-informacion` deben declarar sus acciones con nombre para añadirlas a la asignación.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| mundo/generacion-del-mapa | `tamano_mapa_m`; punto de inicio; requisitos de interfaz (cámara al empezar) | Reglas 5 y 6 |
| agua/hidrologia | Cota de la superficie del agua | Regla 5 |
| interfaz/herramientas-de-trazado | Tabla de acciones de la regla 2; regla 11 (imán: `distancia_iman_px`, `distancia_iman_max_m`); regla 4 (siguiente problema) | Reglas 7, 10 y 19; F3 |

## Pendiente de arquitectura (→ ADR)

- **Proyección y picking:** punto del terreno bajo el cursor y metros por píxel (F3), compartidos con el imán de las herramientas de trazado.
- **Asignación de acciones:** formato en `data/` y su validación al arrancar; contextos y su prioridad; teclas por posición física frente a distribuciones de teclado; acciones añadidas por mods. Godot 4.7 permite cambiar el `InputMap` en tiempo de ejecución, pero no lo guarda: la persistencia es nuestra (comprobado en la documentación de Godot 4.7).
- **Cámara y terreno:** no atravesar el terreno y mantener la altura mínima con terreno y agua que cambian.
- **Render a `distancia_max_m`:** LOD del valle entero (spike R-06).
- **Guardado** de la posición de la cámara en la parte de presentación del guardado.

## Preguntas abiertas

Ninguna. Lo provisional va marcado en el texto: el guardado (`partida/guardado`, Vertical slice) y las teclas de velocidad, que dependen de cuántas velocidades defina `partida/tiempo`.
