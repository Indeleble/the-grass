---
titulo: Pruebas — Guardado y carga
sistema: partida/guardado
estado: borrador
fecha: 2026-12-03
relacionados: [./especificacion.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/10-sistemas/partida/opciones-y-mods/pruebas.md]
---

# Pruebas — Guardado y carga

Fase: **MVP** = parte imprescindible; **VS** = Vertical slice. La verificación del formato, la continuidad y la corrupción es de ADR-0012 (criterios 1 a 11) y los diálogos de mods y de rechazo, de las pruebas de `opciones-y-mods`; aquí solo se prueba lo que ve el jugador.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak | Fase |
|----|--------------------------------|--------------------------------------|-----------------------------------|------|
| CA-01 | GIVEN una partida en curso sin herramienta ni selección WHEN se pulsa Esc THEN se abre el menú de pausa con sus ocho entradas, el foco en «Continuar» y el tiempo En pausa; al cerrarlo sigue En pausa | Regla 1 | captura | MVP |
| CA-02 | GIVEN ninguna partida guardada WHEN se abre «Cargar partida» desde el menú principal THEN la lista dice «No hay partidas guardadas» | Regla 2 | captura | MVP |
| CA-03 | GIVEN una partida con 12 guardados manuales WHEN se guarda otro con nombre nuevo THEN hay 13 entradas y ninguna se ha sustituido | Regla 3 | automático | MVP |
| CA-04 | GIVEN una partida sin guardado actual WHEN se pulsa Ctrl+S THEN se abre «Guardar como…» y no se escribe nada hasta aceptar | Reglas 6 y 7; caso 6 | automático | MVP |
| CA-05 | GIVEN una partida con guardado actual WHEN se avanza y se pulsa Ctrl+S THEN ese archivo se sustituye sin ningún diálogo y la lista no gana entradas | Regla 7 | automático | MVP |
| CA-06 | GIVEN semilla «k7Fp2mQx», año 3, verano, día 4 WHEN se abre «Guardar como…» THEN el nombre propuesto es «k7Fp2mQx — año 3, verano, día 4» y está seleccionado; con una semilla de 64 caracteres el sufijo se conserva entero y el total no pasa de `nombre_guardado_max_caracteres` | Regla 8; F1 | automático | MVP |
| CA-07 | GIVEN un nombre vacío o de espacios WHEN se pulsa «Guardar» THEN no se guarda y se repone la propuesta con el foco en el campo | Regla 8 | automático | MVP |
| CA-08 | GIVEN un guardado manual «A» distinto del actual WHEN se guarda como « a » THEN se pide «Sustituir» una vez; «Cancelar» no cambia «A». Con el nombre del guardado actual no se pregunta | Regla 8 | automático | MVP |
| CA-09 | GIVEN una orden dada en pausa WHEN se guarda, se carga y se reanuda THEN la orden se aplica en el primer paso y el hash coincide con el de la partida sin guardar | Reglas 9 y 20; caso 1 | automático | MVP |
| CA-10 | GIVEN la misma semilla y órdenes WHEN una ejecución guarda varias veces (manual y automático) y otra no THEN el hash de estado final es idéntico | Visión general; F2 | soak | MVP |
| CA-11 | GIVEN un plano de trazado sin confirmar WHEN se guarda y se carga THEN el plano no existe y no hubo ningún aviso al guardar | Regla 9; caso 16 | automático | MVP |
| CA-12 | GIVEN un guardado correcto WHEN termina THEN se ve «Partida guardada» durante `confirmacion_guardado_s` y no aparece diálogo | Regla 10 | captura | MVP |
| CA-13 | GIVEN un guardado en curso WHEN se piden dos manuales y toca un automático THEN solo hay un manual en espera (el último), el automático se salta y nunca hay dos escrituras a la vez | Regla 11; caso 5 | automático | VS |
| CA-14 | GIVEN una partida con guardado actual WHEN se elige «Guardar y salir al menú» THEN guarda, vuelve al menú y no pregunta nada más; sin guardado actual pide el nombre, y «Cancelar» deja la partida abierta | Regla 12 | automático | MVP |
| CA-15 | GIVEN intervalo 1 día y mínimo 300 s WHEN a 1x cambia el día 600 s después del último automático THEN se hace uno sin pausar; WHEN el cambio ocurre a los 12 s THEN no se hace, y se hace en el primer cambio de día tras los 300 s; WHEN se carga una partida THEN días y segundos se cuentan desde la carga | Regla 13; F2; caso 15 | automático (reloj inyectado) | MVP |
| CA-16 | GIVEN 3 automáticos de los días 4, 5 y 6 WHEN se escribe el del día 7 THEN quedan 5, 6 y 7; los de otra partida y los manuales no cambian | Regla 14; F3 | automático | MVP |
| CA-17 | GIVEN la opción «Guardado automático» desactivada WHEN cambian muchos días THEN no se escribe ninguno y los existentes siguen; el valor se conserva en otra partida | Regla 15 | automático | MVP |
| CA-18 | GIVEN una partida en pausa o cargando WHEN pasa tiempo real, o una Terminada WHEN corren más días tras el mínimo de segundos, THEN no hay automáticos; si el día cambia en el paso de la extinción tampoco | Regla 16; caso 3 | automático | MVP |
| CA-19 | GIVEN una partida recién guardada o recién cargada WHEN se abre el menú de pausa, se mueve la cámara, se cambia de velocidad en pausa sin que corra ningún paso o se cambia una opción, y se elige «Salir al menú», THEN sale sin preguntar; tras un paso o una orden a la simulación sí pregunta; una recién creada sin guardar también | Reglas 17 y 18 | automático | MVP |
| CA-20 | GIVEN una partida cuyo único guardado posterior al último paso es automático WHEN se sale THEN pregunta | Regla 17 | automático | MVP |
| CA-21 | GIVEN una partida con cambios WHEN se cierra la ventana THEN aparece el diálogo con «Cancelar» (foco), «Guardar y salir» y «Salir sin guardar»; durante la creación o una carga se cierra sin preguntar | Regla 18 | captura | MVP |
| CA-22 | GIVEN una partida con cambios WHEN se pulsa «Crear» una partida nueva y se elige «Guardar y crear» THEN primero guarda y solo si termina bien empieza la creación | Regla 19 | automático | MVP |
| CA-23 | GIVEN el tiempo Detenido WHEN se pulsa Esc o Ctrl+S THEN no se abre menú ni se guarda | Regla 21; caso 17 | automático | MVP |
| CA-24 | GIVEN una partida Terminada, observando, cuyo guardado actual es anterior al final WHEN se pulsa «Guardar» THEN se abre «Guardar como…»; el guardado nuevo lleva «Terminada» y al cargarlo se ve el panel de final en pausa | Regla 22; caso 6 | automático | MVP |
| CA-25 | GIVEN varios guardados de distintas partidas WHEN se abre la lista THEN van del archivo más reciente al más antiguo y cada uno muestra nombre, marcas, semilla, tamaño, fecha de juego, población, fecha real, versión y mods, leídos sin cargar la partida | Regla 23; Parámetros (metadatos) | automático + captura | MVP |
| CA-26 | GIVEN un guardado con un mod no instalado WHEN se abre su detalle THEN se ve su ID, versión y orden, sin marcas ni valoraciones | Regla 23 | captura | VS |
| CA-27 | GIVEN una partida con cambios WHEN se elige «Cargar» THEN se pregunta una vez; «Guardar y cargar» no se ofrece si la entrada es el guardado actual | Reglas 19 y 23 | automático | MVP |
| CA-28 | GIVEN un guardado válido con avisos en la lista y en el historial WHEN se carga THEN se ven las fases sin porcentaje ni cancelar y la partida queda En pausa a 1x con la fecha y la cámara guardadas, sin capa activa, con la misma lista e historial y sin ninguna aparición nueva | Regla 23; regla 20 | captura + automático | MVP |
| CA-29 | GIVEN una entrada WHEN se borra THEN se pide una confirmación con su nombre y foco en «Cancelar»; si era el guardado actual, la partida pasa a Con cambios y «Guardar» la recrea sin preguntar | Regla 23; caso 8 | automático | MVP |
| CA-30 | GIVEN un archivo con la cabecera ilegible WHEN se abre la lista THEN aparece como «Archivo dañado», se puede borrar, y al intentar cargarlo sale el rechazo sin tocar la partida en curso | Reglas 23 y 25 | automático | MVP |
| CA-31 | GIVEN los metadatos dañados y el resto sano WHEN se lista y se carga THEN la entrada muestra el nombre de archivo y «sin datos», la partida carga sin guardado actual y los automáticos que escriba no borran ese archivo | Caso 14; F3 | automático | MVP |
| CA-32 | GIVEN un disco sin espacio (flujo de destino que falla) WHEN se guarda a mano THEN sale el diálogo con la causa, «Cerrar» y «Reintentar»; el guardado anterior carga con el mismo hash, no se borra ningún archivo y la partida sigue Con cambios | Regla 24; caso 11 | automático | MVP |
| CA-33 | GIVEN un fallo al «Guardar y salir», «Guardar y crear» o «Guardar y cargar» WHEN se cierra el diálogo THEN la partida sigue abierta y la acción dependiente no ocurre | Regla 24 | automático | MVP |
| CA-34 | GIVEN un fallo del automático WHEN ocurre THEN no hay diálogo ni pausa ni aviso del mundo; el mensaje fijo se queda hasta cerrarlo o hasta un guardado correcto, y los automáticos anteriores siguen | Regla 24; caso 11 | automático | MVP |
| CA-35 | GIVEN un archivo borrado desde fuera con la lista abierta, o uno de una versión anterior no admitida WHEN se intenta cargar THEN sale su mensaje propio, se vuelve a la lista y la partida en curso no cambia | Regla 25 | automático | MVP |
| CA-36 | GIVEN la escritura interrumpida a la mitad WHEN se vuelve a arrancar THEN el guardado anterior carga y el archivo a medias no aparece | Caso 10 | automático | MVP |
| CA-37 | GIVEN unos datos de prueba con `autoguardado_ranuras` = 2 WHEN se escribe el tercer automático THEN quedan 2; GIVEN un parámetro de la tabla fuera de su rango WHEN arranca THEN la validación lo rechaza nombrándolo | Parámetros | automático | MVP |
| CA-38 | GIVEN los menús, la lista y los diálogos WHEN se usan solo con teclado y con «Reducir movimiento», en la paleta por defecto y en la de alto contraste, THEN todo se alcanza, el foco se ve, el texto es ≥ `texto_min_px`, el contraste es ≥ 4,5:1 (alto contraste: `contraste_texto_alto_min`) y el indicador no se anima | Requisitos visuales y de interfaz | captura | MVP |
| CA-39 | GIVEN el guardado en segundo plano a 50x en la máquina de medición, mapa de 4 km, WHEN la partida sigue mientras escribe THEN el archivo contiene el estado de la frontera y la parada de la simulación está dentro del presupuesto de ADR-0012 («Rendimiento») | Caso 2; Partes aplazadas | automático (medición) | VS |
| CA-40 | GIVEN un guardado con la sección de presentación dañada WHEN se carga THEN entra con la cámara por defecto, la lista de avisos tiene los vivos como visitados, el historial está vacío y el hash de estado coincide | Caso 13 | automático | MVP |
| CA-41 | GIVEN un guardado manual y automáticos de la misma partida WHEN se escriben más automáticos y se guarda a mano THEN ningún tipo sustituye al otro y solo los automáticos llevan la marca «Automático» | Regla 4 | automático | MVP |
| CA-42 | GIVEN dos guardados manuales con el mismo nombre visible (copia externa) WHEN se guarda con ese nombre y se acepta «Sustituir» THEN solo cambia el de fecha más reciente | Caso 9 | automático | MVP |
| CA-43 | GIVEN una partida Terminada con cambios WHEN se elige «Salir al menú» (panel o menú de pausa) THEN sale un solo diálogo, el de pantallas regla 14, con «Guardar y salir»; si «Guardar y salir» abre «Guardar como…» y se cancela, no sale | Reglas 9, 18, 19 y 22 | automático | MVP |

## Notas
- Las pruebas con reloj real (F2) usan un reloj inyectado en la presentación.
- Los fallos de disco se simulan con un destino que lanza al escribir; no hace falta llenar un disco.
