---
titulo: Pruebas — Recursos y materiales
sistema: produccion/recursos-y-materiales
estado: borrador
fecha: 2026-11-26
relacionados: [./especificacion.md]
---

# Pruebas — Recursos y materiales

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN un recurso en `data/` con unidad «toneladas» WHEN arranca el juego THEN la validación lo rechaza con un error que nombra el recurso y el campo | Regla 2, 3 | automático |
| CA-02 | GIVEN un recurso con `masa_por_unidad_kg` = 0 WHEN arranca THEN se rechaza; con 0,001, se acepta | Regla 2 (frontera) | automático |
| CA-03 | GIVEN una especie que da `roble_tablon`, un ID que no existe WHEN arranca THEN se rechaza nombrando la especie y el ID | Regla 2 | automático |
| CA-04 | GIVEN un mod que define `madera` WHEN arranca THEN se rechaza por ID duplicado | Regla 1; Casos límite (datos) | automático |
| CA-05 | GIVEN unos datos que piden 2,5 de un recurso en piezas WHEN arranca THEN se rechaza | Regla 3; Casos límite | automático |
| CA-06 | GIVEN un acopio vacío WHEN se suman 0,1 m³ de piedra 10 000 veces y se restan 0,1 m³ 10 000 veces THEN queda exactamente 0 | Regla 3 (cantidades exactas) | automático |
| CA-07 | GIVEN un acopio con 3 m³ de tierra de limo con suelo WHEN entran 2 m³ de limo con suelo y 1 m³ de limo sin suelo THEN hay dos lotes, de 5 m³ y de 1 m³ | Regla 4 | automático |
| CA-08 | GIVEN un recurso de prueba con un atributo continuo y dos lotes (3 con valor 4, 1 con valor 8) WHEN se juntan THEN el valor es 5 y Σ q·a = 20 antes y después | F1 | automático |
| CA-09 | GIVEN dos lotes que suman 0 WHEN se juntan THEN no existe ningún lote y no se lanza ningún error | F1; Casos límite | automático |
| CA-10 | GIVEN el catálogo del MVP WHEN se consulta THEN existen `tierra`, `piedra`, `madera` y `lena`, en m³; `tierra` tiene `sustrato` (grava, arena, limo, arcilla) y `suelo` (con, sin); `madera` tiene la etiqueta construcción y no combustible; `lena` tiene combustible | Reglas 5, 10, 12 | automático |
| CA-11 | GIVEN unas existencias cualesquiera WHEN llega un comando que añade 5 m³ de piedra sin un origen de los de la regla 6 THEN se rechaza y las existencias no cambian | Regla 6 | automático |
| CA-12 | GIVEN la terraformación en modo de validación con un escenario de excavaciones, rellenos, muros y cancelaciones WHEN corre 100 días con una semilla fija THEN F4 cuadra exactamente en cada paso, para cada recurso | F4; Regla 6 | soak |
| CA-13 | GIVEN el acopio A con 10 m³ de piedra (3 reservados) y el acopio B con agua y 5 m³ WHEN se consultan las existencias THEN E = 15, E_libre = 12, E_reservable = 7 | F3; Regla 7 | automático |
| CA-14 | GIVEN 4 m³ de madera en tránsito, 2 en una obra y 1 en un montón suelto, y 0 en almacenamientos WHEN se consulta E(madera) THEN es 0, y F4 cuenta los 7 m³ | Regla 7; F4 | automático |
| CA-15 | GIVEN 7 m³ de piedra reservables WHEN un consumidor pide reservar 8 THEN nunca hay más de 7 reservados y E_reservable no baja de 0 | Regla 8; Casos límite | automático |
| CA-16 | GIVEN 7 m³ reservables y dos consumidores que piden 5 cada uno en el mismo paso WHEN se procesa el paso dos veces con la misma semilla THEN las dos veces se atiende primero el mismo, según el orden total de comandos, y el segundo ve 2 | Casos límite; Regla 14 | automático |
| CA-17 | GIVEN 3 m³ reservados en el acopio A WHEN se cancela la reserva THEN vuelven a libres en A, no en otro acopio | Regla 8 | automático |
| CA-18 | GIVEN una planta retirada sin almacenamiento con sitio WHEN termina la retirada THEN en su celda hay un montón con la madera y la leña que fija la lista de especies, E no cambia y un colono cruza esa celda sin desvío | Reglas 9 y 10 | automático |
| CA-19 | GIVEN un montón con 1 m³ de leña WHEN se producen 0,5 m³ de madera en esa celda THEN hay un solo montón con los dos recursos | Casos límite (montones) | automático |
| CA-20 | GIVEN un montón en la huella de un encargo de excavación y ningún almacenamiento con sitio WHEN el tramo va a cambiar esa celda THEN antes el montón queda en la celda libre más cercana fuera de la huella, con las mismas cantidades | Casos límite (montones) | automático |
| CA-21 | GIVEN un montón con una lámina de agua ≥ `profundidad_visible_min_m` + `histeresis_bajo_agua_m` WHEN transporte intenta recogerlo THEN no lo recoge; cuando la lámina baja de `profundidad_visible_min_m`, sí | Casos límite (montones) | automático |
| CA-22 | GIVEN un acopio con reservas que pasa a con agua WHEN se pide una reserva nueva THEN no toma nada de ese acopio y las reservas anteriores se mantienen | Casos límite (almacenamientos) | automático |
| CA-23 | GIVEN un proceso en `data/` con entrada `lena` y salida `madera` WHEN arranca THEN se rechaza | Regla 10 | automático |
| CA-24 | GIVEN un recurso de prueba con vida útil de 2 días que caduca a `residuo_prueba` WHEN pasan 2 días de juego THEN hay 0 del recurso y la misma cantidad de `residuo_prueba` (F4 cuadra) | Regla 11 | automático |
| CA-25 | GIVEN un tramo que corta 3 m³ de roca WHEN termina THEN aparecen 3 m³ de `piedra` y 0 de `tierra` | Regla 12; interacción con terraformación | automático |
| CA-26 | GIVEN 5 m³ de madera reservables y una pasarela de caminos que pide la madera de su F5 WHEN se construye THEN E(madera) baja exactamente en lo que da esa F5 y F4 cuadra | Interacción con caminos | automático |
| CA-27 | GIVEN 2 m³ de piedra y 0 m³ de leña WHEN se calcula la masa THEN 5200 kg y 0 kg | F2 | automático |
| CA-28 | GIVEN la misma semilla y los mismos comandos WHEN se ejecuta dos veces THEN el hash de existencias, reservas y montones es idéntico | Regla 14 | automático |
| CA-29 | GIVEN montones de madera, leña, piedra y tierra (limo y grava) de 0,5, 5 y 20 m³ WHEN se capturan desde la cámara normal THEN se distingue cada recurso y cada sustrato, y el tamaño crece por escalones | Requisitos visuales | captura |
| CA-30 | GIVEN existencias con lo reservado y un acopio con agua WHEN se abre el panel de existencias THEN se ven el total, lo libre y lo reservado por recurso y por variante, y lo no disponible indicado con texto | Requisitos de interfaz | captura |
