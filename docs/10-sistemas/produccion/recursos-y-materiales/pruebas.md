---
titulo: Pruebas — Recursos y materiales
sistema: produccion/recursos-y-materiales
estado: borrador
fecha: 2026-11-26
relacionados: [./especificacion.md, ./revisiones.md]
---

# Pruebas — Recursos y materiales

Los criterios propios se comprueban solo con recursos y dobles de prueba que emiten los comandos y eventos de los demás sistemas, y con datos de prueba, no con los valores de balance de `data/`. Un «almacenamiento de prueba» es un almacenamiento con su marca de disponible o no; un «grupo» es el dueño de un comprometido. Los de integración se cierran con las historias del otro sistema.

## Propios

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN un recurso en `data/` con unidad «toneladas» WHEN arranca el juego THEN la validación lo rechaza con un error que nombra el recurso y el campo | Regla 2, 3 | automático |
| CA-02 | GIVEN un recurso de prueba con `masa_por_unidad_kg` = 0 o = −1 WHEN arranca THEN se rechaza; con 0,001, se acepta. Un recurso en kg con masa 2 se rechaza; con 1, se acepta | Regla 2 (fronteras) | automático |
| CA-03 | GIVEN unos datos de prueba que citan el ID `roble_tablon`, que no existe WHEN arranca THEN se rechaza nombrando el dato y el ID | Regla 2 | automático |
| CA-03b | GIVEN, cada uno por separado: una etiqueta no declarada; un atributo no declarado; `tierra` con `sustrato` = turba (no está en el catálogo de sustratos); un mod que declara la unidad «fanega» WHEN arranca THEN se rechaza cada uno nombrando el campo. Y un mod que añade un recurso nuevo con una etiqueta nueva declarada se acepta | Regla 2; Regla 4 (sustratos del catálogo); Parámetros (para el modder) | automático |
| CA-03c | GIVEN un catálogo de sustratos de prueba con un sustrato añadido por un mod WHEN arranca THEN `tierra` acepta ese sustrato como valor; la roca nunca es un valor de `sustrato` | Regla 4; Regla 12 | automático |
| CA-04 | GIVEN un mod que define `madera` WHEN arranca THEN se rechaza por ID duplicado | Regla 1; Casos límite (datos) | automático |
| CA-05 | GIVEN unos datos que piden 2,5 de un recurso de prueba en piezas WHEN arranca THEN se rechaza | Regla 3; Casos límite | automático |
| CA-06 | GIVEN un almacenamiento de prueba vacío WHEN se suman 0,1 m³ de piedra 10 000 veces y se restan 0,1 m³ 10 000 veces THEN queda exactamente 0; y 0,1 + 0,2 da exactamente 0,3. **Bloqueado por el ADR de cantidades exactas** | Regla 3 (cantidades exactas) | automático |
| CA-06b | GIVEN un almacenamiento de prueba con 0,3 m³ de piedra WHEN llega una salida de 0,5 m³ THEN se rechaza, siguen 0,3 y F4 no cambia | Regla 3 (nunca negativa); Casos límite | automático |
| CA-07 | GIVEN un almacenamiento de prueba con 3 m³ de tierra de limo con suelo WHEN entran 2 m³ de limo con suelo y 1 m³ de limo sin suelo THEN hay dos lotes, de 5 m³ y de 1 m³ | Regla 4 | automático |
| CA-07b | GIVEN 2 m³ de limo con suelo en el almacenamiento A y 2 m³ de la misma variante en B, y una carga en tránsito de 1 m³ de la misma variante WHEN se consultan los lotes THEN hay tres lotes: los de sitios distintos no se juntan | Regla 4 (sitio) | automático |
| CA-08 | GIVEN un recurso de prueba con un atributo continuo y dos lotes (3 con valor 4, 1 con valor 8) WHEN se juntan THEN el valor es 5 y Σ q·a = 20 antes y después | F1 | automático |
| CA-08b | GIVEN dos lotes (1 con valor 1, 2 con valor 0) WHEN se juntan THEN Σ q = 3 y Σ q·a = 1 exactamente, y el valor leído es 1/3 en la representación del ADR. **Bloqueado por el ADR de cantidades exactas** | F1 (exactitud) | automático |
| CA-09 | GIVEN un almacenamiento de prueba con un lote de 2 m³ WHEN se retiran 2 m³ THEN el lote ya no aparece en la consulta, sin NaN ni excepción, y el almacenamiento sigue existiendo vacío. Y un montón que se queda en 0 deja de existir | Casos límite (llega a 0); F1 (lista vacía) | automático |
| CA-10 | GIVEN el catálogo del MVP WHEN se consulta THEN existen `tierra`, `piedra`, `madera`, `lena` y `residuos_vegetales`, en m³; `tierra` tiene `sustrato` (los sustratos de generación que no son roca) y `suelo` (con, sin) y la etiqueta relleno; `piedra` y `madera`, construcción; `madera` no tiene combustible; `lena` tiene combustible; `residuos_vegetales` no tiene etiquetas; ninguno tiene deterioro | Reglas 5, 10, 11, 12 | automático |
| CA-11 | GIVEN existencias E0 WHEN llega una entrada de 5 m³ de `piedra` (i) sin tipo; (ii) con un tipo que no existe; (iii) de tipo extraído, emitida por un sistema que no es dueño de extraer piedra THEN se rechazan las tres, E = E0, las entradas acumuladas no cambian y el error nombra el comando y la causa. Lo mismo con una salida sin tipo o con una forma de devolución que no está en la lista de `data/` | Regla 6 | automático |
| CA-11b | GIVEN un escenario de validación con 10 m³ de `piedra` WHEN arranca THEN las entradas iniciales valen 10, E = 10 y F4 cuadra antes del paso 0; y una entrada de tipo inicial después del paso 0 se rechaza | Regla 6c | automático |
| CA-11c | GIVEN 1 m³ de madera consumida en una construcción de prueba WHEN su dueño emite que se demuele THEN entra 1 m³ de `madera` de tipo recuperado, nace según la regla 9 y F4 cuadra | Regla 6d; Estados (consumida → recuperada) | automático |
| CA-12 | GIVEN una secuencia de 10 000 comandos aleatorios con semilla fija (entradas iniciales antes del paso 0 y después extraídas, producidas y recuperadas; salidas, reservas, cancelaciones, compromisos, traslados con reserva, montones y entregas) WHEN se aplican THEN F4 cuadra exactamente por recurso y variante al final de cada fase, y siempre 0 ≤ E_reservable ≤ E_libre ≤ E | F4; F3 (rango); Regla 6 | automático |
| CA-13 | GIVEN el almacenamiento A con 10 m³ de piedra (3 reservados) y el almacenamiento B no disponible con 5 m³ WHEN se consultan las existencias THEN E = 15, E_libre = 12, E_reservable = 7 | F3; Regla 7 | automático |
| CA-13b | GIVEN el caso de CA-13 y 2 de los libres de A comprometidos con el grupo L WHEN se consultan THEN E_libre = 10, E_reservable = 5 para un consumidor cualquiera y 7 para uno de L | F3 (comprometido); Regla 7 | automático |
| CA-13c | GIVEN 3 m³ de tierra de limo con suelo y 2 de limo sin suelo reservables WHEN se consulta lo reservable de `tierra` sin fijar valores, de limo con suelo y de arcilla THEN 5, 3 y 0 | F3 (variantes); Casos límite (variante que no hay) | automático |
| CA-14 | GIVEN que han entrado 7 m³ de madera y no ha salido nada, y hay 4 en tránsito, 2 en una obra de prueba y 1 en un montón, y 0 en almacenamientos WHEN se consulta THEN E(madera) = 0 y F4 da 7 = 0 + 4 + 2 + 1 | Regla 7; F4 | automático |
| CA-15 | GIVEN 7 m³ de piedra reservables WHEN un consumidor de todo o nada pide 8 THEN se le conceden 0 y E_reservable sigue en 7; WHEN uno de reserva parcial pide 8 THEN se le conceden 7 y E_reservable = 0. En los dos casos la respuesta dice la cantidad concedida | Regla 8; Casos límite | automático |
| CA-16 | GIVEN 7 m³ reservables y dos consumidores de todo o nada, C1 y C2, que piden 5 en el mismo paso y la misma fase WHEN C1 va antes en el orden de la regla 14 THEN C1 recibe 5 y C2 ve 2 y recibe 0; con C2 antes, se invierte; y dos ejecuciones con el mismo orden dan lo mismo | Casos límite; Regla 14 | automático |
| CA-17 | GIVEN 3 m³ reservados en el almacenamiento A WHEN se cancela la reserva THEN vuelven a libres en A, no en otro. GIVEN 2 m³ comprometidos de L, reservados por L WHEN se cancela esa reserva THEN vuelven a comprometidos de L | Regla 8 | automático |
| CA-17b | GIVEN 2 m³ comprometidos con L WHEN un consumidor de L los reserva y, en la misma fase, otro consumidor ajeno pide 2 THEN L los recibe y el otro ve 0 de esos 2 | Regla 8 (traspaso del comprometido) | automático |
| CA-17c | GIVEN el almacenamiento A con 3 m³ reservados por C, 2 comprometidos de L y 1 libre WHEN su dueño lo vacía hacia B THEN en cada paso E_libre ≥ 0; durante el viaje, los 6 cuentan en T; al llegar, en B hay 3 reservados por C, 2 comprometidos de L y 1 libre; F4 cuadra | Regla 8 (reservas que viajan); Estados; Casos límite (almacenamientos) | automático |
| CA-17d | GIVEN 2 m³ reservados por C y entregados a una obra de prueba WHEN se consumen THEN E y R bajan 2 a la vez, E_libre no cambia y sale 2 de tipo consumido | Estados (reservada → en tránsito → en obra → consumida) | automático |
| CA-17e | GIVEN 2 m³ en una obra de prueba, de los que se ha consumido 0,5 WHEN la obra se cancela THEN 1,5 m³ pasan a tránsito hacia el almacenamiento que diga su dueño, y F4 cuadra | Estados (cancelación) | automático |
| CA-18 | GIVEN ningún almacenamiento en el sitio WHEN llega una entrada extraída de 0,3 m³ de `madera`, 0,1 de `lena` y 0,2 de `residuos_vegetales` en la celda C (fuera de cualquier huella) THEN en C hay un montón con las tres cantidades, E no cambia, S sube 0,6, F4 cuadra y C no figura como obstáculo en lo que recursos expone | Reglas 9 y 10 | automático |
| CA-18b | GIVEN un almacenamiento A con sitio en el otro extremo del mapa y ninguno en el sitio WHEN llega una entrada extraída en la celda C THEN nace como montón en C, no en A | Regla 9 (nace en su sitio) | automático |
| CA-18c | GIVEN una planta retirada en la celda C de la huella de una obra de prueba sin almacenamiento WHEN llega su producto THEN no hay montón en C: está en la celda libre más cercana fuera de la huella; con dos celdas libres a la misma distancia, en la de menor identificador | Regla 9 (excepción; celda libre) | automático |
| CA-19 | GIVEN un montón con 1 m³ de leña WHEN se producen 0,5 m³ de madera en esa celda THEN hay un solo montón con los dos recursos | Casos límite (montones) | automático |
| CA-20 | GIVEN el montón M en la celda C WHEN llega un comando de traslado de M a C′ THEN M está en C′ con las mismas cantidades, C queda sin montón y F4 cuadra; si C′ ya tenía montón, se juntan en uno | Casos límite (montones) | automático |
| CA-21 | GIVEN un montón en C y la lámina de C en esta secuencia: 0; mín + hist; mín + hist/2; mín − ε; y desde seco, mín + hist/2 (mín = `profundidad_visible_min_m`, hist = `histeresis_bajo_agua_m`, con valores de prueba) WHEN se consulta si es recogible THEN sí, no, no, sí, sí. Y mientras no es recogible, un comando de dejar algo en él se rechaza sin cambios | Casos límite (montones con agua) | automático |
| CA-21b | GIVEN un montón M en C con agua encima (no recogible) WHEN se produce algo en C THEN va a la celda libre más cercana, M no cambia | Casos límite (montones con agua) | automático |
| CA-22 | GIVEN el almacenamiento A no disponible con 5 libres y 2 reservados por C, y B disponible con 2 libres WHEN un consumidor de reserva parcial pide 4 THEN recibe 2, todos de B, y la reserva de C en A sigue igual | Casos límite (almacenamientos); Regla 7 | automático |
| CA-22b | GIVEN un almacenamiento de prueba con 3 m³ (1 reservado) WHEN su dueño emite que deja de existir THEN hay 3 m³ en montones en sus celdas, la reserva se cancela y F4 cuadra | Casos límite (almacén destruido) | automático |
| CA-23 | *Retirado:* «la leña nunca da madera» se prueba en `produccion/procesos-y-subproductos`. Aquí queda: el catálogo del MVP no tiene ningún proceso que dé `madera` | Regla 10 | automático |
| CA-24 | GIVEN, cada uno por separado, un recurso de prueba con deterioro: con vida útil 0; sin destino; con destino `no_existe`; que caduca a sí mismo; A que caduca a B y B a A WHEN arranca THEN se rechaza cada uno. El avance diario del deterioro queda fuera del MVP | Regla 2; Regla 11 | automático |
| CA-24b | GIVEN una especie de prueba que se puede talar y da 0 de madera, 0 de leña y 0 de residuo vegetal WHEN arranca THEN se rechaza; con 0,01 de residuo vegetal, se acepta | Regla 2; Regla 10 | automático |
| CA-27 | GIVEN un recurso de prueba en m³ con masa 2000 kg/m³ y otro en kg WHEN se calcula la masa de 1,5 m³ y de 3 kg THEN 3000 kg y 3 kg; y la de 0 m³, 0 kg | F2 | automático |
| CA-28 | GIVEN la misma semilla y los mismos comandos WHEN se ejecuta dos veces THEN el hash de existencias, reservas, compromisos y montones es idéntico | Regla 14 | automático |
| CA-28b | GIVEN unas existencias y montones cualesquiera WHEN pasan 100 días sin ningún comando ni evento THEN el hash de existencias, reservas, compromisos y montones es el del principio | Regla 14 (nada avanza por tick en el MVP) | automático |

