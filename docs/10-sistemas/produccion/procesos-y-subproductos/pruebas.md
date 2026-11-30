---
titulo: Pruebas — Procesos y subproductos
sistema: produccion/procesos-y-subproductos
estado: aprobado
fecha: 2026-11-30
relacionados: [./especificacion.md, docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md, docs/10-sistemas/produccion/zonas/pruebas.md, docs/10-sistemas/colonos/trabajo/especificacion.md, docs/10-sistemas/logistica/transporte/especificacion.md]
---

# Pruebas — Procesos y subproductos

Los criterios se comprueban con recursos, zonas y almacenamiento reales y con **dobles de prueba** para lo que se prueba aparte: un **doble de `colonos/trabajo`** (entrega a cada puesto una eficiencia `ef` fija y las horas por paso), un **doble de transporte** (`carga_max_kg` = 20, umbral de fin de jornada = 10 min, y un transportista que lleva montones a una pila con hueco), un **doble de tiempo** (`factor_calendario` = k configurable, con k = 1 y k = 6,0875; día natural y día de juego) y un **edificio de trabajadores de prueba** (zona urbana, aforo). Salvo que se diga otra cosa, los datos de prueba son:

- Rejilla de celdas de 1 m²; jornada de 8 h; `m2_por_plaza` = 4.
- Procesos: `trocear_madera` y `compostar` con los valores propuestos de la especificación (Parámetros); `aserradero` (función `proceso`, 2 puestos, `cabida_ancla_kg` = 200) y subzona `compostera` (1 puesto, `cabida_ancla_kg` = 400); masas de `madera`, `lena` y `serrin` 600 kg/m³, `residuos_vegetales` y `compost` 800 kg/m³.
- Almacenamiento: `pila_exterior` (admite madera, leña, residuo vegetal, `serrin` y `compost`; sin límite salvo que se diga otra cosa).
- Procesos de prueba, solo en estos criterios y no en `data/`: `proceso_a` y `proceso_b` (ambos piden `residuos_vegetales`, 10 kg por ciclo), `ladrillo_prueba` (entrada `tierra` 10 kg, salida `ladrillo` en piezas de 3 kg, fracción 1) y recetas inválidas de los CA-03 a CA-06.

Todas las decisiones del documento son la recomendada aplicada sin usuario (2026-11-30); la columna «Depende de» indica la pregunta de la especificación en la que se apoya cada criterio. Ningún criterio comprueba un proceso fuera del MVP (aserrar tablas, ladrillo, adobe: catálogo futuro).

## Criterios propios

### Conservación y datos
| ID | Criterio | Depende de |
|---|---|---|
| CA-01 | GIVEN 30 kg de madera (0,05 m³) libres y un colono con puesto en el aserradero WHEN cierra un ciclo de `trocear_madera` THEN salen 0,0475 m³ de `lena` y 0,0025 m³ de `serrin`; entra 28,5 + 1,5 = 30 kg; `m_dev` = 0 y F4 de recursos cuadra exacto | F1; regla 3 |
| CA-02 | GIVEN 80 kg de residuo vegetal (0,1 m³) WHEN `compostar` cierra el ciclo y el lote nace tras los 90 días naturales THEN nacen 0,05 m³ de `compost` (40 kg) y se devuelven 40 kg a `atmosfera`; F4 cuadra con 40 kg salidos «devueltos al mundo» | F1; pregunta 2 |
| CA-03 | GIVEN una receta con fracciones 0,95 + 0,06 WHEN arranca la validación THEN se rechaza; con 0,95 + 0,05 se acepta | Regla 2 |
| CA-04 | GIVEN una receta `lena` → `madera` THEN se rechaza al arrancar. Una receta que suma masa (fracciones > 1) se rechaza por la regla 2 (Σ = 1); no hay otra validación de grafo | Reglas 2 y 10 |
| CA-05 | GIVEN una salida (`principal` o `subproducto`) con fracción ≤ 0, o una fracción devuelta < 0 WHEN arranca THEN se rechaza; una fracción devuelta de 0 equivale a no declararla | Regla 2; Procesos del MVP |
| CA-06 | GIVEN una salida o entrada a un ID inexistente, una receta sin salida `principal`, un ancla de tipo desconocido o un edificio `proceso` sin `puestos_proceso` ≥ 1 WHEN arranca THEN se rechaza cada una con su motivo | Regla 2 |
| CA-07 | GIVEN un proceso con salida `principal` con etiqueta `alimento` declarado en este catálogo (no por cocina) WHEN arranca THEN avisa sin rechazar | Regla 13; pregunta 7 |
| CA-08 | GIVEN un mod que cambia la masa de la leña a 500 kg/m³ WHEN se cierra un ciclo de 30 kg de madera THEN `lena` = 0,95 × 30 / 500 = 0,057 m³ y F1 sigue exacta | Casos límite |
| CA-09 | GIVEN `ladrillo_prueba` (10 kg de tierra, fracción 1, pieza de 3 kg) WHEN se cierran 3 ciclos THEN salen 10 piezas en total (3, 3 y 4) por el acumulador racional, sin resto perdido | Regla 9 |

