---
titulo: Pruebas — Generación del mapa
sistema: mundo/generacion-del-mapa
estado: borrador
fecha: 2026-11-21
relacionados:
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
---

# Pruebas — Generación del mapa

Los nombres entre comillas invertidas son parámetros de `data/` (ver la especificación). Los criterios sobre 100 semillas usan una lista fija de semillas, para que sean reproducibles.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN semilla "valle-1", 4 km y los mismos datos WHEN se genera dos veces THEN el hash de altura, sustrato, plantas y punto de inicio es idéntico | Regla 1 | automático |
| CA-02 | GIVEN dos semillas distintas WHEN se generan THEN los hashes difieren | Regla 1 | automático |
| CA-03 | GIVEN 100 semillas WHEN se generan THEN en todas el río entra por un borde, sale por el opuesto y pasa a ≤ `distancia_cauce_centro_max_m` del centro | Regla 2 | automático |
| CA-04 | GIVEN 100 semillas WHEN se generan THEN cada par de puntos consecutivos del cauce cumple F2 | F2 | automático |
| CA-05 | GIVEN un perfil transversal por el punto de inicio WHEN se recorre desde el cauce hacia fuera THEN el sustrato sigue el orden grava → limo y arena → terraza → pedregoso → roca, con `niveles_terraza` escalones en la orilla del inicio | Reglas 3 y 5 | automático |
| CA-06 | GIVEN un valle generado WHEN se lee el sustrato THEN cada punto tiene exactamente uno de los 5 sustratos | Regla 5 | automático |
| CA-07 | GIVEN 100 semillas WHEN se generan THEN hay un meandro abandonado conectado al cauce a ≤ `distancia_charca_inicio_max_m` del inicio | Regla 4 | automático |
| CA-08 | GIVEN 100 semillas WHEN se generan THEN hay un afloramiento de roca a ≤ `distancia_afloramiento_inicio_max_m` del inicio, en cualquier orilla | Regla 6, caso límite de la otra orilla | automático |
| CA-09 | GIVEN el punto de inicio WHEN se mide THEN la pendiente (F1) dentro de `radio_inicio_llano_m` es < `pendiente_inicio_max_grados` y la distancia al centro es ≤ `distancia_inicio_centro_max_m` | Regla 7, F1 | automático |
| CA-10 | GIVEN el punto de inicio WHEN se mide THEN h_inicio ≥ h_cauce_cercano + `altura_terraza_inicio_min_m`; un rellano justo en el límite se acepta | F3 | automático |
| CA-11 | GIVEN el contrato de especies en `data/` WHEN se genera THEN cada planta es de una especie viable en su sitio, las de arranque están dentro de `radio_vegetacion_arranque_m` y no pasan de `plantas_arranque`, y la densidad dispersa es `xerofilas_dispersas_por_ha` ± 20 % | Regla 8 | automático |
| CA-12 | GIVEN datos que hacen imposible una garantía (p. ej. `distancia_inicio_centro_max_m` = 0) WHEN se genera THEN se agotan `reintentos_max` y se devuelve el error de semilla no válida, sin mapa | Regla 9, caso límite de reintentos agotados | automático |
| CA-13 | GIVEN una semilla que falla el primer intento WHEN se genera dos veces THEN da el mismo valle | Regla 9 (reintento determinista) | automático |
| CA-14 | GIVEN dos rellanos válidos a distinta distancia del centro WHEN se elige el inicio THEN se elige el más cercano; con empate, el primero en el orden de recorrido fijo | Caso límite de varios rellanos | automático |
| CA-15 | GIVEN un rellano candidato atravesado por una rambla WHEN se elige el inicio THEN no se elige | Caso límite de la rambla | automático |
| CA-16 | GIVEN las semillas "  valle-1 " y "valle-1" WHEN se generan THEN dan el mismo valle | Caso límite de la semilla | automático |
| CA-17 | GIVEN un tamaño distinto de 4000 m en el MVP WHEN se crea la partida THEN se rechaza | Caso límite del tamaño | automático |
| CA-18 | GIVEN un mod que cambia `ramblas_laterales` WHEN se genera con la misma semilla THEN el valle es distinto del original, y con el mismo mod, idéntico entre ejecuciones | Caso límite de los mods | automático |
| CA-19 | GIVEN un valle generado WHEN `agua/hidrologia` termina el asentamiento THEN el cauce lleva agua continua de borde a borde y la charca inicial tiene agua visible | Regla 10, interacción con hidrología | automático |
| CA-20 | GIVEN un valle de 4 km WHEN se genera con el asentamiento del agua THEN tarda ≤ 60 s en el equipo de referencia | Pendiente de arquitectura (objetivo del usuario) | automático |
| CA-21 | GIVEN la vista general al empezar WHEN el usuario revisa la captura THEN se distinguen sin paneles el hilo de agua dentro del lecho, las terrazas, los meandros, los afloramientos y la mancha verde de arranque | Requisitos visuales y sonoros | captura |

Fuera de esta lista: que el generador no se vuelva a ejecutar al cargar una partida depende del ADR de guardado.
