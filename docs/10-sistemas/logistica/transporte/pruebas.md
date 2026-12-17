---
titulo: Pruebas — Transporte
sistema: logistica/transporte
estado: aprobado
fecha: 2026-11-29
relacionados:
  - docs/10-sistemas/logistica/transporte/especificacion.md
  - docs/10-sistemas/logistica/almacenamiento/pruebas.md
  - docs/10-sistemas/colonos/transporte/pruebas.md
---

# Pruebas — Transporte

> **Cambio admin 2026-12-17.** Los criterios que usan porteadores se prueban con un organizador en activo en el arnés, y «Fuerza» es el atributo Cuerpo. El campamento no da porteadores (en CA-42, la condición es solo «ningún puesto de acarreo cubierto»). Criterios de la regla 2b:
>
> | ID | Criterio | Origen | Verificación |
> |---|---|---|---|
> | CA-201 | GIVEN una zona sin organizador con material por mover dentro de ella WHEN se publican puestos THEN no hay ningún puesto de acarreo y lo lleva quien lo produce o quien lo necesita | Regla 2b | automático (doble) |
> | CA-202 | GIVEN la misma zona WHEN su organizador entra en activo THEN se publican puestos de acarreo para el movimiento interno, y no para el movimiento hacia otra zona | Regla 2b | automático (doble) |
> | CA-203 | GIVEN dos zonas con organizador y ninguna zona de logística WHEN hay material que llevar de una a otra THEN no hay porteadores para ese viaje; con una zona de logística con organizador en activo, sí | Regla 2b | automático (doble) |
> | CA-204 | GIVEN un porteador con carga a medio viaje WHEN el organizador de su zona muere THEN termina de dejar la carga en un sitio válido (no se pierde material) y su puesto se retira | Regla 2b; trabajo, regla 37 | automático (doble) |

Los nombres entre comillas invertidas son parámetros de `data/`, con los valores iniciales de la especificación salvo que el criterio diga otros.