### El ciclo y el tiempo observable
| ID | Criterio | Depende de |
|---|---|---|
| CA-10 | GIVEN k = 1, `ef` = 1 WHEN un colono hace un ciclo de `trocear_madera` THEN dura 0,3 h en el sitio | F2 |
| CA-11 | GIVEN k = 6,0875, `ef` = 1 WHEN hace un ciclo THEN dura 2,96 min; con `ef` = 0,5, 5,92 min | F2 |
| CA-12 | GIVEN k = 6,0875 WHEN cierra un ciclo THEN la cantidad de leña es 0,0475 m³, **no** 6,0875 veces más (nada se multiplica por k) | Regla 4; `partida/tiempo`, regla 4 |
| CA-13 | GIVEN k = 6,0875, `ef` = 1 WHEN trabaja 1 h en el sitio con entrada de sobra THEN procesa 608,75 kg y hace unos 20,3 ciclos, cada uno visible | F3 |
| CA-14 | GIVEN solo 12 kg de madera reservable WHEN cierra el ciclo THEN es parcial: 0,019 m³ de leña y 0,001 m³ de serrín y dura 12/30 del tiempo | Casos límite |
| CA-15 | GIVEN 100 kg reservables, `carga_max_kg` × k = 121,75 y `cabida_ancla_kg` = 50 WHEN carga una tanda THEN lleva 50 kg: 1 ciclo y 20 kg de otro parcial | F3 |
| CA-16 | GIVEN que le quedan 5 min de ciclo al terminar la jornada WHEN acaba la jornada THEN termina el ciclo; si le quedan 15 min, la entrada no consumida queda como montón en la celda de acceso del ancla y F4 cuadra | Regla 4; transporte |
| CA-17 | GIVEN el viaje a por la entrada THEN cuenta como horas del puesto y no se escala por k | Regla 4 |

### Entradas, reservas y prioridades
| ID | Criterio | Depende de |
|---|---|---|
| CA-18 | GIVEN 10 m³ de madera con 4 reservados por una obra WHEN un colono reserva entrada THEN solo puede tomar de los 6 libres; lo reservado y lo comprometido no se toca | Casos límite; recursos, regla 8 |
| CA-19 | GIVEN `proceso_a` en prioridad alta y `proceso_b` en normal, y 10 kg de residuo libres WHEN ambos reservan en el mismo paso THEN el de a se queda los 10 kg y b ve 0; con el mismo nivel, el de menor identificador de proceso | Regla 7 |
| CA-20 | GIVEN un proceso sin prioridad fijada THEN es `normal`; cambiarla durante un ciclo no afecta al ciclo en curso y vale desde el siguiente | Reglas 7; Estados |
| CA-21 | GIVEN una entrada por etiqueta `compostar` con 40 kg de `residuos_vegetales` (0,05 m³) y 40 kg de `serrin` (1/15 m³) WHEN cierra el ciclo y nace el lote THEN consume ambos (M = 80, orden por ID de recurso), produce 0,05 m³ de compost y 40 kg a `atmosfera` (F1); Σ salidas + devuelto = 80 kg exacto, sin redondeo | Regla 1; Casos límite |
| CA-21b | GIVEN 50 kg de residuo (0,0625 m³) y 50 kg de serrín (1/12 m³) reservables y ciclo de 80 kg THEN consume 50 kg de residuo y 30 kg de serrín (0,05 m³) y quedan 20 kg de serrín (1/30 m³) reservables; compost 0,05 m³ y 40 kg a `atmosfera`. GIVEN solo 40 kg de residuo + 30 kg de serrín THEN ciclo parcial (M = 70): compost 0,04375 m³ y 35 kg a `atmosfera` | Regla 4.3; Casos límite |
| CA-21c | GIVEN el CA-21 y el ciclo cerrado pero el lote aún madurando THEN P = 80 kg con composición 40 + 40 por recurso, `atmosfera` = 0 y no hay compost hasta que nace el lote | Regla 4.4; regla 8 |
| CA-22 | GIVEN que se cancela la reserva mientras el colono lleva la entrada THEN la deja como montón donde esté y F4 cuadra | Casos límite |
| CA-23 | GIVEN que no hay entrada reservable en ningún almacenamiento THEN el proceso está *Detenido por el productor* (sin entrada) y el colono en ocio, sin desasignarse | Regla 6 |

