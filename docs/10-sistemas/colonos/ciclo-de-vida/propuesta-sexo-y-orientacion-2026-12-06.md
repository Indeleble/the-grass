---
titulo: Propuesta — sexo, orientación y nombres de los colonos
sistema: colonos/ciclo-de-vida
estado: borrador
fecha: 2026-12-06
relacionados:
  - docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md
  - docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md
  - docs/10-sistemas/partida/inicio-y-fin/especificacion.md
  - docs/10-sistemas/partida/inicio-y-fin/pruebas.md
  - docs/10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md
  - docs/40-decisiones/adr-0005-azar-determinista.md
  - docs/40-decisiones/adr-0026-identificadores-en-ingles.md
  - docs/40-decisiones/adr-0027-traduccion.md
  - production/informes/decisiones-2026-12-05.md
---

# Propuesta: sexo, orientación y nombres de los colonos

> Propuesta de cambio de `colonos/ciclo-de-vida` (**aprobada**; aquí no se edita). Es la fase 4 de `/propagate-design-change`: texto antiguo → texto nuevo por sección. La aplica la sesión principal en modo admin cuando el usuario la apruebe. Origen: sesión en paralelo `adr-idioma-c`, sin usuario delante.

## Qué ha decidido el usuario (2026-12-05, «Quinta ronda»)
| # | Decisión |
|---|---|
| N1 | Los colonos tienen sexo. Poder gestar es consecuencia del sexo femenino. Los textos se personalizan por sexo |
| N1b | Se forma cualquier pareja; solo tiene hijos la de mujer y hombre |
| N1c | Nombres: lista única entre idiomas, separada en mujer, hombre y neutra |
| N1d | Orientación fijada al nacer: heterosexual, homosexual o bisexual, con probabilidades en `data/`. Cada cual se empareja según la suya. El heterosexual lleva nombre según su sexo; los otros dos, neutro |

**Decisiones anteriores que cambian:**
- Pregunta 5 de ciclo de vida (2026-11-27): marca `puede_gestar` «sin sexo ni género en las reglas». Queda sin efecto.
- Pregunta 11 (2026-11-27): «una lista corta neutral». Pasan a ser tres listas.
- Pregunta 19, C19 (2026-11-29): quién concibe si las dos personas pueden gestar. Deja de poder ocurrir.

**Decisiones que no cambian:** el jugador no elige sexo, nombre ni pareja (regla 17); parentesco impedido (pregunta 9); sin separación; un parto, un hijo; la extinción es la única derrota.

## Qué ha decidido el usuario (2026-12-06, «Sexta ronda»)
Respuestas a las 10 preguntas de la primera versión de esta propuesta; todas las recomendadas salvo la 7. Están en `production/informes/decisiones-2026-12-05.md`, «Sexta ronda».

| # | Decisión |
|---|---|
| S1 | `prob_mujer` = 0,5 |
| S2 | `pesos_orientacion` = 90 / 5 / 5 |
| S3 | Fundadores: sorteo como en un nacimiento, sin forzar |
| S4 | Sexo, orientación y nombre se guardan en la ficha |
| S5 | El panel muestra el sexo, no la orientación |
| S6 | Entre candidatos compatibles, todos pesan igual |
| S7 | **La edad del hombre cuenta: tabla de fertilidad propia del hombre, en `data/`** (no es la recomendada; sus valores son una propuesta nueva, pregunta 12) |
| S8 | Listas de nombres: unas 30 por lista, las propone quien escriba `data/` y las revisa el usuario |
| S9 | Sin diferencia visible por sexo en el greybox |
| S10 | Un colono con nombre neutro concuerda por su sexo |

**Lo que esta propuesta no introduce.** El sexo solo tiene efecto en cinco sitios: quién gesta, con quién se empareja cada colono, de qué lista sale su nombre, la concordancia de los textos (ADR-0027) y la fertilidad que se aplica a cada miembro de la pareja (S7). No cambia atributos, trabajo, necesidades, ocio ni el riesgo de muerte. Cualquier otro efecto sería una decisión nueva.

## Términos nuevos
| En la especificación | Valores | En `data/` y código (ADR-0026) |
|---|---|---|
| `sexo` | `mujer`, `hombre` | `sex`: `female`, `male` |
| `orientacion` | `heterosexual`, `homosexual`, `bisexual` | `orientation`: los mismos tres |
| `prob_mujer` (sustituye a `prob_gestante`) | 0–1 | `female_probability` |
| `pesos_orientacion` | tres pesos | `orientation_weights` |
| `fertilidad_hombre_por_edad` (nueva, S7; `fertilidad_por_edad` pasa a ser la de la mujer) | lista de (edad, fertilidad) | `male_fertility_by_age` (y `female_fertility_by_age`) |
| `nombres_mujer`, `nombres_hombre`, `nombres_neutros` (sustituyen a `nombres`) | listas | `female_names`, `male_names`, `neutral_names` |
| propósitos de azar `sexo` y `orientacion` (sustituyen a `gestante`) | — | `lifecycle.sex`, `lifecycle.orientation` |

