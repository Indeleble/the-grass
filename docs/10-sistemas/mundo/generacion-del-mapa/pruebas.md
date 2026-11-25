---
titulo: Pruebas — Generación del mapa
sistema: mundo/generacion-del-mapa
estado: borrador
fecha: 2026-11-25
relacionados:
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
---

# Pruebas — Generación del mapa

Convenciones:
- Los nombres entre comillas invertidas son parámetros de `data/` (ver la especificación).
- **Lista fija de semillas:** los criterios "sobre las semillas de prueba" usan una lista fija de 100 semillas guardada junto a los tests, siempre la misma. El barrido largo usa otra lista fija de 1000.
- **Garantías:** el conjunto de comprobaciones de CA-03 a CA-12 se agrupa en una sola función de comprobación que usan los criterios de semillas y el barrido.
- **Tolerancia:** las comparaciones de altura usan una tolerancia ε declarada en el test (propuesta: 1 × 10⁻⁴ m, unas seis veces la resolución de float32 a 150 m; 1 × 10⁻⁶ m no es representable a esa altura) hasta que el ADR fije la resolución vertical. Los casos de frontera exacta usan alturas representables sin error (múltiplos de 0,25 m) en mapas de prueba construidos a mano.
- **Pendiente de una zona:** la mayor F1 entre puntos vecinos de la zona, con la vecindad que fije el ADR.
- **Tipos:** Lógica (automático), Integración (automático, con otro sistema o su doble), Datos (validación al arrancar), Benchmark/soak (fuera de la suite normal) y Captura (revisión del usuario).

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo |
|----|--------------------------------|--------------------------------------|------|
| CA-01 | GIVEN semilla "valle-1", 4 km y los mismos datos WHEN se genera dos veces en el mismo equipo THEN el hash de todo lo que expone la generación (altura, estratos, forma del valle, mapa estático del agua, afloramientos, plantas, punto de inicio y registro de correcciones) es idéntico | Regla 1 | Lógica |
| CA-02 | GIVEN las semillas de prueba WHEN se generan THEN sus 100 hashes son distintos entre sí | Regla 1 | Lógica |
| CA-03a | GIVEN las semillas de prueba WHEN se generan THEN el punto de entrada y el de salida del río están en bordes opuestos | Regla 2 | Lógica |
| CA-03b | GIVEN las semillas de prueba WHEN se generan THEN la menor distancia del centro del mapa a una celda del cauce es ≤ `distancia_cauce_centro_max_m` | Regla 2 | Lógica |
| CA-03c | GIVEN las semillas de prueba WHEN se generan THEN la entrada y la salida están a ≥ `distancia_esquina_rio_min_m` de las esquinas, y los primeros y últimos `tramo_recto_borde_rio_m` del cauce son rectos y perpendiculares al borde (con la tolerancia de la rejilla del ADR) | Regla 2 | Lógica |
| CA-03d | GIVEN las semillas de prueba WHEN se generan THEN la longitud del cauce es ≤ `sinuosidad_max` × la distancia en línea recta entre la entrada y la salida, y ninguna celda del cauce toca otra de un tramo no consecutivo | Regla 2, caso límite del cauce que se acerca a sí mismo | Lógica |
| CA-03e | GIVEN `distancia_cauce_centro_max_m` = 0 WHEN se genera THEN el cauce pasa a menos de media diagonal de celda del punto central del mapa (la rejilla puede no tener celda central) | Regla 2 | Lógica |
| CA-04a | GIVEN las semillas de prueba WHEN se recorre el fondo del cauce de la entrada a la salida THEN cada par consecutivo cumple F2 con `pendiente_cauce_min` (con ε) | F2 | Lógica |
| CA-04b | GIVEN `pendiente_cauce_min` = 0,0002 y, en otra ejecución, 0,005 WHEN se genera THEN se cumple CA-04a | F2, extremos | Lógica |
| CA-04c | GIVEN las semillas de prueba WHEN se recorre cada rambla desde su cabecera THEN cada par consecutivo cumple F2 con `pendiente_rambla_min` y la última celda toca el lecho seco | F2, regla 4 | Lógica |
| CA-05a | GIVEN las semillas de prueba WHEN se recorre, desde el cauce y hacia cada orilla, la perpendicular al cauce que pasa por el punto de inicio, ignorando las celdas de meandro, charca, rambla y afloramiento, y quitando repeticiones seguidas THEN la secuencia de formas del valle es una subsecuencia ordenada de [cauce, lecho seco, llanura, terraza 1 … terraza N, ladera, meseta] | Reglas 3 y 4 | Lógica |
| CA-05b | GIVEN la misma perpendicular, en la orilla del punto de inicio WHEN se cuentan los niveles de terraza distintos THEN son exactamente `niveles_terraza` | Regla 3 | Lógica |
| CA-05c | GIVEN cada terraza k de las semillas de prueba WHEN se mide su altura en el borde superior de su escarpe, dentro de la zona del rellano, sobre el cauce más cercano (regla 3; P4, elección del usuario, 2026-11-25) THEN es `altura_llanura_sobre_cauce_m` + k × `altura_escalon_terraza_m` (con ε) | Regla 3 (elección del usuario, 2026-11-25) | Lógica |
| CA-05d | GIVEN cada terraza de las semillas de prueba WHEN se mide THEN la pendiente de su superficie es ≤ `pendiente_terraza_max_grados`; en cada celda de su superficie, fuera del escarpe, hay un vecino más bajo hacia el escarpe con F1 ≥ `pendiente_drenaje_min_grados` (mínimo punto a punto, F1 «Uso»: un solo par de celdas empinado no basta); y la pendiente de su escarpe (mayor F1 de la zona) está entre `pendiente_escarpe_min_grados` y `pendiente_natural_max_grados` | Regla 3, requisitos visuales (borde marcado) | Lógica |
| CA-06a | GIVEN un valle generado WHEN se lee cada punto THEN su capa y su fondo son cada uno uno de los 5 sustratos del proyecto | Regla 6 | Lógica |
| CA-06b | GIVEN un valle generado WHEN se lee cada punto THEN el par (capa, fondo) coincide con la fila de la tabla de la regla 6 de su forma del valle; en la llanura, la capa es arena a ≤ `ancho_franja_arena_m` del lecho seco y limo más allá | Regla 6 | Lógica |
| CA-06c | GIVEN un mapa de prueba con una celda que es a la vez rambla y llanura, y otra que es meandro y lecho seco WHEN se asigna la forma del valle THEN gana la primera de la lista de prioridad de la regla 6 (rambla; meandro) | Regla 6, prioridad entre formas | Lógica |
| CA-06d | GIVEN un valle generado WHEN se lee la columna de un punto de tierra THEN la capa mide `espesor_capa_m` de espesor vertical y lleva suelo, y el fondo no tiene límite y no lleva suelo | Regla 6, contrato con terraformación | Lógica |
| CA-06e | GIVEN un valle generado WHEN se lee la columna de un punto de roca THEN es un único estrato de roca, sin suelo y sin límite | Regla 6 | Lógica |
| CA-07a | GIVEN las semillas de prueba WHEN se generan THEN existe la charca inicial y su celda más cercana al punto de inicio está a ≤ `distancia_charca_inicio_max_m` de él | Regla 3 | Lógica |
| CA-07b | GIVEN las semillas de prueba WHEN se mide la charca THEN su fondo está `profundidad_charca_m` por debajo del fondo del cauce en la conexión (con ε), y la conexión tiene el ancho y el fondo del cauce | Regla 3 | Lógica |
| CA-07c | GIVEN `meandros_abandonados` = 0, 2 y 5 en tres ejecuciones WHEN se genera THEN hay exactamente ese número de meandros abandonados, además de la charca, y ninguno toca el cauce | Regla 4 | Lógica |
| CA-08a | GIVEN las semillas de prueba WHEN se generan THEN existe un afloramiento en una ladera, en cualquier orilla, con volumen ≥ `volumen_afloramiento_inicio_min_m3` y alguna celda a ≤ `distancia_afloramiento_inicio_max_m` del punto de inicio | Regla 3, caso límite de la otra orilla | Lógica |
| CA-08b | GIVEN las semillas de prueba WHEN se cuentan los afloramientos THEN su número es round(`afloramientos_por_km2` × la superficie de laderas y colinas en km²) (redondeo al entero más cercano), están solo en laderas y colinas y el volumen de cada uno está entre `volumen_afloramiento_min_m3` y `volumen_afloramiento_max_m3` | Regla 4 | Lógica |
| CA-08c | GIVEN un afloramiento WHEN se mide su volumen THEN es el volumen de roca por encima de la superficie que tendría el terreno sin él | Regla 4 (definición de afloramiento) | Lógica |
| CA-09a | GIVEN las semillas de prueba WHEN se mide el rellano THEN su pendiente máxima (F1 de la zona) es ≤ `pendiente_inicio_max_grados`; en cada celda del rellano hay un vecino más bajo hacia el escarpe con F1 ≥ `pendiente_drenaje_min_grados` (mínimo punto a punto, F1 «Uso»; elección del usuario, 2026-11-25); y el rellano con la franja de fundido del remate está dentro de la primera terraza | Regla 3, F1 | Lógica |
| CA-09b | GIVEN las semillas de prueba WHEN se mide THEN la distancia del punto de inicio al centro es ≤ `distancia_inicio_centro_max_m` | Regla 3, F4 (V1) | Lógica |
| CA-09c | GIVEN `radio_inicio_llano_m` = 30 y, en otra ejecución, 150 (con el resto de datos compatibles) WHEN se genera THEN se cumplen CA-09a y CA-09b | Regla 3, extremos | Lógica |
| CA-10a | GIVEN las semillas de prueba WHEN se mide THEN h_rellano_min ≥ h_cauce_cercano + `altura_terraza_inicio_min_m` (con ε) | F3 | Lógica |
| CA-10b | GIVEN un mapa de prueba con alturas en múltiplos de 0,25 m y el punto más bajo del rellano exactamente a h_cauce_cercano + `altura_terraza_inicio_min_m` WHEN se comprueba F3 THEN se acepta | F3, frontera | Lógica |
| CA-11a | GIVEN el contrato de especies en `data/` WHEN se genera THEN cada planta es de una especie viable en su sitio según el contrato | Regla 8 | Lógica |
| CA-11b | GIVEN las semillas de prueba WHEN se generan THEN cada planta de arranque está a ≤ `radio_vegetacion_arranque_m` de la unión de los dos discos, centrados en el punto de inicio y en la charca (elección del usuario, 2026-11-25) | Regla 8 | Lógica |
| CA-11c | GIVEN las semillas de prueba WHEN se suman las plantas de arranque THEN la suma de su madera por planta (la de la lista de especies; la leña no cuenta, elección del usuario, 2026-11-25) es ≥ `madera_arranque_min_m3`, su número es ≤ `plantas_arranque_max` y su densidad en la zona de arranque (unión de los dos discos, en hectáreas) es ≤ `densidad_arranque_max_por_ha`; el recuento se detiene al alcanzar la madera mínima | Regla 8 | Lógica |
| CA-11d | GIVEN las semillas de prueba WHEN se cuentan las plantas dispersas sobre la superficie con alguna especie viable fuera de la zona de arranque THEN el recuento es round(`xerofilas_dispersas_por_ha` × hectáreas viables) ± 20 % cuando ese recuento es ≥ 100 (densidad esperada, elección del usuario, 2026-11-25) | Regla 8 | Lógica |
| CA-11e | GIVEN `xerofilas_dispersas_por_ha` = 0 WHEN se genera THEN no hay plantas dispersas | Regla 8, extremo | Lógica |
| CA-11f | GIVEN un contrato sin ninguna especie viable sobre roca WHEN se genera THEN no hay plantas sobre roca y la generación termina en Listo | Caso límite de vegetación sin especie viable | Lógica |
| CA-11g | GIVEN las semillas de prueba WHEN se miden las plantas de ribera THEN cada una está a ≤ `ancho_ribera_m` del agua permanente (cauce o charca), ninguna se justifica solo por una rambla o un meandro, y su densidad en la franja de ribera está dentro del ±20 % de `densidad_ribera_por_ha` (elección del usuario, 2026-11-25) | Regla 8 (ribera, D24, D10) | Lógica |
| CA-12a | GIVEN las semillas de prueba WHEN se generan THEN el mapa estático del agua contiene el cauce del río, las ramblas, los meandros y la charca; las celdas del cauce del río son las del cauce de `ancho_cauce_m`, no las del lecho seco; y cada celda del cauce tiene celdas de orilla fuera de él a los dos lados | Regla 7 | Lógica |
| CA-12b | GIVEN las semillas de prueba WHEN se generan THEN los puntos de entrada y de salida son las celdas del borde que ocupa el cauce, y están en el mapa estático del agua | Regla 7 | Lógica |
| CA-12c | GIVEN las semillas de prueba WHEN se mide el ancho del cauce perpendicular a su eje en cada celda THEN es `ancho_cauce_m` (con la tolerancia de la rejilla del ADR), y el de cada rambla es ≤ `ancho_rambla_max_m` | Reglas 2 y 4 | Lógica |
| CA-12d | GIVEN las semillas de prueba WHEN se miden las orillas del cauce THEN en cada celda, hasta `separacion_nodos_min_m` a cada lado, la pendiente es ≤ `pendiente_orilla_cruce_max_grados`; y cada rambla tiene un tramo de ≥ `tramo_cruce_min_m` que cumple lo mismo | Reglas 2 y 4, garantía de cruce de caminos | Lógica |
| CA-12e | GIVEN las semillas de prueba WHEN se busca, fuera de las piezas, una depresión sin salida THEN solo existen los meandros abandonados y la charca | Regla 5 (drenaje) | Lógica |
| CA-12f | GIVEN las semillas de prueba WHEN se mide toda superficie de tierra THEN su pendiente es ≤ `pendiente_natural_max_grados` | Reglas 4 y 5 (pendientes), contrato con terraformación | Lógica |
| CA-12g | GIVEN las semillas de prueba WHEN se buscan rutas a pie entre celdas con pasos de pendiente ≤ `pendiente_max_transitable_grados` THEN desde el rellano se llega al cauce, a la charca y al pie del afloramiento de inicio | Regla 3 (accesos) | Lógica |
| CA-12h | GIVEN las semillas de prueba WHEN se generan THEN ninguna celda de rambla está a menos de `distancia_rambla_rellano_min_m` del borde de la franja de fundido del rellano, y hay `ramblas_laterales` ramblas | Regla 4, caso límite de la rambla | Lógica |
| CA-13a | GIVEN un relieve de prueba que deja una contrapendiente junto al borde de la franja del cauce, un bulto junto al rellano y una hondonada sin salida (uno por test) WHEN se ejecuta el remate THEN el registro tiene la corrección esperada, ninguna celda de pieza cambia y se cumplen las garantías | Regla 5 | Lógica |
| CA-13b | GIVEN el relieve de prueba de CA-13a WHEN se ejecuta el remate dos veces THEN las correcciones y el valle son idénticos | Regla 5 (determinista) | Lógica |
| CA-13c | GIVEN un relieve de prueba con una ladera de tierra de 30° WHEN se ejecuta el remate THEN esas celdas pasan a roca sin cambiar su altura | Regla 5 (pendientes) | Lógica |
| CA-13d | GIVEN un relieve de prueba con una corrección WHEN se ejecuta el remate THEN ninguna celda a más de `ancho_fundido_remate_m` de una pieza cambia por el fundido, y ninguna celda de la pieza (el rellano incluido) cambia | Regla 5 (fundido) | Lógica |
| CA-13e | GIVEN un relieve de prueba con una meseta por encima de `altura_max_m` WHEN se recorta el relieve libre THEN ninguna celda queda por encima de `altura_max_m`, ninguna pieza cambia y el registro anota el recorte | Regla 4 (recorte a altura máxima) | Lógica |
| CA-14 | GIVEN un mapa de prueba simétrico con dos candidatos a inicio a la misma distancia del centro WHEN se elige el punto de inicio THEN gana el de menor distancia exacta en metros y, si empatan, el de menor fila y después menor columna, contadas desde la esquina fija de la rejilla (elección del usuario, 2026-11-25) | Regla 3, caso límite del empate | Lógica |
| CA-15a | GIVEN las semillas "  valle-1 " y "valle-1" WHEN se generan THEN dan el mismo valle | Regla 1, caso límite de la semilla | Lógica |
| CA-15b | GIVEN las semillas "valle-1" y "Valle-1", y "valle-1" y "valle 1" WHEN se generan THEN cada par da valles distintos | Regla 1 | Lógica |
| CA-16 | GIVEN un tamaño de 3999, 4001, 0 y 8000 m en el MVP (uno por test) WHEN se crea la partida THEN se rechaza | Caso límite del tamaño | Lógica |
| CA-17a | GIVEN un mod que pone `ramblas_laterales` = 7 WHEN se genera con la misma semilla THEN hay 7 ramblas, y dos ejecuciones con el mod dan el mismo hash | Caso límite de los mods | Lógica |
| CA-17b | GIVEN dos ejecuciones con la misma semilla que solo cambian `xerofilas_dispersas_por_ha` WHEN se generan THEN la altura, los estratos y el mapa estático del agua son idénticos | Regla 10 (fases que no cambian las anteriores) | Lógica |
| CA-18a | GIVEN una generación WHEN termina THEN pasó por Sin generar, Esqueleto, Relieve, Remate, Estratos y vegetación, Asentando agua y Listo, en ese orden y sin saltarse ninguno | Estados | Lógica |
| CA-18b | GIVEN un valle en Listo WHEN se pide generar de nuevo sobre él THEN se rechaza y el valle no cambia | Estados | Lógica |
| CA-18c | GIVEN una generación en Relieve WHEN el jugador cancela THEN pasa a Cancelado y no queda ningún dato del valle | Estados, caso límite de la cancelación | Lógica |
| CA-19a | GIVEN un valle generado y un doble de hidrología con el caudal de primavera fijo WHEN termina el asentamiento THEN cada celda del cauce del río tiene una profundidad de agua ≥ `profundidad_visible_min_m` (de `agua/hidrologia`) | Regla 9, interacción con hidrología | Integración |
| CA-19b | GIVEN lo mismo que CA-19a WHEN termina el asentamiento THEN todas las celdas de la charca inicial tienen profundidad ≥ `profundidad_visible_min_m` (de `agua/hidrologia`) | Regla 3 (charca), regla 9 | Integración |
| CA-19c | GIVEN un doble de hidrología que nunca se estabiliza WHEN se genera THEN el asentamiento termina a `dias_max_asentamiento` y la generación pasa a Listo | Regla 9, caso límite del agua | Integración |
| CA-20 | GIVEN cada restricción V1 a V19 de F4 (un test por restricción) WHEN arranca el juego con datos que la cumplen justo con igualdad THEN se aceptan, salvo en V6, donde la igualdad se rechaza y el caso justo es `pendiente_natural_max_grados` en el paso representable inmediatamente inferior al talud (elección del usuario, 2026-11-25); y con datos que la incumplen por el valor mínimo representable, se rechazan con un error que identifica la restricción y los parámetros con sus valores, sin llegar a generar | F4, caso límite de parámetros incompatibles | Datos |
| CA-21 | GIVEN cada parámetro de la tabla (un test por parámetro) WHEN arranca el juego con un valor fuera de su rango seguro (por ejemplo `niveles_terraza` = 0 o 4, `pendiente_cauce_min` = 0) THEN se rechaza con un error que nombra el parámetro | Parámetros | Datos |
| CA-22 | GIVEN los datos por defecto y la lista fija de 1000 semillas WHEN se generan todas THEN ninguna lanza una excepción, todas terminan en Listo y todas pasan la función de garantías; si una falla, el informe guarda su semilla | "Nunca falla" | Soak |
| CA-23 | GIVEN la matriz de extremos (cada parámetro en su mínimo y su máximo, con el resto en valores compatibles) y 10 semillas fijas por combinación WHEN se generan THEN todas pasan la función de garantías | "Nunca falla", F4 | Soak |
| CA-24 | GIVEN un valle de 4 km en el equipo de referencia (provisional: gama media) WHEN se mide la mediana de 5 generaciones, por fases (generación, remate, asentamiento) THEN el total es ≤ 60 s | Pendiente de arquitectura (objetivo del usuario) | Benchmark |
| CA-25 | GIVEN las tomas fijas de abajo WHEN el usuario revisa cada captura THEN marca sí en cada elemento de su lista | Requisitos visuales y sonoros | Captura |
| CA-26 | GIVEN una semilla con correcciones de fundido en el registro WHEN se mide la franja de fundido THEN la pendiente máxima entre vecinos de sus celdas de tierra no supera `pendiente_natural_max_grados` (las celdas marcadas como roca por la regla 5.3 quedan fuera), y su detalle fino (diferencia de altura con el terreno suavizado) es > ε en al menos una celda; y el usuario revisa la captura de esa zona y no ve un corte ni una mancha lisa | Regla 5 (fundido), requisitos visuales | Lógica + captura |

**Tomas fijas de CA-25** (semillas "valle-1", "valle-2" y "valle-3"; 1920 × 1080; rotación 0°; la luz por defecto):

| Toma | Cámara | Lista de comprobación |
|---|---|---|
| A | Pivote en el punto de inicio, `distancia_inicial_m` e `inclinacion_inicial_grados` de `interfaz/camara-y-controles` | Hilo de agua dentro del lecho; rellano; charca; mancha verde de arranque; escarpe de la primera terraza |
| B | Pivote en el punto de inicio, a `distancia_lectura_hilo_m` | Hilo de agua; terrazas como escalones; meandros secos con grietas; afloramiento de inicio con facetas |
| C | Pivote en el centro del mapa, a `distancia_max_m` (F4 de cámara) | Lecho de grava; llanura; laderas; mesetas de roca. El hilo de agua no se exige |

Fuera de esta lista: que el generador no se vuelva a ejecutar al cargar una partida depende del ADR de guardado. Que la crecida ordinaria no supere `altura_terraza_inicio_min_m` (contrato de F3) se prueba en `agua/hidrologia`.