**Cómo se prueban.**
- **Automático (fórmula):** F1 a F5 como funciones puras.
- **Automático (doble):** los criterios con almacenamientos, obras, colonos que andan y trabajo usan dobles de `logistica/almacenamiento` (hueco, exceso, prioridad, sitio apartado), de `colonos/transporte` (posición, coste de camino, llegada: avanzan lo que el test les dice), de `construccion/obras` (pedidos) y de `colonos/trabajo` (porteadores libres y jornada). Hasta que existan, el doble solo cumple lo que dicen sus especificaciones.
- **Captura:** lo visible, con revisión del usuario. **Soak:** determinismo y conservación de la masa.
- **Tolerancias:** cantidades, 1e-9 de su unidad; tiempos, 1e-6 s.
- **Datos de prueba:** `carga_ref_kg` = 25, `k_fuerza_carga` = 0,01, `volumen_max_aparente_m3` = 0,08, `tasa_carga_kg_s` = 1, `max_porteadores_por_demanda` = 8, `fraccion_carga_min_viaje` = 0,5, `horas_espera_carga_parcial` = 4, `horas_espera_destino` = 6, `horas_espera_sin_destino` = 4, `minutos_acabar_viaje` = 10. Masas: tierra 1600, piedra 2600, madera y leña 600 kg/m³; factor de apilado de la madera 1,6, el resto 1. El doble de caminos da una velocidad de 1,5 m/s sin carga y 1,05 m/s con ρ = 1 salvo que el criterio diga otra.
- **Un caso, una razón** (`.claude/rules/tests.md`): una fila con varios casos de la misma propiedad es un test parametrizado.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo |
|----|--------------------------------|--------------------------------------|------|
| CA-01 | GIVEN Fuerza 1, 50, 80 y 100 WHEN se calcula `carga_max_kg` THEN 12,75, 25, 32,5 y 37,5 kg | F1 | automático (fórmula) |
| CA-02 | GIVEN Fuerza 54,6 (el ejemplo de atributos a los 60 años) WHEN se calcula THEN 26,15 kg | F1 | automático (fórmula) |
| CA-03 | GIVEN un `k_fuerza_carga` y una Fuerza que saldrían de las cotas WHEN se calcula THEN se acota a `f_carga_min` o `f_carga_max` × `carga_ref_kg` | F1, cotas | automático (fórmula) |
| CA-04 | GIVEN tierra y `carga_max_kg` 25 WHEN se calcula la cantidad THEN una carga son 0,015625 m³ y el fardo (k = 6,0875) 0,095117 m³ | F2 | automático (fórmula) |
| CA-05 | GIVEN madera, `carga_max_kg` 25 y factor de apilado 1,6 WHEN se calcula THEN el fardo (k = 6,0875) es 0,25365 m³ (manda la masa; una carga, 0,041667); con el volumen máximo en 0,05 m³, 0,19023 m³ (manda el volumen; una carga, 0,03125) | F2 | automático (fórmula) |
| CA-06 | GIVEN tres demandas con lo pendiente, lo del origen y el hueco del destino cada uno menor que la masa WHEN se calcula THEN la cantidad es la menor de las cinco | F2 | automático (fórmula) |
| CA-07 | GIVEN comida (1 kg por unidad) WHEN se calcula con `carga_max_kg` 25 THEN 25 unidades | F2, caso límite | automático (fórmula) |
| CA-08 | GIVEN tierra, 30 m con camino de tierra WHEN se calcula el ciclo THEN el ciclo dura 98,57 s (no cambia) y el rendimiento es 3,474 m³/h (0,5707 × k, k = 6,0875) | F3 | automático (fórmula) |
| CA-09 | GIVEN tierra a 300 m (C_vacío 200 s, C_cargado 285,7 s) WHEN se calcula el ciclo THEN 535,7 s | F3 | automático (fórmula) |
| CA-10 | GIVEN 1 m³ de madera, 3 viajes en curso y `q_ref` = 0,25365 (fardo, k = 6,0875) WHEN se calculan los puestos THEN ⌈1 / 0,25365⌉ − 3 = 1 más | F4 | automático (fórmula) |
| CA-11 | GIVEN dos demandas de niveles distintos con 2 y 20 viajes sin porteador WHEN se publican los puestos THEN 2 de un nivel y 8 del otro (el tope) | F4, regla 2 | automático (fórmula) |
| CA-12 | GIVEN un flujo con q = 0,06 y q_cap = 0,2537 (fardo de madera, k = 6,0875) WHEN se evalúa F5 THEN no sale; con q = 0,13 sí; sin llegar más, sale a las 4 h con lo que haya | F5, regla 7 | automático (fórmula) |
| CA-13 | GIVEN `fraccion_carga_min_viaje` = 0 WHEN se evalúa F5 THEN siempre sale | F5 | automático (fórmula) |
| CA-14 | GIVEN un montón de 0,001 m³ con una pila con hueco y prioridad mayor WHEN pasan los pasos THEN se crea la demanda de recogida y sale sin esperar la carga parcial | Regla 5.1, regla 7 | automático (doble) |
| CA-15 | GIVEN una pila local (baja) con leña y una general (normal) con hueco WHEN se evalúa THEN hay una demanda de flujo local → general de nivel normal; con las dos de prioridad normal, no hay demanda | Regla 5.3, flujo | automático (doble) |
| CA-16 | GIVEN dos pilas de prioridad alta con hueco, una a 50 m y otra a 20 m por coste de camino WHEN se elige destino de un montón THEN va a la de 20 m; con el mismo coste, a la de menor identificador | Regla 1 ajuste 3 | automático (doble) |
| CA-17 | GIVEN un almacenamiento con exceso por límite y otro con hueco de prioridad menor WHEN se evalúa THEN hay demanda de exceso hacia el segundo; sin hueco en ninguno, no hay demanda y el exceso se queda | Regla 5.4 | automático (doble) |
| CA-18 | GIVEN un exceso de capacidad con varios recursos libres WHEN se elige qué sale primero THEN por identificador de recurso y de lote | Regla 1 ajuste 4 | automático (doble) |
| CA-19 | GIVEN un montón de tierra y ningún almacenamiento que la admita con hueco WHEN se evalúa THEN el destino es el acopio con sitio más cercano por coste de camino; con una `pila_de_material` con hueco, va a ella | Regla 5.2 | automático (doble) |
| CA-20 | GIVEN una obra con material reservado en un almacenamiento WHEN pide la entrega THEN la demanda sale del almacenamiento de la reserva con el nivel de la obra, y lo cargado pasa a en tránsito hacia su consumidor y queda en la obra al llegar sin contar en las existencias | Regla 5.5, regla 8 | automático (doble) |
| CA-21 | GIVEN un traslado de un acopio pisado por una obra con lo reservado y lo comprometido WHEN se ejecuta THEN todo viaja con su reserva y su compromiso, y el fin del traslado se publica cuando toda la cantidad llegó | Regla 5.6, regla 8 | automático (doble) |
| CA-22 | GIVEN una demanda de un almacenamiento con agua, En preparación o En retirada WHEN se evalúa THEN no es ejecutable | Regla 5, regla 9 | automático (doble) |
| CA-23 | GIVEN lo reservado de un almacenamiento WHEN se evalúa el flujo o el exceso THEN no se mueve; solo se mueve en la entrega a una obra o un traslado | Regla 5 | automático (doble) |
| CA-24 | GIVEN dos demandas del mismo nivel y distinta antigüedad WHEN se asigna THEN va primero la más antigua; con la misma antigüedad, la de menor identificador | Regla 7 | automático (doble) |
| CA-25 | GIVEN tres porteadores libres a 10, 30 y 30 m del origen WHEN se asigna un viaje THEN va el de 10 m; con empate, el de menor identificador | Regla 7 | automático (doble) |
| CA-26 | GIVEN un porteador sin puesto, fuera de jornada, atendiendo una necesidad o con viaje WHEN se asigna THEN no es libre | Regla 7 | automático (doble) |
| CA-27 | GIVEN una demanda con 20 viajes y 12 porteadores libres WHEN se asigna THEN 8 viajes simultáneos y el resto espera a que se libere uno | Regla 7, F4 | automático (doble) |
| CA-28 | GIVEN un viaje que se asigna WHEN sale THEN se emite el comando de apartar sitio por la cantidad del viaje en el destino, y dos viajes no apartan el mismo hueco | Regla 1 ajuste 5, regla 6 | automático (doble) |
| CA-29 | GIVEN un viaje asignado cuyo origen ya tiene menos de lo previsto WHEN se carga THEN carga lo que hay; con 0, se cancela y se cancela el sitio apartado | Regla 6 | automático (doble) |
| CA-30 | GIVEN una carga de 25 kg (un fardo de 152 kg con k = 6,0875) y `tasa_carga_kg_s` 1 WHEN se carga THEN tarda 25 s (el fardo se carga a ritmo k) y la cantidad pasa a en tránsito en una sola operación | Regla 6, F3 | automático (doble) |
| CA-31 | GIVEN un viaje descargando WHEN termina THEN el sitio apartado se consume y el porteador queda libre para el siguiente viaje | Regla 6 | automático (doble) |
| CA-32 | GIVEN un viaje de camino y un límite que se baja en el destino WHEN llega THEN la carga entra y el sobrante es exceso; no se cancela el viaje | Casos límite, almacenamiento regla 10 | automático (doble) |
| CA-33 | GIVEN un viaje de camino y el destino que pasa a con agua WHEN pasan `horas_espera_destino` THEN elige otro destino y cancela y aparta el sitio; antes, espera con la carga | Regla 9 | automático (doble) |
| CA-34 | GIVEN un viaje de camino y el destino retirado WHEN ocurre THEN el sitio apartado se cancela y el viaje elige otro destino | Regla 9 | automático (doble) |
| CA-35 | GIVEN un viaje sin ningún destino disponible WHEN pasan `horas_espera_destino` + `horas_espera_sin_destino` THEN la carga queda como montón suelto en la celda libre más cercana al porteador, la masa se conserva y se genera una demanda de recogida | Regla 9, pilar 3 | automático (doble) |
| CA-36 | GIVEN un viaje de entrega cuya reserva se cancela durante el camino WHEN ocurre THEN la cantidad vuelve a libre y el viaje continúa hacia el almacenamiento más cercano con hueco | Regla 9, recursos regla 8 | automático (doble) |
| CA-37 | GIVEN el porteador muere con carga WHEN se aplica THEN la carga es un montón suelto en su celda y el sitio apartado se cancela | Regla 9 | automático (doble) |
| CA-38 | GIVEN un destino inalcanzable publicado por `colonos/transporte` WHEN ocurre THEN se trata como destino no utilizable (CA-33) | Regla 9 | automático (doble) |
| CA-39 | GIVEN un porteador cargado que atiende una necesidad WHEN termina el servicio THEN conserva la carga y retoma el viaje | Regla 10 | automático (doble) |
| CA-40 | GIVEN el fin de jornada con el destino a 9 minutos de camino con carga WHEN llega la hora THEN termina y descarga, y esos minutos no suman horas de trabajo; a 11 minutos, deja la carga como montón y se va | Regla 10, `minutos_acabar_viaje` | automático (doble) |
| CA-41 | GIVEN una obra que se cancela con viajes sin cargar y otros cargados WHEN ocurre THEN los primeros se cancelan y los segundos terminan en el destino que declara el dueño | Regla 8 | automático (doble) |
| CA-42 | GIVEN ningún puesto de acarreo cubierto ni campamento con aforo WHEN una obra pide un traslado THEN el pedido espera y el tramo queda Pendiente | Regla 8, caso límite | automático (doble) |
| CA-43 | GIVEN un porteador sin demanda WHEN pasa un paso THEN está en su puesto sin viaje y el doble de trabajo lo ve como ocio | Regla 2 | automático (doble) |
| CA-44 | GIVEN un porteador con viaje (también yendo al origen sin carga) WHEN se consulta THEN se publica «en el sitio» para trabajo, con la categoría Logística, y suma horas de trabajo; sin viaje, no | Regla 2 | automático (doble) |
| CA-45 | GIVEN un porteador con ρ = 1 WHEN se le emite la intención de ir con carga THEN se publica ρ = 1 a `colonos/transporte`, y sin carga, 0 | Regla 6, frontera | automático (doble) |
| CA-46 | GIVEN el jugador WHEN intenta ordenar a un porteador un viaje o mover recursos a mano THEN no existe esa orden | Regla 12 | automático (validación) |
| CA-47 | GIVEN un modo `a_pie` declarado en datos WHEN se añade un modo de prueba con más carga y menos velocidad THEN las demandas, los viajes y los destinos se comportan igual y solo cambian F1 y la velocidad | Regla 3 | automático (datos) |
| CA-48 | GIVEN datos con `carga_ref_kg` ≤ 0 o `f_carga_min` > 1 WHEN se validan THEN el arranque falla nombrando el parámetro | Parámetros, validación | automático (datos) |
| CA-49 | GIVEN una orden emitida en el paso k WHEN se aplica THEN lo hace en la fase 1 del paso k + 1 | Regla 13 | automático (doble) |
| CA-50 | GIVEN un guardado con viajes en curso, cargas en la mano y sitios apartados WHEN se carga THEN todo se restaura y las dos ejecuciones siguientes son iguales | Regla 14 | automático (doble) |
| CA-51 | GIVEN la misma semilla y los mismos comandos WHEN se simulan 30 días con una colonia con pilas, obras y cuatro porteadores THEN los viajes, los montones y los hashes son idénticos, y la masa total se conserva (recursos F4) | Regla 13, conservación | soak |
| CA-52 | GIVEN un montón de tierra de 10 m³ a 30 m de una pila de material y un porteador con Fuerza 50 WHEN se simula THEN tarda unas 17,5 h de trabajo (F3) y el soak registra el rendimiento por jornada para calibrar. La granularidad frente a viajes cortos la resuelven el crédito de tiempo y el viaje encadenado (C2, CA-70, CA-71): con acarreo a 30 m (tramos de 23 s, más cortos que un paso de 60 s) las 17,5 h no se alargan (ADR-0002 D10, P13 b; sin medir, se valida con logística real); este criterio fija la tolerancia del resto | F3, calibración | soak |
| CA-53 | GIVEN un porteador con carga de leña y otro de piedra WHEN se capturan THEN se reconoce el recurso y el tamaño según ρ, sin flechas ni líneas de ruta | Regla 11, requisitos visuales | captura (revisión del usuario) |
| CA-54 | GIVEN demandas esperando por distintos motivos WHEN se abre el panel de logística THEN cada una muestra su motivo en el estado de ahora y ninguna muestra una predicción | Requisitos de interfaz | captura |
| CA-55 | GIVEN un flujo con destino de prioridad alta WHEN se crea la demanda THEN su nivel es alto; con destino de prioridad normal, normal | Regla 5.3 | automático (doble) |
| CA-56 | GIVEN un puesto de acarreo sin edificio WHEN se consulta su jornada THEN es la de la colonia por defecto | Regla 2 | automático (doble) |
| CA-57 | GIVEN más puestos publicados que aforo de logística WHEN se cubren THEN se cubren los de mayor nivel y no se crean porteadores nuevos | Caso límite | automático (doble) |
| CA-58 | GIVEN un origen que pasa a con agua con un viaje asignado WHEN pasan `horas_espera_destino` THEN el viaje se cancela y se libera el porteador | Caso límite | automático (doble) |
| CA-59 | GIVEN un porteador cargado interrumpido por una necesidad WHEN termina el servicio THEN este subsistema reemite la intención `acarreo` | Regla 10 | automático (doble) |
| CA-60 | GIVEN un flujo con q por debajo del umbral calculado con `q_ref_d` WHEN el porteador libre tiene Fuerza 100 THEN la espera se decide igual (con `q_ref_d`, no con el porteador) | F5, regla 7 | automático (fórmula) |
| CA-61 | GIVEN un montón de tala en una zona de explotación con genéricos de recolección con puesto cubierto WHEN se evalúan las demandas THEN no hay demanda de recogida para él (lo lleva el genérico); sin genéricos con puesto cubierto en la zona, pasa a ser montón suelto y hay demanda de recogida | Regla 5.1, C-B1 | automático (doble) |
| CA-62 | GIVEN un almacenamiento En retirada con hueco 0 y existencias libres WHEN se evalúa THEN hay demanda de exceso desde él hacia otro con hueco; y no hay ninguna demanda que entre en él | Regla 5, C-B5 | automático (doble) |
| CA-63 | GIVEN un almacenamiento con agua o En preparación WHEN se evalúa THEN no sale nada de él | Regla 5, C-B5 | automático (doble) |
| CA-64 | GIVEN un fardo de 152 kg (k = 6,0875) con `carga_max_kg` 25 WHEN se calcula ρ THEN ρ = 152 / 6,0875 / 25 ≈ 1 y `f_carga` ≥ 0,7 (no negativo) | F1, C-A1 | automático (fórmula) |
| CA-65 | GIVEN un porteador a 12 minutos de camino sin carga y ρ = 1 (`f_carga` = 0,7) WHEN llega el fin de jornada THEN el tiempo con carga es C / (f_vel × 0,7) y se compara con `minutos_acabar_viaje` con ese valor, no con el de sin carga | Regla 10, C-A9 | automático (fórmula) |
| CA-66 | GIVEN un paso con puestos de acarreo nuevos WHEN se ejecuta la fase 2 THEN los puestos se publican antes de que trabajo asigne y los viajes se asignan después, sin retraso de un paso | Regla 7, regla 13, C-A8 | automático (doble) |
| CA-67 | GIVEN un puesto de acarreo WHEN trabajo evalúa «ir al puesto» THEN no emite ninguna intención de ir; solo este subsistema emite `acarreo` | Regla 2, C-B4 | automático (doble) |
| CA-68 | GIVEN los datos del panel del colono WHEN se validan THEN cada `cadencia_<dato>` es `diaria` o `paso`, y los textos del panel salen como claves de traducción | Requisitos de interfaz, propuesta 11 | automático (datos) |
| CA-69 | GIVEN un porteador que termina de cargar o descargar en el paso k WHEN se aplica el traspaso THEN es un comando de la fase 1 del paso k + 1 (no hay operación indivisible dentro de la fase 2) | Regla 6, regla 13, C2 | automático (doble) |
| CA-70 | GIVEN un porteador que hace un viaje corto de 10 m a 1,3 m/s con pasos de 12 s WHEN se simula con el crédito de tiempo THEN el tiempo de movimiento total es el real (+0 % de pérdida), conserva el sobrante de cada paso para el tramo siguiente, y solo se retrasa el efecto en el mundo (como mucho un paso); no hay excepción para operaciones de un único dueño; con tramos encadenados más cortos que un paso (10, 20, 50 y 100 m) la pérdida de tiempo de movimiento sigue siendo 0 % (viaje encadenado, CA-71) | TR-ltrans-003, C2; ADR-0002 D10 | automático (doble) |
| CA-71 | GIVEN un porteador cuyo viaje encadena cargar en A y descargar en B con tramos más cortos que un paso WHEN emite en el paso k los dos traspasos con su instante dentro de k + 1 THEN la fase 1 de k + 1 los aplica en orden de instante (clave paso, etapa, instante, origen, emisor, secuencia); si el de carga se rechaza, el de descarga se descarta y el porteador replanifica; ningún comando de k se aplica antes de k + 1 | Regla 6, regla 13; ADR-0002 D10; ADR-0003 D4 | automático (doble) |