**Compatibilidad.** Un colono **admite** a otro si su orientación lo permite: heterosexual, al de otro sexo; homosexual, al del mismo sexo; bisexual, a cualquiera. Dos colonos son **compatibles** si cada uno admite al otro.

| | Mujer het. | Mujer hom. | Mujer bi. | Hombre het. | Hombre hom. | Hombre bi. |
|---|---|---|---|---|---|---|
| **Mujer het.** | no | no | no | sí, con hijos | no | sí, con hijos |
| **Mujer hom.** | no | sí | sí | no | no | no |
| **Mujer bi.** | no | sí | sí | sí, con hijos | no | sí, con hijos |
| **Hombre het.** | sí, con hijos | no | sí, con hijos | no | no | no |
| **Hombre hom.** | no | no | no | no | sí | sí |
| **Hombre bi.** | sí, con hijos | no | sí, con hijos | no | sí | sí |

## Cambios por sección (texto antiguo → texto nuevo)
Las reglas, fórmulas y casos que no aparecen aquí no cambian. Donde el texto vigente dice «la gestante», sigue valiendo: pasa a ser siempre la mujer de la pareja.

### Resumen
- **Antiguo:** «…las parejas con una gestante fértil conciben si no pasan carencias y hay sitio para el hijo…»
- **Nuevo:** «Cada colono nace con un sexo (mujer u hombre) y una orientación (heterosexual, homosexual o bisexual). Los adultos sin pareja se emparejan solos, cada uno según su orientación; las parejas de una mujer fértil y un hombre conciben si no pasan carencias y hay sitio para el hijo…»

### Regla 1. Identidad
- **Antiguo:** «…un **nombre** (de la lista de `data/`, sorteado por clave (semilla, colono, `nombre`); los nombres pueden repetirse; decisión del usuario, 2026-11-27, pregunta 11), […] su pareja actual, y si puede gestar (regla 12; decisión del usuario, 2026-11-27, pregunta 5).»
- **Nuevo:** «…su **sexo** y su **orientación** (regla 12; decisión del usuario, 2026-12-05), un **nombre** (regla 12b; los nombres pueden repetirse), […] y su pareja actual.» Sexo, orientación y nombre se fijan al crear la ficha y no cambian nunca. Los tres se guardan en la ficha (decisión del usuario, 2026-12-06, S4).

### Regla 12. Sexo y orientación (antes «Quién puede gestar»)
- **Antiguo:** «**Quién puede gestar** (decisión del usuario, 2026-11-27, pregunta 5). Cada colono tiene una marca `puede_gestar` fijada al nacer (o al crear a los fundadores) con probabilidad `prob_gestante`, por clave (semilla, colono, `gestante`). Un hijo necesita una pareja con al menos una persona que pueda gestar y que sea fértil (F6).»
- **Nuevo:** «**Sexo y orientación** (decisión del usuario, 2026-12-05; sustituye a la de la pregunta 5). Al crear la ficha de un colono (al nacer o al crear a los fundadores) se fijan:
  - su **sexo**: `mujer` con probabilidad `prob_mujer`, `hombre` en otro caso, por clave (semilla, colono, `sexo`);
  - su **orientación**: `heterosexual`, `homosexual` o `bisexual`, por sorteo ponderado con `pesos_orientacion`, por clave (semilla, colono, `orientacion`), en ese orden.

  El sexo no se hereda ni depende del de los padres; la orientación tampoco. **Solo una mujer puede gestar.** Un hijo necesita una pareja de una mujer y un hombre, los dos fértiles (F6; la fertilidad del hombre, S7). No hay más valores de sexo ni de orientación en el MVP; las listas de valores son cerradas (no son datos).»

### Regla 12b (nueva). Nombre
«El nombre sale de una de tres listas de `data/`, únicas para todos los idiomas (decisión del usuario, 2026-12-05, T6 y N1c): `nombres_mujer`, `nombres_hombre` y `nombres_neutros`. Un colono **heterosexual** toma la lista de su sexo; uno **homosexual** o **bisexual**, la neutra (N1d). Se sortea por clave (semilla, colono, `nombre`) sobre la lista que le toca, después de fijar sexo y orientación. Sin apellidos; el hijo no hereda nombre; los nombres pueden repetirse.»

**Consecuencia que se debe conocer:** un nombre de la lista neutra dice al jugador que ese colono no es heterosexual, y uno de las otras dos listas, que lo es. La orientación queda a la vista en el nombre aunque el panel no la muestre (pregunta 5).