### Subproductos, huecos y parada
| ID | Criterio | Depende de |
|---|---|---|
| CA-24 | GIVEN un local con hueco para leña y serrín WHEN cierra un ciclo THEN ambos nacen en el local de la zona urbana del productor | Regla 5; recursos, regla 9 |
| CA-25 | GIVEN que el local no tiene hueco para el serrín WHEN cierra un ciclo THEN el serrín nace como montón en la celda de acceso del ancla y la leña en el local; el proceso **no** se detiene | Reglas 5 y 6; pregunta 3 |
| CA-26b | GIVEN que ningún local tiene hueco para el compost (principal de un proceso con maduración) THEN `compostar` NO se detiene por salida: el lote madura y el compost nace como montón en el ancla | Regla 6 |
| CA-26c | GIVEN una compostera con lotes en maduración que llenan su `cabida_ancla_kg` THEN `carga_tanda` = 0 y el proceso está *Sin entrada* hasta que un lote nace; la masa en maduración cuenta en P | F3; regla 8 |
| CA-26 | GIVEN que ningún local tiene hueco para la leña (el principal) THEN el proceso queda *Detenido por el productor* (sin hueco), el colono en ocio; un ciclo ya empezado termina y su leña nace como montón en el ancla | Reglas 5 y 6 |
| CA-27 | GIVEN 200 ciclos de troceado sin compostera THEN el serrín se acumula visible en pila o montón, sin penalización ni pérdida; F4 cuadra | Reglas 5 y 11 |
| CA-28 | GIVEN un montón de salida con agua encima THEN lo nuevo nace en la celda libre más cercana (recursos, regla 9) y el montón no se recoge | Casos límite |
| CA-29 | GIVEN dos celdas de salida iguales THEN la de menor identificador; GIVEN la misma partida y la misma semilla ejecutada dos veces THEN el hash de estado coincide | Regla 16 |

### Maduración
| ID | Criterio | Depende de |
|---|---|---|
| CA-30 | GIVEN k = 6,0875 y un lote cuyo `dia_natural_inicio` es el contador al cierre del día de juego 1 WHEN pasan 14 pasos diarios (85,2 días naturales) THEN no ha nacido; en el 15.º (91,3) sí, y nace en ese paso | F4; regla 8 |
| CA-31 | GIVEN un lote en maduración THEN cuenta en P (F4 cuadra en cada paso), no cuenta en las existencias ni se puede reservar, y se ve como una pila en el ancla | Regla 8; propuesta 1 |
| CA-32 | GIVEN que el lote acaba THEN el compost nace como **montón en el ancla** (no en el almacén) y transporte lo recoge con su demanda 1 | Regla 8; pregunta 10 |
| CA-33 | GIVEN dos ciclos el día 1 y uno el día 2 THEN hay dos lotes: los del día 1 maduran juntos | Regla 8 |
| CA-34 | GIVEN el doble de tiempo a 1x, 5x y 50x THEN el lote nace tras los mismos días naturales de calendario, sin depender del ritmo de la actividad | F4; `partida/tiempo`, regla 6 |
| CA-35 | GIVEN que el ancla queda Anegada con un lote dentro THEN la maduración y el ciclo se detienen, la carga se conserva y se reanudan cuando el ancla vuelve a ser funcional | Estados; edificios, regla 13 |
| CA-36 | GIVEN que el ancla se destruye con un lote de 40 kg de residuo + 40 kg de serrín THEN quedan montones de 40 kg de cada recurso (las entradas, no compost) y su tiempo madurado a 0; `atmosfera` sigue en 0 y F4 cuadra (P baja, S sube) | Casos límite |
| CA-36b | GIVEN un ciclo detenido por fin de jornada (le faltan 15 min) y el colono muere o se desasigna THEN la masa sigue en P atada al puesto y otro colono la reanuda; si el edificio se retira, queda como montón por recurso en el ancla; F4 cuadra | Regla 4; Casos límite |

