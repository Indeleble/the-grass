---
titulo: Pruebas — Obras hidráulicas
sistema: agua/obras-hidraulicas
estado: borrador
fecha: 2026-11-30
relacionados: [./especificacion.md]
---

# Pruebas — Obras hidráulicas

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|----|--------------------------------|-------|------|
| CA-01 | GIVEN una acequia terminada en 10 caras WHEN se lee el terreno THEN ninguna celda cambió de cota y cada cara tiene `ancho` y `solera` | Regla 2 | automático |
| CA-02 | GIVEN un tramo de acequia que termina en el paso n WHEN llega el paso n+1 THEN `ChannelEdits` lo lleva en la fase 1; en n no hay canal | Regla 2 | automático |
| CA-03 | GIVEN terreno llano, pendiente 0,003, profundidad 0,3, L = 2 WHEN se traza THEN la solera baja 0,006 por cara | Regla 3, F1 | automático |
| CA-04 | GIVEN terreno que sube 0,5 m en 4 caras WHEN se traza THEN la solera no sube y la profundidad crece; V sale de F1 | F1 | automático |
| CA-05 | GIVEN un corte que supera `profundidad_max_acequia_m` WHEN se traza THEN el tramo se rechaza y los anteriores se conservan | Regla 3 | automático |
| CA-06 | GIVEN una celda con acequia WHEN terraformación pide cambiar su columna THEN se rechaza; tras demoler, se acepta | Regla 3, caso 5 | automático |
| CA-07 | GIVEN una celda con edificio o camino de tierra WHEN se traza una acequia por ella THEN se rechaza; sobre una pasarela, el agua pasa por debajo | Reglas 3 y 10 | automático |
| CA-08 | GIVEN V_excavado de un tramo WHEN termina THEN aparece un montón suelto de ese volumen junto al tramo (conservación) | Regla 4 | automático |
| CA-09 | GIVEN un tramo con agua visible WHEN se intenta construir THEN espera, y reanuda al bajar de `profundidad_visible_min_m` | Regla 5 | automático |
| CA-10 | GIVEN una acequia con solera bajo la superficie del río WHEN termina el último tramo THEN entra agua y llega al final; con la solera por encima, no entra | Reglas 2 y 3, casos 1 y 4 | automático (gemela) |
| CA-11 | GIVEN una compuerta WHEN se pone en 0, media y 1 THEN el ancho efectivo es 0, `ancho × apertura_media` y `ancho`, desde el paso siguiente | Regla 6, F2 | automático |
| CA-12 | GIVEN una compuerta cerrada con agua aguas arriba WHEN pasan pasos THEN el agua se acumula y, al rebasar, sigue por las celdas; el balance es 0 | Caso 7 | automático |
| CA-13 | GIVEN un pozo terminado y V/V_max ≥ `nivel_pozo_seco_frac` WHEN se pide agua THEN se sirve hasta `extraccion_max_pozo_m3_dia × factor_calendario` | Regla 7, F3 | automático |
| CA-14 | GIVEN V/V_max < `nivel_pozo_seco_frac` WHEN se pide agua THEN no se sirve nada; el pozo vuelve a dar tras superar `nivel_pozo_seco_frac` + `histeresis_pozo_frac` | Reglas 7, estados | automático |
| CA-15 | GIVEN 4 pozos en un tramo y V insuficiente WHEN piden THEN se sirven por identificador, V no baja de 0 y la suma servida es igual a lo retirado de V | Caso 9, F3 | automático |
| CA-16 | GIVEN el mismo agua retirada de un pozo y devuelta WHEN el que la devuelve no es el que la retiró THEN el saldo es 0 y no aporta (regla 12 de hidrología) | Regla 7 | automático |
| CA-17 | GIVEN una acequia que toma del río WHEN llega el verano con cauce cortado THEN no entra agua y no hay aviso | Caso 4 | automático |
| CA-18 | GIVEN h = 2 m, η = 0,3, P = 60 W WHEN opera un shaduf THEN Q = mín(`Q_cubo`, 9,2·10⁻⁴ m³/s) | F4 | automático |
| CA-19 | GIVEN h > `altura_max_shaduf_m` WHEN se opera THEN Q = 0 | F4 | automático |
| CA-20 | GIVEN la descarga de un shaduf en la celda de arranque de una acequia más alta WHEN opera un colono THEN el agua sube a mano y la acequia la lleva por gravedad | Regla 8 | automático |
| CA-21 | GIVEN toma sin lámina visible, o sin operador, o de noche WHEN pasa un paso THEN el shaduf no mueve agua ni da aviso | Regla 8, casos 11 y 12 | automático |
| CA-22 | GIVEN k = `factor_calendario` WHEN opera un colono un día de juego THEN mueve k veces el volumen por día natural | Regla 14 | automático |
| CA-23 | GIVEN la misma semilla y las mismas órdenes WHEN se repite la partida con cualquier velocidad THEN el hash es igual | Caso 17 | soak |
| CA-24 | GIVEN guardar y cargar con canales, aperturas y tramos a medias WHEN se continúa THEN el hash es igual | Caso 13 | automático |
| CA-25 | GIVEN un mod con una acequia de ancho > celda WHEN se carga THEN la validación lo rechaza nombrando el parámetro | Caso 15 | automático |
| CA-26 | GIVEN un muro de terraformación con una acequia bajo su coronación y compuerta WHEN se abre THEN el embalse se vacía por el conducto (si el solver lo admite) | Regla 13 | automático |
| CA-27 | GIVEN una acequia terminada WHEN se captura THEN se ve el surco, el montón de tierra y el agua en movimiento; sin etiquetas | Requisitos visuales | captura |
| CA-28 | GIVEN la herramienta de trazado activa WHEN se mueve el ratón THEN muestra el perfil de solera y desaparece al terminar | Reglas 3, interfaz | captura |