### Regla 13. Formación de parejas
- **Antiguo:** «…Si sale, elige pareja entre los colonos disponibles que cumplan: Vivos, sin pareja, con `edad ≥ edad_pareja_min_anios`, fuera del luto, con diferencia de edad ≤ `diferencia_edad_max_anios` y sin parentesco impedido…»
- **Nuevo:** se añade una condición a la lista: «…sin parentesco impedido **y compatibles con él por orientación (los dos se admiten: regla 12 y tabla de compatibilidad)**…». El resto de la regla no cambia: quién sortea, la probabilidad de F4, la tirada `pareja_elige` sobre la lista de candidatos ordenada por identificador (todos los candidatos compatibles pesan lo mismo: pregunta 6), una pareja por colono y sin separación. Si no hay ningún candidato compatible, no se forma pareja ese día.
- La frase «sin afinidad, que D9 aplaza» se mantiene: la orientación decide quién es candidato, no a quién se prefiere.

**Consecuencias:**
- Hoy cualquier adulto puede emparejarse con cualquier otro. Con el cambio, un colono puede quedarse **sin pareja toda la vida** por falta de candidatos: sexos descompensados por el azar, o un homosexual sin otro compatible en una colonia pequeña.
- Una pareja del mismo sexo no se separa (regla 13) y no tiene hijos: un bisexual emparejado con alguien de su sexo no tendrá hijos.

### Regla 15. Concepción
- **Antiguo:** «…para cada pareja de dos Vivos sin gestación en curso (en orden del identificador menor de la pareja), la persona fértil que puede gestar (si ambas pueden gestar, **de las que cumplen las condiciones 1 y 2 y tienen fertilidad > 0, la de menor identificador**; C19, decidido por el usuario, 2026-11-29; si ninguna, la pareja no concibe ese día) concibe con la probabilidad de F5, con la tirada por clave (semilla, gestante, día, `concepcion`), si:»
- **Nuevo:** «…para cada pareja **de una mujer y un hombre**, los dos Vivos y sin gestación en curso (en orden del identificador menor de la pareja), **la mujer** concibe con la probabilidad de F5 (que usa la fertilidad de la mujer y la del hombre), con la tirada por clave (semilla, gestante, día, `concepcion`), si:» Las condiciones 1 a 3 no cambian («la gestante» es la mujer). **Condición 4:** «**ninguno de los dos** está sorteado para morir ese día (C17)» [PREGUNTA: aplicada la recomendada: simétrica con la mujer; ver pregunta 11]. Una pareja de dos mujeres o de dos hombres no sortea concepción (decisión del usuario, 2026-12-05, N1b).
- **C19 queda sin objeto:** en una pareja con hijos solo hay una persona que puede gestar.

### Regla 16. Parto
- **Antiguo:** «…le pone nombre, sortea `puede_gestar`, y avisa a atributos…»
- **Nuevo:** «…**sortea su sexo y su orientación (regla 12), le pone nombre (regla 12b)**, y avisa a atributos…». En `nacer(hijo, padre, madre, contador)`, la madre es la gestante y el padre, el hombre de la pareja en el momento de concebir.

### Regla 17. Condiciones, no órdenes
- **Antiguo:** «…elegir el nombre, la edad ni el sexo de un colono…»
- **Nuevo:** «…elegir el nombre, la edad, el sexo ni **la orientación** de un colono…». Lo demás no cambia: el jugador sigue sin poder emparejar a nadie.

### Regla 24. Fundadores
- **Antiguo:** «…crea la ficha de un fundador con la edad dada […], sin padres ni pareja, con nombre y marca `puede_gestar`…»
- **Nuevo:** «…sin padres ni pareja, **con sexo, orientación y nombre fijados como en un nacimiento (reglas 12 y 12b), cada uno por su tirada por clave**…». La firma `crear_colono_inicial(edad)` no cambia: `partida/inicio-y-fin` no elige sexo ni orientación. Sorteo por fundador y sin forzar nada (decisión del usuario, 2026-12-06, S3).

### Regla 25. Datos que se publican
- **Nuevo (se añade):** «Por colono, también de los fallecidos, se publican el **sexo** (lo necesita la concordancia de los textos: ADR-0027 D5) y la **orientación**.» Qué enseña la interfaz es la pregunta 5.
- «Embarazada» sigue siendo un estado sin fecha.

### Estados y transiciones
- **Colono, Vivo. Antiguo:** «puede emparejarse y gestar». **Nuevo:** «puede emparejarse y, si es mujer, gestar».
- **Pareja, En pareja. Antiguo:** «Concibe si cumple la regla 15». **Nuevo:** «Si es de mujer y hombre, concibe si cumple la regla 15».
- **Gestación, Sin gestación. Antiguo:** «Pareja de dos Vivos». **Nuevo:** «Pareja de una mujer y un hombre, Vivos».

### Interacción y requisitos para otros sistemas
- **Fila `partida/inicio-y-fin`:** sin cambio de contrato (`crear_colono_inicial(edad)`).
- **Fila `interfaz/capas-de-informacion`:** sale además el sexo (y la orientación, según la pregunta 5).
- **Fila `partida/guardado` y requisito 19:** la ficha incluye sexo y orientación.
- **Requisito 5 (a atributos):** «dos padres conocidos» sigue valiendo; ahora son siempre una mujer y un hombre. Atributos no lee el sexo.
- **Requisito 14 (a inicio y fin):** se añade «sexo y orientación los sortea ciclo de vida, por fundador».
- **Nuevo requisito a `interfaz/idioma-y-textos` (sin escribir):** recibe el sexo de cada colono citado en un texto.