### Puestos, aforo y frontera
| ID | Criterio | Depende de |
|---|---|---|
| CA-37 | GIVEN un aserradero sin edificio de trabajadores en la zona THEN `trocear_madera` está *Sin aforo* | Zonas, regla 8 |
| CA-38 | GIVEN una caseta de 10 de aforo y un aserradero con sus 2 puestos ocupados THEN quedan 8 genéricos y 2 serradores | Zonas, regla 8 |
| CA-39 | GIVEN que un genérico del dominio está libre THEN no se ofrece al aserradero ni a la compostera | Regla 10 |
| CA-40 | GIVEN prioridades distintas THEN el nivel del puesto de proceso llega a trabajo y reparte el aforo cuando no alcanza | Regla 7 |
| CA-41 | GIVEN el grano de cultivos THEN es `comida` y ningún proceso del MVP lo transforma | Regla 14; cultivos, pregunta 15 |

### Residuos y ficha
| ID | Criterio | Depende de |
|---|---|---|
| CA-42 | GIVEN residuo vegetal acumulado en pila o montón sin compostera THEN no cambia ningún indicador de higiene, plagas ni ánimo (no existen); el montón se pudre y vuelve al suelo (vegetación) | Regla 11; pregunta 6 |
| CA-43 | GIVEN un bloque `efectos_acumulacion` con un efecto inexistente WHEN arranca THEN se rechaza | Regla 12 |
| CA-44 | GIVEN la ficha de `serrin` THEN lista como consumidor a `compostar` con su papel; la del `compost` sin consumidor aprobado cuenta como «sin salida» para `balance-check` | F5 |
| CA-45 | GIVEN el panel de la zona THEN muestra, por proceso, estado, prioridad y qué consume y produce, sin sugerencias ni tiempo restante | Requisitos de interfaz |

## De integración
| ID | Criterio | Depende de |
|---|---|---|
| CI-01 | GIVEN una tala de 1 m³ de madera, un aserradero con 2 serradores, una pila local con hueco y un doble de transporte WHEN pasan 3 días de juego a k = 6,0875 THEN toda la madera consumida pasa a leña y serrín por la fracción 0,95/0,05; F4 de recursos cuadra en cada fase; masa de entrada = masa de salida | Reglas 3 y 4 |
| CI-02 | GIVEN 0,8 m³ de residuo vegetal en la pila y una compostera con 1 colono WHEN pasan 20 días de juego THEN hay 0,4 m³ de compost y 320 kg devueltos a `atmosfera`; el residuo sale de las existencias al consumirse y vuelve como compost | F1; regla 8 |
| CI-03 | GIVEN el escenario de CI-01 con k = 1 y con k = 6,0875 THEN las cantidades por ciclo y la proporción serrín/leña son idénticas; con k = 6,0875 hay 6,0875 veces más ciclos por hora de puesto | Regla 4 |
| CI-04 | GIVEN el soak de 200 días con la colonia inicial y los dos procesos activos THEN F4 cuadra exacto cada paso, no hay montones perdidos ni masa creada y el hash de estado coincide en dos ejecuciones | Todas |
| CI-05 | GIVEN la cadena tala → troceado → compostaje THEN el serrín producido y el compostable consumido cuadran (el serrín de la pila baja al compostar) y la masa total de la cadena se conserva con la devuelta a la atmósfera | F1; regla 8 |

## Cobertura de requisitos
| Requisito | Criterios |
|---|---|
| Nada desaparece (pilar 3): masa conservada, salidas siempre con sitio | CA-01 a 09, CA-24 a 28, CA-36, CI-01, 02, 04, 05 |
| Física: pérdidas declaradas, maduración natural | CA-02, CA-30 a 35 |
| Tiempo observable (k): no se multiplica la cantidad, sí la cadencia | CA-10 a 13, CA-17, CA-34, CI-03 |
| Subproductos con destino | CA-24, 25, 27, 44, CI-05 |
| Prioridades (pilar 2) | CA-19, 20, 40 |
| Frontera con cocina y herramientas | CA-07, CA-41 |
| Montones visibles y sin microgestión | CA-25 a 28, CA-31, CA-45 |
| Determinismo | CA-29, CI-04 |

## Preguntas abiertas
Ninguna. Las de la especificación están decididas por el usuario (2026-11-30): alcance del MVP, `atmosfera`, parada solo por el principal, sin límite de stock, categoría `artesania`, sin efectos de higiene en el MVP, frontera por `alimento`, compost sin C/N, el colono va a buscar la entrada, el estado `P` de maduración y el límite de `residuos_vegetales` que sube el jugador. Solo queda marcada la masa decimal exacta (propuesta 8). Si el usuario elige otra alternativa, cambian CA-02, CA-05, CA-07, CA-21, CA-25, CA-26, CA-31 y CA-42.
