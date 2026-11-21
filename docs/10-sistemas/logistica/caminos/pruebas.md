---
titulo: Pruebas — Caminos
sistema: logistica/caminos
estado: borrador
fecha: 2026-11-21
relacionados:
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
  - docs/10-sistemas/agua/hidrologia/pruebas.md
---

# Pruebas — Caminos

Los nombres entre comillas invertidas son parámetros de `data/` (ver la especificación). Mientras `construccion/obras` no exista, los criterios se prueban en el modo de validación, que aplica los tramos directamente.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN un camino que cruza otro WHEN se confirma THEN se crea un nodo X; si solo lo toca, un nodo T; y la altura del nodo existente manda | Regla 1, caso límite del cruce a distinta altura | automático |
| CA-02 | GIVEN dos clics en modo recto WHEN se dibuja THEN el tramo es una recta entre ellos | Regla 2 | automático |
| CA-03 | GIVEN una curva tangente WHEN se dibuja THEN la dirección en la unión con el tramo anterior difiere menos de 1° y el radio es ≥ `radio_curva_min_m` | Regla 2 | automático |
| CA-04 | GIVEN una curva de tres puntos WHEN se dibuja THEN pasa por el inicio y el final, y su forma la controla el punto intermedio | Regla 2 | automático |
| CA-05 | GIVEN un trazado a mano alzada WHEN se suelta THEN queda suavizado y sin curvas más cerradas que el radio mínimo | Regla 2, caso límite del radio | automático |
| CA-06 | GIVEN "seguir el terreno" en una ladera con un tramo más empinado que `pendiente_max_grados` WHEN se dibuja THEN solo ese tramo se marca como no construible, y el ajuste lateral no pasa de `ajuste_transversal_max_m` | Regla 3, caso límite del tramo parcial | automático |
| CA-07 | GIVEN rasante fija, también en curva WHEN se dibuja THEN la pendiente es constante a lo largo del tramo (± tolerancia) y se crean los encargos de terraformación necesarios | Regla 4, F2 | automático |
| CA-08 | GIVEN un límite de 8° en un tramo de 50 m WHEN el clic queda más alto THEN la diferencia de altura se ajusta a 7,0 m | F3 | automático |
| CA-09 | GIVEN un camino confirmado WHEN se construye THEN avanza desde el origen; en cada tramo, la terraformación va antes que la superficie; y las plantas se retiran con su producto | Regla 5 | automático |
| CA-10 | GIVEN 5 pasos al día con `decaimiento_uso_dia` = 0,05 y `umbral_sendero` = 100 WHEN pasan los días THEN aparece un sendero; sin uso, se borra por debajo de `umbral_borrado_sendero`; y con un uso que oscila cerca de un umbral no parpadea | Regla 6, F4 | automático |
| CA-11 | GIVEN los ejemplos de F1 WHEN se calcula la velocidad THEN dan 0,89 y 0,44 m/s (± 0,01); el barro multiplica por `factor_barro`; un vado de ≤ `profundidad_vadeable_max_m` por `factor_vado`; y con más agua, 0 | F1, regla 7 | automático |
| CA-12 | GIVEN la función de Tobler normalizada WHEN se evalúa THEN vale 1 en llano y es máxima en una bajada del 5 % | F1 | automático |
| CA-13 | GIVEN una crecida que cubre un vado o una pasarela WHEN sube el agua THEN el tramo pasa a Cortado, y vuelve a Construido al bajar | Regla 8, estados | automático |
| CA-14 | GIVEN una pasarela sobre el cauce WHEN se simula un mes THEN el caudal aguas abajo es igual con ella que sin ella | Regla 8, interacción con hidrología | automático |
| CA-15 | GIVEN un camino en rasante fija que cruza agua corriente WHEN se confirma THEN no se encarga relleno sobre el agua: ese tramo es vado o pasarela | Caso límite del agua corriente | automático |
| CA-16 | GIVEN un camino de tierra WHEN llueve THEN la infiltración del sitio es `factor_infiltracion_camino` (0,5) veces la del mismo sitio sin camino | Regla 9, interacción con hidrología F2 | automático |
| CA-17 | GIVEN un camino construido WHEN se mueve un nodo, se divide o se borra un segmento THEN el resto no se rehace; y al desmantelar quedan el desgaste y la terraformación hecha | Regla 10, caso límite del desmantelado | automático |
| CA-18 | GIVEN una obra de terraformación sobre un tramo WHEN termina THEN el tramo pasa a Borrado y la red queda partida, con los nodos sueltos | Regla 11, caso límite del borrado | automático |
| CA-19 | GIVEN un tramo que se solapa con otro sin nodos comunes WHEN se intenta confirmar THEN no se puede; y un límite del jugador mayor que el máximo del tipo usa el del tipo | Casos límite del solape y del límite | automático |
| CA-20 | GIVEN el mismo estado y los mismos comandos WHEN se ejecutan dos veces THEN la red y el desgaste resultantes son idénticos | Regla 13 | automático |
| CA-21 | GIVEN un sendero, un cruce en X y una curva WHEN el usuario revisa la captura THEN el sendero se ve como desgaste con piedras en los bordes, y no hay huecos, solapes ni saltos | Requisitos visuales y sonoros | captura |
| CA-22 | GIVEN un camino de tierra WHEN el usuario revisa la captura THEN tiene bordes irregulares y no parece una banda geométrica | Requisitos visuales y sonoros | captura |