## Integración (se cierran con las historias del otro sistema)

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo | Con |
|----|--------------------------------|-------|------|-----|
| CA-12b | GIVEN la terraformación en modo de validación con un escenario de excavaciones, rellenos, muros, demoliciones y cancelaciones WHEN corre 100 días con una semilla fija THEN F4 cuadra exactamente en cada fase, por recurso y variante | F4; Regla 6; Estados (modo de validación) | soak | mundo/terraformacion |
| CA-25 | GIVEN un tramo que corta 3 m³ de roca WHEN termina THEN entran 3 m³ de `piedra` de tipo extraído y 0 de `tierra` | Regla 12 | automático | mundo/terraformacion |
| CA-26 | GIVEN 5 m³ de madera reservables, datos de prueba con `madera_tablero_m3_por_m` = 0,15 y una pasarela de 10 m sin pilares WHEN se construye THEN E(madera) baja exactamente 1,5 y F4 cuadra | Interacción con caminos | automático | logistica/caminos, construccion/obras |
| CA-26b | GIVEN una pasarela en obra con 1 m³ de madera entregado WHEN se borra THEN entra 1 m³ de `madera` recuperada y F4 cuadra. **Pendiente de la propuesta a caminos** | Regla 6d; Casos límite | automático | logistica/caminos |
| CA-26c | GIVEN un montón con agua encima en la huella de un encargo WHEN el encargo llega a esa celda THEN su traslado está Bajo agua y solo esperan los tramos que dependen de él | Casos límite (montones) | automático | mundo/terraformacion |
| CA-26d | GIVEN el calor mínimo de necesidades con frío WHEN los colonos se calientan THEN sale leña de tipo consumido, entra la ceniza que declare necesidades, y F4 cuadra | Regla 12 (destino de la leña) | automático | colonos/necesidades |

## Captura

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|----|--------------------------------|-------|------|
| CA-29 | GIVEN montones de madera, leña, residuo vegetal, piedra y tierra (limo y grava) de 0,5, 5 y 20 m³, y un montón mixto de madera y piedra WHEN se capturan desde la cámara normal THEN el usuario identifica cada recurso y cada sustrato sin abrir ningún panel, el cono de tierra tiene el color del terreno de su sustrato, se ven tres tamaños (uno por escalón de `umbrales_monton_m3`) y el mixto muestra dos pilas | Requisitos visuales | captura |
| CA-30 | GIVEN existencias con lo reservado, lo comprometido, un almacenamiento con agua y un montón con agua WHEN se abren el panel de existencias y la ficha del montón THEN se ven el total, lo libre, lo reservado y lo comprometido por recurso y por variante (con texto, como «limo, con suelo»), lo no disponible indicado con texto, la línea de montones sueltos y, en la ficha, que el montón no se puede recoger. **Espera a la especificación del ux-designer** | Requisitos de interfaz | captura |
