---
titulo: Pruebas — Avisos
sistema: interfaz/avisos
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/10-sistemas/interfaz/avisos/especificacion.md
  - docs/10-sistemas/partida/tiempo/pruebas.md
  - docs/10-sistemas/logistica/caminos/pruebas.md
  - docs/10-sistemas/interfaz/camara-y-controles/pruebas.md
---

# Pruebas — Avisos

- **Automático:** tests de la lógica de avisos (catálogo, identidad, agrupación, orden, histéresis, vida en la lista, historial y entrega a tiempo) con emisores falsos que publican apariciones, actualizaciones y fines en pasos concretos, un reloj de mundo y un reloj real inyectados, y una cámara falsa que registra las peticiones de llevar la vista. La lógica se diseña sin depender de Godot; dónde viven estos tests lo decide un ADR (especificación, Pendiente de arquitectura).
- **Captura:** lo visual, revisado por el usuario con la lista «qué se mira».
- **Diferido:** depende de una especificación o de una pregunta abierta; se activa cuando se decida.
- **Valores:** salvo que se diga otra cosa, los valores iniciales de Parámetros (`histeresis_resolucion_dias` = 1, `vida_lista_dias` = 2, `vida_lista_min_s` = 60, `historial_max_avisos` = 200) y los de `partida/tiempo` (día de 240 s reales a 1x, 4,8 s a 50x; `enfriamiento_pausa_auto_dias` = 2). Las preguntas abiertas de la especificación están cerradas (decisiones del usuario, 2026-11-26) y los criterios ya las aplican.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo |
|----|--------------------------------|--------------------------------------|------|
| **Catálogo** | | | |
| CA-01 | GIVEN un catálogo con un tipo crítico sin señal en el mundo WHEN se validan los datos al arrancar THEN la validación falla y el mensaje nombra el tipo | Regla 2; caso límite | automático |
| CA-01a | GIVEN un mod de datos que declara un tipo crítico con señal en el mundo y otro crítico sin ella WHEN se validan los datos al arrancar THEN el primero se carga como crítico y la validación falla por el segundo, con un mensaje que nombra el tipo y el mod | Reglas 2, 3; pregunta 10 (decisión 2026-11-26) | automático |
| CA-02 | GIVEN un emisor que publica un tipo que no está en el catálogo WHEN se procesa el paso THEN no aparece ningún aviso y se registra un error del emisor | Regla 3; caso límite | automático |
| CA-03 | GIVEN cada tipo de la tabla de la regla 6 WHEN se carga el catálogo THEN tiene ID, clase, gravedad, emisor, punto de vista, señal en el mundo y textos, y ninguno es predictivo (ni crecida, ni dique, ni margen, ni «se secará») | Reglas 3, 5, 6 | automático |
| CA-04 | GIVEN el catálogo WHEN se busca un tipo de una masa de agua como objeto (charca, lago o río con nombre, «se ha secado») o de tramo del cauce cortado THEN no existe ninguno | Regla 1; pregunta 4 (decisión 2026-11-26) | automático |
| CA-05 | GIVEN un aviso de cualquier tipo WHEN aparece THEN lleva tipo, gravedad efectiva, identidad, causa (o «ninguna»), lo que señala, punto de vista, paso y fecha de aparición, y un texto generado con su plantilla | Regla 4 | automático |
| **Gravedad y pausa** | | | |
| CA-06 | GIVEN una isla causada por la obra 12 WHEN caminos la publica en el paso k THEN en la fase 6 del paso k avisos entrega a tiempo una aparición crítica con la identidad de la isla | Reglas 6, 21 | automático |
| CA-07 | GIVEN un `camino_cortado` que no aísla colonos WHEN aparece THEN es informativo y no se entrega a tiempo; GIVEN uno que aísla 3 colonos WHEN aparece THEN es crítico y se entrega | Reglas 6, 21; pregunta 1 (decisión 2026-11-26) | automático |
| CA-08 | GIVEN avisos de `camino_partido`, `camino_bloqueado`, `destino_inalcanzable`, `obra_parada`, `escalon_abierto`, `encargo_bloqueado` y `orden_rechazada` WHEN aparecen THEN ninguno se entrega a tiempo como crítico | Regla 6; pregunta 2 (decisión 2026-11-26) | automático |
| CA-09 | GIVEN un `rescate_fallido` con dos colonos WHEN aparece THEN es crítico, se entrega a tiempo una sola vez y su visita lleva al colono de menor identificador y, repetida, al otro y de vuelta al primero | Reglas 6, 9 | automático |
| CA-10 | GIVEN tres avisos críticos que aparecen en el mismo paso WHEN se entregan a tiempo THEN se entregan los tres con su identidad, en el orden de la regla 11 | Regla 21; caso límite | automático |
| CA-11 | GIVEN un aviso crítico al que tiempo responde «no ha pausado: enfriamiento» y ningún otro pausa en ese paso WHEN se muestra THEN su entrada lleva «no ha pausado» con el motivo y la prominencia de un crítico; GIVEN que otro aviso del mismo paso sí pausó THEN no lleva la marca | Regla 21; `partida/tiempo`, caso 17 | automático |
| CA-12 | GIVEN la pausa automática desactivada WHEN aparece un aviso crítico a 50x THEN se anuncia junto a los controles de tiempo con su sonido y el juego no pausa | Regla 21; caso límite | automático + captura |
| CA-13 | GIVEN una partida guardada con una isla activa WHEN se carga y se reanuda THEN esa isla no es una aparición nueva y no pausa | Regla 21; `partida/tiempo`, Estados | automático (diferido: `partida/guardado`) |
| CA-13a | GIVEN una partida con 5 entradas en la lista (una visitada, una resuelta, un grupo por obra) y 230 avisos pasados WHEN se guarda y se carga THEN la lista es idéntica (entradas, orden, estados «nuevo», «resuelto» y «no ha pausado») y el historial tiene los últimos 200, con sus datos y si se descartaron | Regla 20; pregunta 7 (decisión 2026-11-26) | automático (diferido: `partida/guardado`) |
| **Identidad e histéresis** | | | |
| CA-14 | GIVEN un `camino_cortado` activo del tramo 7 WHEN caminos publica datos nuevos del mismo tramo (profundidad 0,9 m) THEN no hay aparición nueva, y el texto y la entrada se actualizan | Regla 8; Estados | automático |
| CA-15 | GIVEN una isla sin causa resuelta a las 19:00 del día 3 WHEN caminos publica a las 7:00 del día 4 una isla sin causa que comparte un sitio con ella THEN es el mismo aviso: vuelve a Activo, no hay aparición ni entrega a tiempo | Regla 13; F2 (ejemplo) | automático |
| CA-16 | GIVEN la misma isla del CA-15 WHEN reaparece a las 20:00 del día 4 (25 h después) THEN es una aparición nueva y se entrega a tiempo | Regla 13; F2 (ejemplo) | automático |
| CA-17 | GIVEN una isla causada por la obra 12, resuelta hace 2 h de juego WHEN la obra 15 crea una isla que comparte sitios con ella THEN es una aparición nueva (otra causa) | Regla 13; caso límite (isla que se parte o se une) | automático |
| CA-18 | GIVEN una isla activa por la obra 12 que la obra 15 parte en dos WHEN caminos publica el fin de la isla y dos islas nuevas con causa la obra 15 THEN hay dos apariciones nuevas y la primera queda Resuelto en espera | Regla 13; caso límite | automático |
| CA-19 | GIVEN `histeresis_resolucion_dias` = 0 WHEN un aviso se resuelve THEN se cierra en ese mismo paso y una nueva publicación en el paso siguiente es una aparición nueva | F2 (extremo) | automático |
| CA-20 | GIVEN un aviso Resuelto en espera WHEN se cumple F2 (t_mundo − t_fin ≥ 86.400 s) THEN pasa a Cerrado en ese paso, y no antes con 86.399 s | F2 (frontera) | automático |
| CA-21 | GIVEN una isla cuyos colonos cambian el destino de fuera a dentro y de dentro a fuera cada 12 h de juego durante 10 días WHEN corre la partida THEN hay una sola aparición y una sola entrega a tiempo | Regla 13; caso límite | automático |
| CA-22 | GIVEN una isla activa con N = 4 WHEN uno de sus colonos cambia el destino a dentro de la isla THEN la etiqueta pasa a «isla · 3 atrapados» y no hay aparición nueva | Regla 14; caso límite | automático + captura |
| **Ciclo de vida, lista y vida en la lista** | | | |
| CA-23 | GIVEN un aviso de suceso que aparece a 1x WHEN pasan 479 s reales THEN sigue en la lista; a los 480 s (2 días de juego) sale y pasa al historial | F1 (ejemplo 1x) | automático |
| CA-24 | GIVEN un aviso de suceso que aparece a 50x WHEN pasan 9,6 s reales (2 días de juego) THEN sigue en la lista; sale a los 60 s reales | F1 (ejemplo 50x) | automático |
| CA-25 | GIVEN un aviso de suceso en la lista WHEN el juego está en pausa 10 min reales THEN no sale de la lista | F1; regla 19 | automático |
| CA-26 | GIVEN `vida_lista_dias` = 0 y `vida_lista_min_s` = 0 WHEN aparece un aviso de suceso THEN sale de la lista en el primer fotograma y queda en el historial | F1 (extremo) | automático |
| CA-27 | GIVEN un aviso de estado activo durante 20 días de juego WHEN corre la partida THEN no sale de la lista | Regla 19 | automático |
| CA-28 | GIVEN un aviso de estado resuelto WHEN pasa a Cerrado (F2) y luego se cumple F1 desde su resolución THEN sale de la lista; mientras tanto su entrada dice «resuelto» con la fecha | Reglas 12, 19 | automático |
| CA-29 | GIVEN un aviso crítico que aparece y se resuelve dos pasos después sin que el jugador lo visite WHEN se abre el historial THEN está, con fecha de aparición, fecha de fin y si pausó | Regla 20; `partida/tiempo`, caso 17 | automático |
| CA-30 | GIVEN un aviso crítico activo (una isla con 4 atrapados) que el jugador descarta WHEN su estado sigue THEN sale de la lista, está en el historial como descartado, el contorno y los iconos «atrapado» se siguen viendo y el contador de críticos de la lista plegada no lo cuenta | Regla 18; pregunta 8 (decisión 2026-11-26) | automático + captura |
| CA-31 | GIVEN un aviso crítico descartado que pasa a Resuelto en espera WHEN el emisor lo vuelve a publicar dentro de F2 THEN vuelve a Activo en el historial, no vuelve a la lista ni se entrega a tiempo; GIVEN que lo publica después de F2 THEN es una aparición nueva, entra en la lista y se entrega a tiempo | Regla 18; Estados; pregunta 8 (decisión 2026-11-26) | automático |
| CA-32 | GIVEN 201 avisos en el historial con `historial_max_avisos` = 200 WHEN entra otro THEN sale el más antiguo; un aviso activo de la lista no sale | Regla 20; caso límite | automático |
| CA-33 | GIVEN un emisor que publica el fin de un aviso que no está activo WHEN se procesa THEN no cambia nada visible y se registra un error del emisor | Caso límite | automático |
| **Agrupación y orden** | | | |
| CA-34 | GIVEN la obra 12 que en el paso k aísla 4 colonos, parte 2 caminos y bloquea 1 tramo WHEN se muestra la lista THEN hay una sola entrada «obra 12» con tres líneas, gravedad crítica, y su visita lleva primero al punto de vista de la isla | Regla 10 | automático + captura |
| CA-35 | GIVEN la entrada de la obra 12 del CA-34 WHEN en el paso k+50 la obra 12 parte otro camino THEN la línea entra en el mismo grupo | Regla 10 | automático |
| CA-36 | GIVEN el grupo de la obra 12 WHEN su isla se resuelve THEN solo esa línea pasa a «resuelto» y el grupo sigue en la lista | Regla 10; caso límite | automático |
| CA-37 | GIVEN cinco `camino_cortado` con la causa agua en el mismo paso WHEN se muestra la lista THEN hay una entrada «5 vados cortados» cuya visita recorre los cinco en orden de identificador de tramo | Regla 10 | automático |
| CA-38 | GIVEN dos `camino_cortado` con la causa agua en pasos distintos WHEN se muestra la lista THEN hay dos entradas | Regla 10 | automático |
| CA-39 | GIVEN avisos críticos e informativos, activos y resueltos, de pasos distintos WHEN se ordena la lista THEN van críticos antes que informativos, activos antes que resueltos, el paso más reciente primero y, en el mismo paso, en el orden de emisión de caminos (Cortado, partido, bloqueado, rescates, isla, destino) | Regla 11 | automático |
| CA-40 | GIVEN la misma partida repetida a 1x y a 50x con el mismo registro de órdenes WHEN se compara la lista en el mismo paso THEN el orden y la agrupación son idénticos | Regla 11 (determinismo) | automático (doble) |
| **Visita y teclas** | | | |
| CA-41 | GIVEN una lista con tres entradas WHEN se pulsa Tab cuatro veces THEN la cámara falsa recibe peticiones al punto de vista de la primera, la segunda, la tercera y de nuevo la primera | Regla 17 | automático |
| CA-42 | GIVEN que se ha pulsado Tab dos veces y aparece una entrada nueva WHEN se pulsa Tab THEN la petición va a la primera entrada de la lista nueva | Regla 17; caso límite | automático |
| CA-43 | GIVEN la herramienta de caminos con un plano con problemas WHEN se pulsa Tab THEN actúa «siguiente problema» y no se visita ningún aviso; WHEN se pulsa Mayús+Tab THEN se visita el siguiente aviso de la colonia | Regla 17; `interfaz/camara-y-controles`, regla 15 | automático |
| CA-43a | GIVEN una lista con dos entradas y sin herramienta abierta WHEN se pulsa Mayús+Tab tres veces THEN se visitan la primera, la segunda y de nuevo la primera, igual que con Tab (no hay «anterior») | Regla 17; pregunta 6 (decisión 2026-11-26) | automático |
| CA-44 | GIVEN una lista vacía WHEN se pulsa Tab THEN no hay petición a la cámara y un mensaje dice «no hay avisos» | Regla 17 | automático |
| CA-45 | GIVEN una pausa automática causada por dos avisos WHEN se pulsa Ctrl+Tab tres veces THEN se visitan el primero, el segundo y de nuevo el primero, sin pasar por los demás avisos de la lista | Regla 17; `partida/tiempo`, requisitos de interfaz | automático (diferido: Ctrl+Tab pendiente en cámara y controles) |
| CA-46 | GIVEN un aviso nuevo WHEN el jugador lo visita con cualquier vía THEN deja de estar «nuevo» y su vida en la lista no cambia | Regla 9 | automático |
| CA-47 | GIVEN un aviso de isla causado por la obra 12, que después se cancela WHEN se visita THEN la vista va al punto guardado al aparecer y el texto dice «obra cancelada» | Regla 9; caso límite | automático |
| CA-48 | GIVEN una isla sin causa con sitios en (10, 10), (12, 10) y (20, 10) WHEN aparece THEN su punto de vista es (12, 10) | F3 (ejemplo) | automático |
| CA-49 | GIVEN una isla sin causa en forma de media luna cuyo centro de masas cae fuera de ella WHEN aparece THEN su punto de vista es un sitio de la isla; con dos sitios a la misma distancia, el de menor índice | F3 | automático |
| CA-50 | GIVEN una isla del agua WHEN aparece THEN su punto de vista es el sitio intransitable por el agua más cercano a la isla (el que da caminos) | Regla 6; `logistica/caminos`, regla 8 | automático |
| CA-51 | GIVEN un `rescate_fallido` de dos colonos, uno de los cuales muere WHEN se visita dos veces THEN las dos visitas van al colono vivo | Caso límite | automático |
| **Marcas en el mundo** | | | |
| CA-52 | GIVEN una isla con 4 colonos atrapados, sin herramienta abierta, con la vista lejana y de noche WHEN se mira THEN se ven el contorno grueso discontinuo con «isla · 4 atrapados» y, de cerca, el icono «atrapado» sobre los 4; nada depende del color (se comprueba en escala de grises) | Regla 14; requisitos visuales | captura |
| CA-53 | GIVEN una isla y, en la misma vista, el plano de un camino con una parte Ajustada WHEN se mira THEN el contorno de isla y la silueta de Ajustada no se confunden (grosor, etiqueta) | Requisitos visuales | captura |
| CA-54 | GIVEN una isla que deja de serlo en el paso k WHEN se mira tras el paso k THEN no hay contorno ni iconos «atrapado», aunque su aviso siga en la lista como resuelto | Reglas 12, 14 | automático + captura |
| CA-55 | GIVEN un vado Cortado que aísla 3 colonos WHEN se mira THEN se ve la señal de Cortado, no hay contorno de isla y ninguno de los 3 lleva el icono «atrapado» | Regla 14; pregunta 5 (decisión 2026-11-26) | automático + captura |
| CA-56 | GIVEN un destino inalcanzable WHEN se mira sin herramienta y de lejos THEN se ve «nadie llega» sobre él; al dejar de estar inalcanzable, desaparece | Regla 16 | captura |
| CA-57 | GIVEN un colono sin salida tras un rescate fallido WHEN se mira THEN lleva el icono «atrapado» con «sin salida» y no hay contorno de isla | Regla 15 | captura |
| CA-58 | GIVEN cualquier marca de esta especificación o el pulso de llegada WHEN se graba a 60 fps THEN ningún elemento destella más de 3 veces por segundo | Requisitos visuales | captura |
| **Interfaz** | | | |
| CA-59 | GIVEN 2 avisos críticos activos y 5 informativos en la lista WHEN la lista está plegada THEN se lee «2 críticos · 5 avisos» con texto | Requisitos de interfaz | automático + captura |
| CA-60 | GIVEN un aviso informativo nuevo WHEN aparece THEN destaca su entrada y el contador durante `destaque_nuevo_s`, sin abrir la lista, sin mover la cámara y sin sonido de crítico | Requisitos de interfaz; D31 | automático + captura |
| CA-61 | GIVEN un aviso crítico nuevo WHEN aparece THEN se anuncia junto a los controles de tiempo con su texto y un sonido; con tres críticos en el mismo paso, un solo sonido | Requisitos de interfaz y sonoros | automático + captura |
| CA-62 | GIVEN la lista y el historial WHEN se cambia el idioma THEN todos los textos, también los que llevan números, salen traducidos | Requisitos de interfaz | automático |
| **Interacción con dependencias** | | | |
| CA-63 | GIVEN la partida de `logistica/caminos` CA-53v (rescate fallido sin isla) WHEN corre THEN hay un aviso `rescate_fallido` crítico y ningún aviso de isla | Regla 6; `logistica/caminos`, regla 8 | automático |
| CA-64 | GIVEN un tramo de terraformación bajo agua durante `dias_atasco_aviso` + 1 días WHEN caminos y terraformación publican THEN hay un solo `obra_parada` por encargo y causa, informativo, cuya visita lleva al tramo parado de menor identificador | Regla 6; `mundo/terraformacion`, regla 15 | automático |
| CA-65 | GIVEN tres órdenes rechazadas en el mismo paso WHEN `partida/tiempo` publica su aviso THEN la lista tiene una sola entrada informativa cuya visita recorre las tres en orden de aplicación | Regla 6; `partida/tiempo`, regla 8 | automático |
| CA-66 | GIVEN una crecida que pone en Inundado sitios con un acopio WHEN hidrología publica el estado THEN aparece una `inundacion` crítica que se entrega a tiempo, con la vista en el acopio; GIVEN una que solo cubre terreno THEN es informativa, no se entrega a tiempo y su vista va al sitio de menor índice | Regla 6; pregunta 3 (decisión 2026-11-26) | automático |
| CA-66a | GIVEN una `inundacion` avisada en primavera y ya Cerrada WHEN en la misma primavera hidrología publica Inundado en un conjunto de sitios que comparte uno con ella y cubre un camino THEN no hay aparición, ni entrada en la lista, ni entrega a tiempo; GIVEN un conjunto que no comparte ningún sitio THEN es una aparición nueva | Regla 13; pregunta 4 (decisión 2026-11-26) | automático |
| CA-66b | GIVEN la inundación avisada en primavera del CA-66a WHEN en verano se inundan de nuevo los mismos sitios THEN es una aparición nueva (la lista de inundaciones avisadas se borra al cambiar de estación) | Regla 13; Cadencias | automático |
| CA-66c | GIVEN una `inundacion` activa e informativa (solo terreno) WHEN el agua sube y cubre un camino THEN el aviso se actualiza, no hay aparición nueva y no se entrega a tiempo | Regla 21 | automático |
| CA-67 | GIVEN la caída del caudal que corta un tramo del cauce, o una presa del jugador que lo corta WHEN hidrología publica el estado THEN no aparece ningún aviso (ni de cauce cortado ni de charca o lago) | Regla 1; pregunta 4 (decisión 2026-11-26) | automático |
| CA-67a | GIVEN una obra confirmada cuyo plano tenía efectos seguros (una pasarela que se perderá, agua que entrará con la apertura, un acopio que corta un camino) WHEN la obra los ejecuta THEN no aparece ningún aviso propio de esos efectos; solo los avisos de estado del catálogo que resulten (por ejemplo `camino_partido` o `inundacion`) | Visión general; pregunta 9 (decisión 2026-11-26) | automático |
| CA-68 | GIVEN una partida de 60 días de juego con semilla fija y avisos de todos los tipos del MVP WHEN se repite dos veces THEN las apariciones, fines, entregas a tiempo e historial son idénticos | Reglas 11, 13, 21 (determinismo) | soak |