### F5 y F6
- **F5, tabla. Antiguo:** fila `prob_gestante` (0–1, propuesta 0,5). **Nuevo:** la fila sale de F5 y pasa a Parámetros como `prob_mujer`.
- **F5 (decisión del usuario, 2026-12-06, S7: la edad del hombre cuenta).**
  - **Antiguo:** `p_concepcion = min(1, tasa_concepcion_anual × fertilidad(edad_gestante) × dias_naturales_del_dia / 365,25)`.
  - **Nuevo:** `p_concepcion = min(1, tasa_concepcion_anual × fertilidad_mujer(edad_mujer) × fertilidad_hombre(edad_hombre) × dias_naturales_del_dia / 365,25)`. Con la fertilidad de cualquiera de los dos en 0, la pareja no concibe.
  - **Antiguo:** «`fertilidad(edad)` es la interpolación lineal de la tabla `fertilidad_por_edad`…». **Nuevo:** `fertilidad_mujer` es esa interpolación sobre `fertilidad_por_edad` (que no cambia: 16 → 0; 18 → 1; 35 → 1; 45 → 0) y `fertilidad_hombre`, la misma interpolación lineal sobre la tabla nueva `fertilidad_hombre_por_edad` (valores propuestos en Parámetros; 0 fuera del rango).
- **F5, tabla de variables:** la fila `prob_gestante` sale (pasa a `prob_mujer`) y entra `fertilidad_hombre_por_edad` (lista de (edad, fertilidad), `data/`).
- **F5, ejemplo. Antiguo:** «una gestante de 25 años en una pareja que cumple la regla 15: 0,45 × 6,0875 / 365,25 = 0,0075 por día de juego… unos 6 hijos». **Nuevo:** igual con «una mujer de 25 años y un hombre en edad plena»: con la fertilidad del hombre en 1, las cifras no cambian; con un hombre fuera de su meseta se multiplican por su fertilidad.
- **F6. Antiguo:** «`fertilidad(edad)` es la tabla `fertilidad_por_edad` de F5, con edades crecientes y valores de 0 a 1. Una pareja concibe como máximo una vez al día y la gestante solo tiene una gestación a la vez (regla 15).» **Nuevo:** «`fertilidad_mujer` es la tabla `fertilidad_por_edad` y `fertilidad_hombre`, la tabla `fertilidad_hombre_por_edad` de F5; las dos con edades crecientes y valores de 0 a 1. Una pareja concibe como máximo una vez al día y la gestante solo tiene una gestación a la vez (regla 15).»

### Casos límite
- **Caso 10. Antiguo:** «…Si todos son parientes impedidos entre sí (hermanos), no se forman parejas y la colonia se apaga por vejez…». **Nuevo:** se añade «Lo mismo si entre los que quedan no hay ninguna pareja posible de mujer y hombre compatibles.»
- **Caso 19. Antiguo:** «…(por ejemplo, la gestante nunca pasa de la franja fértil)…». **Nuevo:** se añade «o la pareja es del mismo sexo».
- **Caso 16:** se añade «un mod que cambie `prob_mujer`, `pesos_orientacion` o las listas de nombres solo afecta a los colonos que se creen después de la carga; los existentes conservan sexo, orientación y nombre» (depende de la pregunta 4).
- **Caso 27 (nuevo). Si todos los adultos vivos son del mismo sexo:** no nace nadie más. No hay aviso ni texto que lo anuncie (regla 25). La colonia se apaga por vejez salvo que crezca algún niño del otro sexo.
- **Caso 28 (nuevo). Si un colono no tiene ningún candidato compatible:** sigue sorteando cada día y no se empareja. No hay aviso.
- **Caso 29 (nuevo). Si `prob_mujer` vale 0 o 1, o un peso de orientación vale 0:** es válido; con 0 o 1 ninguna pareja tiene hijos. Si los tres pesos valen 0, se rechaza al arrancar.
- **Caso 30 (nuevo). Si una lista de nombres está vacía:** se rechaza al arrancar, aunque con los pesos dados no vaya a usarse.
- **Caso 31 (nuevo). Si el hombre de una pareja ya no es fértil (fertilidad 0 por su edad) y la mujer sí:** la pareja no concibe, y tampoco si el hombre aún no lo es. El hombre no sustituye a otro: el colono no cambia de pareja (regla 13, sin separación). La mujer queda sin hijos hasta que enviude y se vuelva a emparejar (luto, regla 13).

