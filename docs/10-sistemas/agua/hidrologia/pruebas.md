---
titulo: Pruebas — Hidrología
sistema: agua/hidrologia
estado: borrador
fecha: 2026-11-21
relacionados:
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md
---

# Pruebas — Hidrología

Los nombres entre comillas invertidas son parámetros de `data/` (ver la especificación). Agua y suelo se comprueban con tolerancia, no con igualdad exacta, salvo el hash en el mismo equipo (CA-18).

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN agua en una pendiente sin obstáculos WHEN pasa el tiempo THEN acaba en el punto más bajo y su superficie nunca sube | Regla 1 | automático |
| CA-02 | GIVEN un año simulado WHEN se suman los flujos THEN entradas − salidas = cambio del agua guardada (superficie, suelo y acuífero) ± 0,1 % | Conservación de masa (reglas 2 a 11) | automático |
| CA-03 | GIVEN una semilla WHEN se generan los tipos de año THEN el año 1 es normal, un verano seco da Q_entrada = 0 y la secuencia se repite con la misma semilla | F1, regla 2 | automático |
| CA-04 | GIVEN 1000 años sorteados WHEN se recorren THEN nunca hay más de `max_anios_secos_seguidos` años secos seguidos | Caso límite de años secos | automático |
| CA-05 | GIVEN una depresión que se llena WHEN el volumen supera su capacidad THEN desborda por su punto más bajo; y solo se ve como charca si la profundidad es ≥ `profundidad_visible_min_m` | Regla 5 | automático |
| CA-06 | GIVEN H = 100 WHEN llega agua THEN I = 0; y con el mismo agua disponible, la infiltración sigue el orden grava > arena > limo > arcilla > roca | F2, regla 6 | automático |
| CA-07 | GIVEN W' > W_max WHEN se calcula el día THEN el exceso percola y H queda entre 0 y 100; y unos datos con `retencion_mm` < 5 se rechazan al validar los datos | F3 | automático |
| CA-08 | GIVEN H = 0 WHEN se calcula la evaporación THEN E_suelo = 0; y con sombra 0,8 y cobertura 1, E ≥ 0,2 × ET0 | F4 | automático |
| CA-09 | GIVEN un acuífero lleno y más percolación WHEN se calcula el día THEN el exceso pasa a escorrentía; y con k = 0,01 y V = 100.000 m³ la descarga es de 1.000 m³/día | F5 | automático |
| CA-10 | GIVEN el mismo valle con las laderas a cobertura 0,6 frente a 0 durante 3 años WHEN llega un verano seco THEN el caudal base aguas abajo es mayor en el escenario con vegetación | Pilar 1 (F2 y F5) | automático |
| CA-11 | GIVEN agua permanente WHEN pasan 30 días THEN los sitios a ≤ `alcance_humedad_lateral_m` tienen H > `humedad_seco_max`, y los que están a 3 veces esa distancia, no | Regla 6 | automático |
| CA-12 | GIVEN una zanja más baja que el cauce WHEN se excava THEN el flujo la sigue; y una depresión creada se llena y forma charca | Regla 13, caso límite de la depresión | automático |
| CA-13 | GIVEN un dique que corta el cauce WHEN pasa el tiempo THEN el nivel aguas arriba sube hasta desbordar por el punto más bajo | Caso límite del dique | automático |
| CA-14 | GIVEN peticiones mayores que el agua disponible WHEN se extrae THEN se entrega lo que hay; y con dos peticiones, cada una recibe la misma fracción de lo que pidió | Regla 10, caso límite del reparto | automático |
| CA-15 | GIVEN agua que llega a un borde que no es el de salida WHEN pasa el tiempo THEN no sale del mapa | Regla 11 | automático |
| CA-16 | GIVEN 100 semillas WHEN se simula la crecida ordinaria THEN el agua sube ≤ `altura_terraza_inicio_min_m` sobre el cauce junto al punto de inicio | F6, contrato con generación | automático |
| CA-17 | GIVEN un valle generado WHEN termina el asentamiento THEN ha terminado por estabilidad o por `dias_max_asentamiento`, y el arroyo y la charca se ven | Regla 14 | automático |
| CA-18 | GIVEN la misma semilla y las mismas órdenes WHEN se simula 1 año dos veces en el mismo equipo THEN el hash del agua es idéntico | Regla 15 | automático |
| CA-19 | GIVEN la misma partida a velocidad x1 y x4 WHEN se simula 1 año THEN el estado del agua coincide dentro de la tolerancia | Regla 15, caso límite de la velocidad | automático |
| CA-20 | GIVEN 10 años sin colonos WHEN se ejecuta /soak-test THEN no hay deriva de masa ni valores inválidos, y el cauce se corta y se recupera según el tipo de año | Soak | soak |
| CA-21 | GIVEN capturas en primavera y en un verano seco WHEN el usuario las revisa THEN se distinguen el suelo húmedo del seco, la franja de barro de la charca y el cauce cortado | Requisitos visuales y sonoros | captura |
| CA-22 | GIVEN una crecida extraordinaria WHEN sube el agua THEN los sitios afectados pasan a Inundado, y vuelven a Con agua o Húmedo cuando baja | Estados y transiciones | automático |
