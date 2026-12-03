---
titulo: Pruebas — Opciones y mods
sistema: partida/opciones-y-mods
estado: aprobado
fecha: 2026-11-30
relacionados: [./especificacion.md]
---

# Pruebas — Opciones y mods

Fase: **MVP** = parte imprescindible; **VS** = Vertical slice; **Dif** = aplazado (se activa al especificarse).

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak | Fase |
|----|--------------------------------|--------------------------------------|-----------------------------------|------|
| CA-01 | GIVEN una partida en curso WHEN se abre el menú de opciones THEN el tiempo pasa a En pausa; al cerrarlo sigue En pausa y no se reanuda solo | Regla 2 | automático | MVP |
| CA-02 | GIVEN el menú principal WHEN se abre el menú de opciones THEN no se pide ninguna pausa al tiempo (Detenido) | Caso 12 | automático | MVP |
| CA-03 | GIVEN una partida con la opción X cambiada WHEN se guarda y se carga con otra partida THEN X conserva el valor del jugador y el hash de estado de la simulación no cambia respecto a la opción por defecto | Regla 3 | automático | MVP |
| CA-04 | GIVEN dos ejecuciones con la misma semilla y distintas opciones (paleta, patrón, reducir movimiento, volumen, luz fija, pausa automática) WHEN corre el mismo número de pasos THEN el hash de estado es idéntico | Regla 3 | automático (soak con semilla fija) | MVP |
| CA-05 | GIVEN una instalación nueva WHEN se leen las opciones THEN todas tienen el valor de `data/` y el código no contiene esos literales | Regla 5; Parámetros | automático | MVP |
| CA-06 | GIVEN el archivo de ajustes ausente, ilegible o con valor fuera de rango WHEN arranca el juego THEN se usan los valores por defecto, se muestra el mensaje y el archivo ilegible no se borra | Caso 1 | automático | MVP |
| CA-07 | GIVEN un archivo con una opción que ya no existe y sin una nueva WHEN se lee THEN la retirada se ignora y la nueva toma su valor por defecto | Regla 6 | automático | MVP |
| CA-08 | GIVEN «Restablecer» en una sección WHEN se confirma THEN solo esa sección vuelve a sus valores por defecto; sin confirmar no cambia | Regla 5 | automático | MVP |
| CA-09 | GIVEN la pausa automática activa (por defecto) WHEN aparece un aviso crítico THEN el juego pausa; desactivada, el aviso se anuncia con la misma prominencia y no pausa | Regla 7; avisos E | automático | MVP |
| CA-10 | GIVEN el menú de opciones WHEN se inspecciona THEN no hay opción de velocidad inicial ni velocidades personalizadas, y existe el interruptor del ritmo adaptativo | Regla 8 | automático | MVP |
| CA-11 | GIVEN una partida En pausa WHEN se activa la luz fija THEN el estado cambia, la casilla dice «se aplica al reanudar» y la luz no se mueve hasta reanudar | Regla 9; ciclo de luz regla 8 | automático | MVP |
| CA-12 | GIVEN un cambio de luz fija aceptado WHEN se intenta otro antes de `enfriamiento_luz_fija_s` THEN no se acepta y la casilla dice «un momento» con lo que queda; con el cambio en pausa dice las dos frases a la vez; en el instante exacto en que termina, sí se acepta | Regla 9; caso 2 | automático | MVP |
| CA-13 | GIVEN el menú principal WHEN se cambia la luz fija THEN la casilla dice «se aplica al cargar» | Regla 9; caso 3 | automático | MVP |
| CA-14 | GIVEN una carga que ciclo de luz publica con luz fija o sin transitorio WHEN se carga THEN se muestra la frase llana con el detalle plegado y sin tono de orden | Regla 9 | captura | MVP |
| CA-15 | GIVEN la paleta «Alto contraste» WHEN se muestra cada vista de capa, la leyenda, el cuadro del cursor y las marcas de avisos THEN el texto tiene ≥ 7:1, los símbolos y bordes ≥ 3:1 y las clases contiguas se distinguen en protanopia, deuteranopia y tritanopia con diferencia ≥ `delta_color_min_cvd` × `factor_delta_cvd_alto` | Regla 10; F3 | captura + automático (cálculo de contraste) | MVP |
| CA-16 | GIVEN la paleta «Alto contraste» WHEN se compara con la por defecto THEN toda la información (clases, rangos, nombres, unidad) está en las dos y los colores del mundo (terreno, agua, vegetación, colonos, luz) no cambian | Regla 10 | captura | MVP |
| CA-17 | GIVEN el cambio de paleta con el juego corriendo WHEN se elige THEN se aplica antes del fotograma siguiente a la entrada, sin pausa ni cambio de estado | Regla 4; regla 10 | automático | MVP |
| CA-18 | GIVEN un cálculo de contraste WHEN L₁ = 1 y L₂ = 0 THEN 21:1; con L₂ = 0,0425, ≈ 11,4:1; con L₂ = 0,2, 4,2:1 | F3 | automático | MVP |
| CA-19 | GIVEN el patrón desactivado WHEN se activa una vista THEN las clases se distinguen por luminosidad y el cuadro del cursor da el texto; activo por defecto | Regla 11 | captura + automático | MVP |
| CA-20 | GIVEN «reducir movimiento» activo WHEN llueve, hay viento o polvo, se abre un panel y se salta a un aviso THEN cada señal se ve en su versión fija, el panel no se anima, la cámara salta sin deslizar y las señales se siguen leyendo | Regla 12 | captura | MVP |
| CA-21 | GIVEN «reducir movimiento» con la misma semilla WHEN corre la simulación THEN colonos, agua y árboles se mueven igual (mismo hash) | Regla 12 | automático (soak) | MVP |
| CA-22 | GIVEN cualquier opción WHEN se activa o se cambia a gran frecuencia THEN la luz y la interfaz no superan 3 destellos por segundo | Regla 12; WCAG | automático | MVP |
| CA-23 | GIVEN el volumen general en 0 o silenciar WHEN aparece un aviso crítico THEN se muestra con su texto y su marca; el sonido no es la única señal | Regla 13; caso 10 | captura | MVP |
| CA-24 | GIVEN un volumen fuera de 0–1 en `data/` WHEN arranca la validación THEN el parámetro se rechaza y el error lo nombra | Validación | automático | MVP |
| CA-25 | GIVEN la sección Controles WHEN se abre THEN muestra la asignación por defecto agrupada por contexto y no hay pantalla de reasignación | Regla 24; camara CA-32b | automático | MVP |
| CA-26 | GIVEN el menú WHEN se navega con teclado y mando THEN todos los controles son alcanzables con Tab y Mayús+Tab, y Esc cierra sin deshacer los cambios ya aplicados | Regla 4; caso 14 | automático (UI) | MVP |
| CA-27 | GIVEN los textos del menú WHEN se revisan THEN son traducibles y de al menos `texto_min_px`, con contraste AA (4,5:1; con alto contraste, `contraste_texto_alto_min`) | Requisitos de interfaz | captura | MVP |
| CA-28 | GIVEN los mods instalados WHEN se abre el gestor THEN cada mod muestra nombre, autor, versión, tipo, ModApi exigida, estado y descripción; el detalle lista IDs, teclas, opciones y dependencias | Regla 14 | automático (UI) | VS |
| CA-29 | GIVEN un mod WHEN se activa, se desactiva o se ordena en el menú principal THEN el cambio vale para la siguiente partida; en partida el gestor es de solo lectura | Reglas 15 y 16 | automático | VS |
| CA-30 | GIVEN V = 1.3.0 WHEN el mod pide min 1.1.0 (sin max), min 2.0.0 o V = 1.0.0 con min 1.1.0 THEN compatible, incompatible e incompatible; con max explícito 1.2.0 y V = 1.3.0, incompatible | F1 | automático | VS |
| CA-31 | GIVEN los mods activos [C, A, B] con A requiere B WHEN se calcula el orden THEN [C, B, A] y el gestor dice que lo corrigió; con un ciclo A↔B ambos Incompatibles | F2; regla 15 | automático | VS |
| CA-32 | GIVEN dos mods que definen la misma ID WHEN se cargan THEN gana el último en el orden y el gestor marca «cambia contenido existente»; con la ID del juego base, no es error | F2; caso 5 | automático | VS |
| CA-33 | GIVEN un mod con datos inválidos, versión incompatible, dependencia ausente o tecla en conflicto WHEN se activa THEN queda Con error o Incompatible, no se activa y el detalle nombra qué falla y dónde | Regla 18; caso 6 | automático | VS |
| CA-34 | GIVEN un mod que no aporta variante de alto contraste WHEN se activa con alto contraste THEN su contenido usa la paleta por defecto y el gestor muestra «sin alto contraste»; no se bloquea | Regla 10; regla 22; caso 4 | automático | VS |
| CA-35 | GIVEN un mod de código WHEN se activa por primera vez THEN pide confirmación; sin confirmar no se activa; el mod solo referencia `TheGrass.ModApi` | Regla 23 | automático (+ test de arquitectura) | VS |
| CA-36 | GIVEN dos mods activos en que B depende de A WHEN se intenta desactivar A THEN no se deja y el mensaje nombra B | Caso 7 | automático | VS |
| CA-37 | GIVEN una partida guardada con los mods M1 v1.0 y M2 v1.0 WHEN se guarda THEN el guardado registra los dos con ID, versión y orden | Regla 19 | automático | VS |
| CA-38 | GIVEN un guardado y los mismos mods WHEN se carga THEN no hay diálogo; con un mod ausente, se bloquea con «Falta el mod…»; con un mayor distinto, se bloquea; con un menor distinto, se avisa y deja entrar (salvo lo de CA-55); con extras activos, se ofrece entrar sin ellos sin cambiar el ajuste del jugador; con otro orden, entra con el del guardado | Reglas 19 y 20; casos 8 y 9 | automático | VS |
| CA-39 | GIVEN un mod de código que falla en ejecución WHEN ocurre THEN hay un aviso informativo con su nombre, no crítico, sin pausa automática, y sus comandos pendientes se descartan sin cambiar el estado | Regla 21 | automático | VS |
| CA-40 | GIVEN un mod que envía comandos WHEN actúa THEN solo por comandos; ninguna API del gestor permite modificar el estado directamente | Regla 17; CLAUDE.md | automático (test de arquitectura) | VS |
| CA-41 | GIVEN un mod con una opción propia WHEN se activa THEN aparece en el menú con su valor por defecto en rango y se guarda en el archivo de ajustes | Reglas 6 y 17 | automático | VS |
| CA-42 | GIVEN el menú con una pausa automática en curso WHEN se abre y se cierra THEN el estado sigue siendo En pausa automática y conserva la guarda y los causantes | Caso 11 | automático | VS |
| CA-46 | GIVEN el menú principal y el menú de pausa en partida WHEN se abre el menú de opciones desde cada uno THEN es el mismo menú con las mismas secciones y valores | Regla 1 | automático (UI) | MVP |
| CA-47 | GIVEN mods con «sin alto contraste», «añade teclas», «cambia contenido existente», «ejecuta código» o dependencias WHEN se abre la lista THEN cada marca aparece solo si el manifiesto la justifica | Regla 22 | automático | VS |
| CA-43 | GIVEN la simulación WHEN se revisa el código THEN no usa `DateTime` ni `Random` global y ninguna opción entra en `src/Simulation` | Regla 3; arquitectura | automático (test de arquitectura) | MVP |
| CA-44 | GIVEN la reasignación de teclas WHEN se implemente THEN se cubren: un conflicto se muestra y no se aplica, un cambio a mitad de un trazo no cancela el trazo, y la acción se resuelve por nombre desde la entrada siguiente | Regla 24; herramientas de trazado CA-31 | diferido | Dif |
| CA-45 | GIVEN las opciones gráficas WHEN se implementen THEN con cualquier calidad los estados críticos, el agua y los colonos se distinguen de noche y con la luz fija | Regla 25 | diferido | Dif |
| CA-48 | GIVEN el panel del colono con su ficha abierta, la lista de colonos y las pantallas de creación y de final WHEN se elige «Alto contraste» THEN su texto, fondos, símbolos de estado, filas resaltadas y contornos de foco usan la paleta de alto contraste (umbrales de la regla 10), sin cambiar ninguna lectura, y con «Reducir movimiento» el plegado de secciones, la apertura del panel y de la lista no tienen transición animada, con el resalte de fila y de enlace como contorno estático (propuesta 8 del panel del colono; cambio admin 2026-11-30) | Reglas 10 y 12 | captura |
| CA-49 | GIVEN una partida con los mods M1 y M2 activos WHEN se guarda THEN el guardado registra por mod ID, versión y huella de contenido, el orden de carga y el hash de `data/` del conjunto | Regla 19; ADR-0012 D3 | automático | VS |
| CA-50 | GIVEN un guardado con un formato de archivo o una sección de versión más nueva que la del juego WHEN se carga THEN se rechaza antes de entrar con el mensaje de versión más nueva, sin tocar la partida en curso ni el archivo | Regla 20; ADR-0012 D10 | automático | VS |
| CA-51 | GIVEN un archivo con un byte cambiado en un bloque de estado (xxHash64 distinto), con el índice o la cabecera dañados o truncado WHEN se carga THEN se rechaza con el mensaje de archivo dañado, el detalle nombra la sección si se puede saber y la partida en curso no se toca | Regla 20; ADR-0012 D13 y D14 | automático | VS |
| CA-52 | GIVEN un archivo con solo los datos de presentación o solo el registro de órdenes dañados WHEN se carga THEN se entra, con la cámara por defecto en el primer caso y con el registro vacío y un aviso de ello en el segundo | Regla 20; ADR-0012 D14 | automático | VS |
| CA-53 | GIVEN un guardado que usa dos ID ausentes del contenido cargado y sin alias WHEN se carga THEN se rechaza antes de entrar con la lista de los dos ID y el sistema que usa cada uno, sin sustituir ni borrar nada; con alias de migración para ambos, carga | Regla 20; ADR-0012 D11 | automático | VS |
| CA-54 | GIVEN un guardado cuya versión del generador o cuyo hash del valle difieren WHEN se carga sin instantánea de respaldo THEN se rechaza antes de entrar con el mensaje de valle no reconstruible; con instantánea, el valle se carga de ella | Regla 20; ADR-0012 D6 | automático | VS |
| CA-55 | GIVEN un mod instalado con una versión menor distinta que deja un ID ausente, o que cambia el valle sin instantánea WHEN el jugador elige entrar con la instalada THEN la carga se rechaza con el mensaje del caso que corresponde y la partida en curso no se toca | Reglas 19 y 20; ADR-0012 D12 | automático | VS |
| CA-56 | GIVEN los mismos mods y un hash de `data/` distinto del guardado, sin ID ausentes y con el valle igual WHEN se carga THEN se avisa y se puede entrar o cancelar; al entrar rigen los valores actuales y el guardado siguiente anota el hash y las versiones nuevas | Regla 20; ADR-0012 D3 y D12 | automático | VS |
| CA-57 | GIVEN cada uno de los seis casos de carga rechazada WHEN se muestra el mensaje THEN es una frase llana con el detalle técnico plegado, sin predicciones ni órdenes, y solo ofrece cancelar | Regla 20 | captura | VS |
| CA-58 | GIVEN una instalación nueva WHEN se abre la sección «Juego» THEN «Guardado automático» está activado según `autoguardado_activo_defecto`; al desactivarlo vale para cualquier partida, no se guarda con ella, no cambia el hash y no borra automáticos existentes | Regla 26; guardado regla 15 | automático (UI) | MVP |
| CA-59 | GIVEN un guardado de una versión anterior no admitida, o un archivo borrado desde fuera o sin permiso WHEN se intenta cargar THEN sale «Esta partida se guardó con una versión anterior que ya no se puede cargar» o «No se puede leer este archivo» respectivamente, nunca «dañado», con el detalle plegado y solo «Cancelar», sin tocar la partida en curso | Regla 20; guardado regla 25 | automático | MVP |
| CA-60 | GIVEN un guardado con los datos de presentación dañados WHEN se carga THEN se entra con la cámara por defecto, la lista de avisos tiene los vivos como visitados, el historial está vacío y el hash de estado coincide | Regla 20; guardado caso 13; ADR-0022 D6 | automático | MVP |

## Notas
- Los criterios CA-15, CA-16, CA-19, CA-20, CA-23, CA-27 y CA-57 se verifican con captura (godot-mcp-runtime) y revisión del usuario; los umbrales los fija el ux-designer con simulación de daltonismo.
- Los casos CA-04 y CA-21 son soak con semilla fija: el hash no varía con ninguna opción.
- Dependen de la gestión de guardados de `partida/guardado` (aprobada; el formato es de ADR-0012): CA-03, CA-37, CA-38 y CA-49 a CA-60; hasta que esté implementada se ejecutan en el arnés.