### Parámetros
- **Validación. Antiguo:** «`nombres` no está vacía». **Nuevo:** «`nombres_mujer`, `nombres_hombre` y `nombres_neutros` no están vacías; `pesos_orientacion` tiene los tres valores, ninguno negativo y alguno mayor que 0». Y para la tabla nueva, la validación que ya tiene `fertilidad_por_edad`: edades estrictamente crecientes, la primera `≥ 0`, valores de 0 a 1.
- **Contenido. Antiguo:** `nombres`, «Una lista corta neutral, ampliable por mods». **Nuevo:**

  | Definición | Campos | Valor inicial propuesto |
  |---|---|---|
  | `nombres_mujer`, `nombres_hombre`, `nombres_neutros` | lista de cadenas cada una | Unas 30 por lista, propuestas por quien escriba `data/` y revisadas por el usuario (decisión del usuario, 2026-12-06, S8) |
  | `pesos_orientacion` | `heterosexual`, `homosexual`, `bisexual` | 90, 5 y 5 (decisión del usuario, 2026-12-06, S2) |
  | `fertilidad_hombre_por_edad` | lista de (`edad_anios`, `fertilidad`) | 16 → 0; 18 → 1; 50 → 1; 65 → 0 [PREGUNTA 12: valores propuestos sin base en el diseño anterior; el usuario decidió que la tabla es propia, no sus valores] |

- **Valores. Antiguo:** `prob_gestante` · 0,5 · 0–1 · «Todas las personas pueden gestar» · «Ninguna pareja tiene hijos» · Regla 12. **Nuevo:**

  | Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
  |---|---|---|---|---|---|
  | `prob_mujer` | 0,5 (decisión del usuario, 2026-12-06, S1) | 0,3–0,7 (válido 0–1) | Faltan hombres: pocas parejas con hijos; con 1, ninguna | Faltan mujeres: lo mismo | Reglas 12, 13 y 15 |
  | `pesos_orientacion` | 90 / 5 / 5 (decisión del usuario, 2026-12-06, S2) | heterosexual + bisexual ≥ 60 % | Con mucho peso homosexual, pocas parejas con hijos | Con peso 0, esa orientación no existe | Reglas 12, 12b y 13 |
  | `fertilidad_hombre_por_edad` | 16 → 0; 18 → 1; 50 → 1; 65 → 0 (pregunta 12) | meseta de 1 al menos de 18 a 45 años | Meseta larguísima: ninguna diferencia con hoy | Meseta corta: las parejas dejan de concebir por la edad del hombre y baja la natalidad | Reglas 13 y 15; F5; diferencia de edad máxima de la pareja |

- **Calibración de partida.** El texto vigente supone «tres parejas fértiles» entre los doce fundadores. La cuenta cambia de forma, no mucho de tamaño:
  - **Hoy:** hasta 6 parejas; cada una tiene a alguien que puede gestar con probabilidad 0,75: unas 4,5 parejas con posible gestante, antes de mirar las edades.
  - **Con el cambio** (`prob_mujer` 0,5): las parejas de mujer y hombre son como mucho el menor de los dos grupos; con 12 fundadores, 4,65 de media. Los pesos 90/5/5 lo bajan a algo más de 4. Antes de mirar las edades.
  - La natalidad esperada es parecida, pero con más varianza entre partidas (depende del reparto de sexos). **El soak debe volver a medirla** (CA-55, CA-57) y el texto de calibración se reescribe con sus cifras.
  - **Efecto de la edad del hombre (S7):** con los valores propuestos, los fundadores de 16 a 45 años tienen fertilidad 1 desde los 18 y 0 a los 16 y 17, así que casi no cambia la natalidad inicial. Sí cambia en la colonia vieja: una pareja con un hombre de más de 50 años concibe cada vez menos y deja de hacerlo a los 65, aunque la mujer sea fértil (hoy solo contaba la mujer).
- **Para los modders. Antiguo:** «…y los nombres son datos». **Nuevo:** «…las tres listas de nombres, `prob_mujer` y `pesos_orientacion` son datos. Los valores de sexo y de orientación no: son una lista cerrada.»

### Requisitos de interfaz
- **Panel del colono. Antiguo:** «Nombre, edad en años enteros, etapa en texto, estado…». **Nuevo:** «Nombre, **sexo**, edad en años enteros…» Se muestra el sexo y no la orientación (decisión del usuario, 2026-12-06, S5). Los textos sobre un colono concuerdan con su sexo (ADR-0027 D5).
- **Requisitos visuales:** sin cambio: sin diferencia de silueta por sexo en el greybox (decisión del usuario, 2026-12-06, S9).

### Pendiente de arquitectura
- **Punto 1. Antiguo:** «Las tiradas de muerte, pareja, concepción, nombre y especie…». **Nuevo:** «…de muerte, pareja, concepción, **sexo, orientación**, nombre y especie…». El sorteo de orientación es una elección ponderada exacta, como la de la especie funeraria.
- **Punto 3.** La ficha gana sexo y orientación (estado, entran en el hash).

### Preguntas abiertas (registro)
- **Pregunta 5:** se anota «**Sin efecto desde el 2026-12-05:** el usuario decide que los colonos tienen sexo (opción b, con orientación); ver regla 12».
- **Pregunta 11:** se anota «**Cambiada el 2026-12-05:** tres listas (mujer, hombre y neutra); ver regla 12b».
- **Pregunta 19 (C19):** se anota «**Sin objeto desde el 2026-12-05**».

