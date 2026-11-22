---
titulo: Pruebas — Terraformación
sistema: mundo/terraformacion
estado: borrador
fecha: 2026-11-21
relacionados:
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/agua/hidrologia/pruebas.md
---

# Pruebas — Terraformación

Los nombres entre comillas invertidas son parámetros de `data/` (ver la especificación). Mientras `construccion/obras` no exista, los criterios se prueban en el modo de validación, que aplica los tramos directamente.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN un encargo de allanar WHEN termina THEN toda el área está a la altura objetivo (± tolerancia de celda) | Regla 1 | automático |
| CA-02 | GIVEN encargos de excavar, elevar y una zanja lineal WHEN terminan THEN el terreno coincide con el plano, taludes incluidos | Reglas 1 y 8 | automático |
| CA-03 | GIVEN un encargo en estado Plano WHEN pasa el tiempo THEN el terreno no cambia | Regla 2 | automático |
| CA-04 | GIVEN un tramo que termina WHEN se aplica THEN su altura cambia de una vez y `agua/hidrologia` recibe el cambio en el mismo paso | Regla 3, interacción con hidrología | automático |
| CA-05 | GIVEN cualquier secuencia de encargos WHEN se suman los volúmenes THEN tierra excavada = rellenada + en acopios + en tránsito, exacto | Regla 4, F2 | automático |
| CA-06 | GIVEN un encargo cuyo corte en tierra es ≥ su relleno WHEN se ejecuta THEN no pide tierra de fuera | Regla 4 | automático |
| CA-07 | GIVEN un relleno sin tierra disponible WHEN le toca THEN el tramo queda en "esperando tierra" y reanuda al llegar la tierra; nunca rellena sin tierra | Regla 4, caso límite sin tierra | automático |
| CA-08 | GIVEN una llanura con capa de 1 m de limo sobre grava WHEN se excava 1,5 m THEN aflora grava; y rellenar con tierra de limo deja una capa de limo | Reglas 5 y 6 | automático |
| CA-09 | GIVEN tierra con una propiedad de suelo provisional WHEN se mueve THEN el destino la conserva y el origen queda con el fondo | Regla 6 | automático |
| CA-10 | GIVEN un corte en roca WHEN termina THEN produce piedra = V_corte_roca, cuesta `factor_trabajo_roca` veces más trabajo, y la piedra no se acepta como relleno | Regla 7, F2, F3 | automático |
| CA-11 | GIVEN un borde de 2 m en limo sin muro WHEN se calcula el talud THEN mide 4,3 m (± 0,1); y en roca, 0 | F4 | automático |
| CA-12 | GIVEN un muro de piedra WHEN sostiene 3 m THEN es válido; con 4 m, el plano añade talud encima; y el material es área × `material_muro_por_m2` | F5, caso límite del muro | automático |
| CA-13 | GIVEN un encargo de terrazas terminado WHEN se inspecciona el mundo THEN solo hay alturas, sustrato, suelo y muros (ningún objeto "terraza"); y con la misma lluvia, un escalón plano con muro retiene más humedad que la ladera sin tocar | Regla 10, interacción con hidrología | automático |
| CA-14 | GIVEN un encargo bajo un edificio o dentro de `margen_borde_rio_m` WHEN se intenta confirmar THEN no se puede; y uno sobre un camino lo borra en sus tramos | Regla 11 | automático |
| CA-15 | GIVEN un encargo en curso WHEN se dibuja otro que se solapa THEN no se puede confirmar | Caso límite del solape | automático |
| CA-16 | GIVEN un tramo en ejecución WHEN hidrología marca agua visible en él THEN pasa a Inundado y reanuda al bajar el agua | Estados del tramo | automático |
| CA-17 | GIVEN un encargo cancelado a medias WHEN se cancela THEN los tramos terminados se quedan y la tierra en camino llega al acopio | Regla 12, caso límite de la cancelación | automático |
| CA-18 | GIVEN plantas en el área WHEN se dibuja el plano THEN las cuenta; y al ejecutarse dejan el producto de `data/` | Regla 13 | automático |
| CA-19 | GIVEN 100 m³ de tierra con `horas_excavar_m3` = 2 WHEN se calcula el trabajo THEN es de 200 h | F3 | automático |
| CA-20 | GIVEN una zanja que une un meandro abandonado con el cauce WHEN termina su último tramo THEN el agua corre hacia el meandro, y no antes | Interacción con hidrología (momento de la Fantasía) | automático |
| CA-21 | GIVEN el mismo estado y los mismos comandos WHEN se ejecutan dos veces THEN el terreno resultante tiene el mismo hash | Regla 14 | automático |
| CA-22 | GIVEN un encargo con corte, relleno y talud WHEN el usuario revisa la captura THEN se distinguen sin depender del color; y se ven la grava que aflora y los acopios | Requisitos visuales y sonoros | captura |
| CA-23 | GIVEN un encargo con la altura objetivo igual a la actual WHEN se confirma THEN el trabajo es 0 y pasa a Terminado | Caso límite del encargo nulo | automático |
| CA-24 | GIVEN un encargo cuya área está a 51 m de la entrada del río y cuyo talud llega a 49 m (`margen_borde_rio_m` = 50) WHEN se intenta confirmar THEN no se puede, porque la huella incluye el talud | Regla 8 (huella), regla 11 | automático |
| CA-25 | GIVEN un plano inclinado en limo (25°) WHEN su superficie tiene 25,01° THEN esa parte no es construible; con 25,00°, sí; y una ladera natural de 30° que el encargo no toca no cuenta | Regla 8 | automático |
| CA-26 | GIVEN un lote de terraza con encargos adyacentes WHEN se valida THEN no hay solape entre ellos; cada muro se ejecuta antes que el corte y el relleno de al lado; y cancelar uno cancela el lote | Regla 10 | automático |