## Fundadores sin ninguna pareja con hijos
`partida/inicio-y-fin`, caso 6 (decisión del usuario, 2026-11-29: no forzar): hoy, los doce sin `puede_gestar`, (1 − 0,5)¹² = **1/4096**.

Con el cambio hace falta al menos una mujer que admita hombres y un hombre que admita mujeres. Con `prob_mujer` = m y la parte homosexual g, la probabilidad de que falte alguno de los dos es:

`(1 − m(1 − g))¹² + (1 − (1 − m)(1 − g))¹² − g¹²`

| Caso | Probabilidad |
|---|---|
| Hoy | 1/4096 (0,024 %) |
| Solo sexo (m = 0,5, todos heterosexuales) | 2 × 0,5¹² = **1/2048** (0,049 %) |
| m = 0,5 y pesos 90/5/5 (g = 0,05) | 2 × 0,525¹² ≈ **1/1140** (0,088 %) |
| m = 0,5 y pesos 80/10/10 (g = 0,10) | 2 × 0,55¹² ≈ 1/653 (0,153 %) |

**Sí cambia: se duplica como mínimo y, con los pesos propuestos, es unas 3,6 veces mayor.** Sigue siendo rara. Como hoy, la cifra no cuenta las edades (diferencia máxima de 15 años, mujer en franja fértil). Además, una partida con una sola mujer o un solo hombre entre los doce (24/4096 = 0,59 % solo por el sexo) empieza con una única pareja posible con hijos.

La propuesta **mantiene la decisión de no forzar** y actualiza la cifra (decisión del usuario, 2026-12-06, S3). La fertilidad del hombre (S7) casi no la cambia: los fundadores tienen entre 16 y 45 años y el hombre es fértil desde los 18.

## Criterios de aceptación y casos de prueba
`pruebas.md` de ciclo de vida (aprobada; propuesta, no editada):

| Criterio | Cambio |
|---|---|
| CA-01 | «una lista de nombres no vacía» → tres listas no vacías; `prob_mujer` y `pesos_orientacion` con los valores propuestos |
| CA-02 | «su marca `puede_gestar` sale de la tirada por clave (semilla, colono, `gestante`)» → su sexo y su orientación salen de las tiradas `sexo` y `orientacion`, y su nombre, de la lista que le toca |
| CA-21, CA-22, CA-23, CA-24 | El arnés fija sexos y orientaciones compatibles para que los candidatos lo sigan siendo; el resultado esperado no cambia |
| CA-25 a CA-28, CA-30 | «una pareja de dos Vivos, una gestante de…» → «una pareja de una mujer de… y un hombre de [edad con fertilidad 1]»; las cifras no cambian |
| CA-29 | Se reescribe: GIVEN una pareja de dos mujeres, o de dos hombres, o de mujer y hombre con la mujer de 45 años, o con el hombre de 65 años WHEN corre el paso diario THEN no concibe aunque la tirada sea 0 |
| CA-32 | «la marca `puede_gestar` por clave» → sexo y orientación por clave y nombre de la lista que le toca |
| CA-55, CA-57 | Se vuelven a ejecutar; el umbral «al menos 30 hijos» de CA-55 se revisa con el soak. La semilla 7 puede dejar de servir |
| CA-59 | Se añaden: una de las tres listas vacía; pesos negativos o los tres a 0 |
| CA-63 | La ficha guardada incluye sexo y orientación |
| CA-64 | Cita la regla 12: sigue valiendo |
| CA-67 | El panel muestra el sexo (pregunta 5) y sus textos concuerdan con él |
| CA-80, CA-35, CA-36, CA-56 | Sin cambio (la gestante es la mujer) |
| CA-82 | **Se retira** (C19 sin objeto) |
| «Preguntas abiertas que cambian criterios» | Líneas de las preguntas 5, 11 y 19, al día |

**Criterios nuevos propuestos:**
- **CA-84.** GIVEN 10.000 fichas creadas con semilla 1 y los valores propuestos WHEN se cuentan THEN las mujeres son entre el 48,5 % y el 51,5 %, y las orientaciones, 90 ± 1 %, 5 ± 0,7 % y 5 ± 0,7 %; con la misma semilla, dos ejecuciones dan lo mismo. Regla 12; automático.
- **CA-85.** GIVEN un colono que sortea pareja y un candidato de cada combinación de sexo y orientación WHEN se forma la lista de candidatos THEN contiene exactamente los de la tabla de compatibilidad. Regla 13; automático (36 combinaciones).
- **CA-86.** GIVEN un colono cuyos únicos candidatos no son compatibles WHEN su tirada de pareja sale THEN no se forma pareja y no hay aviso. Caso 28; automático.
- **CA-87.** GIVEN una mujer bisexual emparejada con una mujer, las dos fértiles, sin carencias y con plaza libre WHEN pasan 10 años THEN no hay ninguna gestación. Regla 15; automático.
- **CA-88.** GIVEN colonos de las seis combinaciones WHEN se les pone nombre THEN el heterosexual lo tiene de la lista de su sexo y los demás de la neutra; el nombre es el mismo en cualquier idioma del juego. Regla 12b; automático.
- **CA-89.** GIVEN la lista de comandos del jugador y de `ModApi` WHEN se revisa THEN ninguno fija ni cambia el sexo, la orientación, el nombre ni la pareja de un colono. Regla 17; automático.
- **CA-90.** GIVEN una partida guardada y un mod que cambia `prob_mujer`, los pesos y las listas WHEN se carga THEN los colonos existentes conservan sexo, orientación y nombre, y los nuevos usan los valores del mod. Caso 16; automático.
- **CA-91.** GIVEN una colonia cuyos adultos son todos hombres WHEN pasan 30 años THEN no nace nadie, no hay aviso y no se declara la extinción hasta que muere el último. Caso 27; automático.
- **CA-92.** GIVEN una pareja con una mujer de 25 años y un hombre cuya edad da fertilidad 0,5 en `fertilidad_hombre_por_edad` WHEN se calcula `p_concepcion` THEN vale la mitad que con el hombre en fertilidad 1 (F5), y con fertilidad 0 no hay concepción. Regla 15, caso 31; automático.
- **CA-93.** GIVEN `fertilidad_hombre_por_edad` con edades no crecientes o valores fuera de 0–1 WHEN se arranca THEN se rechaza con un error de carga. Parámetros; automático.
- **CA-94.** GIVEN una pareja de mujer y hombre en la que alguno está sorteado para morir ese día WHEN corre el paso diario THEN no concibe. Regla 15, condición 4; automático.

`pruebas.md` de `partida/inicio-y-fin` (aprobada):
- **CA-23. Antiguo:** «GIVEN doce fundadores todos sin `puede_gestar` (sorteo forzado)…». **Nuevo:** «GIVEN doce fundadores sin ninguna pareja posible de mujer y hombre compatibles (sorteo forzado: los doce del mismo sexo)…»; el resto igual.
- **CA-26:** sin cambio.

`pruebas-panel-del-colono.md` (aprobada):
- **CP-12:** sin cambio de comportamiento; el texto concuerda por sexo. Criterio nuevo si el panel muestra el sexo (pregunta 5).

## Inventario de lo que cita lo que cambia
Hecho con Grep el 2026-12-06 sobre `docs/`, `production/`, `data/`, `src/` y `tests/`: `puede_gestar`, `prob_gestante`, «gestar», «gestante», «embaraz», el propósito `gestante`, `nombre` y `nombres`. Solo lista y clasifica; la principal ejecuta `/propagate-design-change`.

**En `src/`, `tests/` y `data/` no hay nada:** ciclo de vida no tiene código, tests ni datos. El único propósito de azar en código es `partida.fundador`.

| Documento | Estado | Dónde | Efecto probable |
|---|---|---|---|
| `colonos/ciclo-de-vida/especificacion.md` | aprobado | Resumen; reglas 1, 12, 13, 15, 16, 17, 24, 25; estados; F5, F6; casos 10, 16, 19; Parámetros; interfaz; Pendiente 1 y 3; preguntas 5, 11 y 19 | **Cambia** (esta propuesta) |
| `colonos/ciclo-de-vida/pruebas.md` | aprobado | CA-01, 02, 21–30, 32, 55, 57, 59, 63, 67, 82; líneas de las preguntas 5, 11 y 19 | **Cambia** (sección anterior) |
| `colonos/ciclo-de-vida/revisiones.md` | registro | Líneas 61, 65 y 82 | Sin cambio: es historia. Nueva entrada al aplicar |
| `partida/inicio-y-fin/especificacion.md` | aprobado | Regla 8 («la marca `puede_gestar` la sortea ciclo de vida con `prob_gestante`») | **Cambia:** «el sexo y la orientación los sortea ciclo de vida» |
| | | Caso 6 (≈ 1/4096) | **Cambia:** condición y cifra nuevas (sección anterior) |
| | | Parámetros de otros sistemas (`prob_gestante`) | **Cambia:** `prob_mujer` y `pesos_orientacion` |
| | | Decisiones cerradas («sin forzar gestantes») | **Cambia** la redacción; la decisión, según la pregunta 3 |
| | | Caso 8 («gestante») | Sin cambio |
| `partida/inicio-y-fin/pruebas.md` | aprobado | CA-23 | **Cambia**. CA-26, sin cambio |
| `partida/inicio-y-fin/revisiones.md` | registro | Líneas 40 y 42 | Sin cambio: es historia |
| `interfaz/capas-de-informacion/panel-del-colono.md` | aprobado | Regla 6 (Identidad), caso 20, tablas de dependencias | **Cambia** si el panel muestra el sexo (pregunta 5); «Embarazada» no cambia |
| `interfaz/capas-de-informacion/pruebas-panel-del-colono.md` | aprobado | CP-12 | Sin cambio; criterio nuevo según la pregunta 5 |
| `docs/20-arquitectura/requisitos-tecnicos.md` | registro TR | TR-ciclo-001 («muerte, pareja, concepción, nombre y especie») | **Cambia** el enunciado: añade sexo y orientación. Sigue resuelto por ADR-0005 |
| | | TR-ciclo-003 y TR-ciclo-006 (ficha, gestación) | Sin cambio de enunciado; la ficha crece dos campos |
| `adr-0005-azar-determinista.md` | aprobado | Pauta de nombres (`gestante`, `nombre`) | **Nota posterior:** `gestante` desaparece; entran `sexo` y `orientacion` |
| | | Pauta de `Chance` (`prob_gestante`) | **Nota posterior:** `prob_mujer`; la orientación usa la elección ponderada |
| | | «Lo derivable no se guarda: […] nombre o `puede_gestar`» | **Nota posterior** según la pregunta 4 (la propuesta los guarda) |
| `adr-0012-guardado-y-carga.md` | aprobado | Tabla de secciones («Colonos y ciclo de vida») | Sin cambio: no enumera campos |
| `adr-0026-identificadores-en-ingles.md` | borrador | Fila de propósitos (`gestante` → `pregnancy`) | **Hecho en esta sesión:** nota y nombres nuevos |
| `adr-0027-traduccion.md` | borrador | Restricciones, D1, D5, pregunta N1 | **Hecho en esta sesión** |
| `production/informes/decisiones-2026-12-05.md` | informe | Quinta ronda | Sin cambio: es el origen |
| `production/stories/estado-de-la-partida/historia-008-…` | bloqueada | CA-26 («gestante») | Sin cambio |
| `production/stories/azar-determinista/historia-003` y `004`; `entidades/historia-001`, `002` y `010` | hechas o en curso | Enlazan la especificación (comparaciones exactas, F7, identificadores, bajas) | Sin cambio de alcance. Sus enlaces apuntan a una especificación que se reaprueba |
| `production/stories/registro-de-contenido/historia-014-…` | — | `nombre` del manifiesto de mod | No relacionado |
| `docs/00-vision/descripcion-del-juego.md` | del usuario | §6: «Hay nacimientos y emparejamientos» | Sin contradicción. No nombra sexo ni orientación: el usuario decide si lo añade |
| Especificación `interfaz/idioma-y-textos` | sin escribir | — | Debe recoger la concordancia por sexo y que los nombres no se traducen |
| Épica de ciclo de vida | sin crear | — | Nace ya con el cambio |

## Colisiones con otras reglas
- **`partida/inicio-y-fin`:** las de la tabla. Además, su regla 8 fija el orden de creación de los fundadores (índice 1 a 12): el sexo de cada uno depende de su identificador, así que el reparto es el mismo para una semilla dada.
- **`colonos/atributos-y-habilidades`:** ninguna. La herencia usa los dos padres sin distinguirlos; sus ejemplos («una hija hereda la destreza de su madre») siguen valiendo. Su caso 13 (un solo padre) sigue sin darse. **No hay atributos que dependan del sexo** y esta propuesta no los añade.
- **`colonos/necesidades`:** ninguna. «Familias juntas» (su regla 16) trata a la pareja como hoy, sea cual sea su sexo. La gestación sigue sin efecto en las necesidades.
- **`colonos/ocio`:** ninguna. No lee la pareja; su opción de herencia de intereses por familia no depende del sexo.
- **`colonos/trabajo`:** ninguna. La asignación no lee el sexo.
- **`interfaz/avisos`:** `colono_fallecido` nombra al colono: su texto concuerda por sexo (ADR-0027). El catálogo no cambia.
- **Pilares y criterio «sin predicciones»:** ningún texto dice que una pareja no puede tener hijos ni que alguien no encontrará pareja; solo se publican hechos (sexo, pareja, «Embarazada»).
- **Mods:** un mod de datos puede cambiar probabilidades y listas, no añadir valores de sexo u orientación. Un mod de código no puede fijarlos (no hay comando).

## Preguntas abiertas
Las preguntas 1 a 10 de la primera versión las respondió el usuario el 2026-12-06 (tabla «Sexta ronda» arriba); ya no hay nada abierto de ellas. Quedan dos, nacidas de la respuesta a la 7 y de la regla 15. La primera opción es la recomendada y es la que el texto aplica.

11. **Condición 4 de la regla 15 con el hombre.** [PREGUNTA: aplicada la recomendada] (a) Ninguno de los dos está sorteado para morir ese día, simétrico con la mujer (C17) / (b) Solo la mujer, como hoy: si el hombre muere ese día, el hijo nace igual y su padre figura fallecido.
12. **Valores de `fertilidad_hombre_por_edad`.** [PREGUNTA: aplicada la recomendada] (a) 16 → 0; 18 → 1; 50 → 1; 65 → 0: meseta larga, el hombre deja de concebir mucho después que la mujer (45) / (b) La misma tabla que la mujer (16 → 0; 18 → 1; 35 → 1; 45 → 0), pero como parámetro propio y ajustable / (c) Otros valores.
