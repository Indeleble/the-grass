---
titulo: Registro de revisiones — Vegetación
sistema: ecologia/vegetacion
estado: borrador
fecha: 2026-11-27
relacionados:
  - ./especificacion.md
  - ./pruebas.md
---

# Registro de revisiones — Vegetación

## Cambio admin (2026-12-03): ADR-0022, ADR-0023 y confirmaciones
Fuente: «Propagaciones» de ADR-0023. La foto del microclima se lee por la celda de microclima (8 m) del sitio, sin interpolar (Interacción, F5, Dependencias). Prueba CA-69. `estado` sin cambios.

## Cambio admin (2026-11-30): propagación de cultivos/transporte
Fuente: `agricultura/cultivos` (propuesta 1, pregunta 14; aprobada). `estado: aprobado` se mantiene. Regla 18: una celda con un cultivo anual en curso no es libre para la herbácea ni la dispersión. F7 (`c_cult`) y F8 (`T_cultivos`): se leen del cierre de ayer; los perennes cuentan con la cobertura y el consumo de su especie, sin suma de cultivos. `[PREGUNTA: aplicada la recomendada — sin escarda en el MVP; la alternativa (malas hierbas conviven) queda descartada por el usuario, pregunta 14]`. Pruebas: pendiente de añadir un criterio de la celda con cultivo no libre (propuesta para la principal o una sesión de pruebas).

## Cambio admin (2026-11-30): casos de prueba de la propagación de cultivos/transporte
`pruebas.md`: añadidos CA-64 y CA-65 (regla 18: celda con cultivo anual en curso no libre para herbácea ni dispersión; vuelve a serlo al cosechar o abandonar) y CA-66 (lectura de `c_cult` y `T_cultivos` del cierre de ayer, sin sumar los perennes; el nopal plantado cuenta como planta de vegetación). Sin cambio de la especificación ni de `estado`.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Confirmado sin cambios en el contenido: en la opción C se tala un árbol por acto (nada de talar varias plantas con un comando, que era de la B), el comando talar y su rendimiento (F11) no cambian, y todas las tasas de vegetación (crecimiento, vigor, rebrote, `recuperacion_vigor_tala_dia`) siguen por día natural × `factor_calendario`. Los talas de los colonos pasan a ir ×k por día de juego, igual que el rebrote, así que el cociente tala/rebrote queda en cifras reales (la leña del año 1 pide 213 talas por año natural, y no las 31 de antes, frente al mismo rebrote). Las muestras de helada y calor siguen por día de juego. `estado` sin cambios; especificación y pruebas intactas.

Dos revisiones independientes (2026-11-27): la primera, NEEDS REVISION con seis bloqueos que decidió el usuario; la segunda, ligera (lean), **APPROVED** (entrada al final). El `estado:` lo cambia el usuario.

## Redacción inicial — 2026-11-27 — sin veredicto de revisión
Modo: `/design-system` sin usuario interactivo (sesión en paralelo `vegetacion`), lentes de world-builder, systems-designer, economy-designer, technical-artist, qa-tester y creative-director aplicadas por el autor.
Estado: borrador completo, con 19 preguntas abiertas (más 6b y 13b) que decide el usuario.
Autorrevisión del autor (no sustituye a `/design-review`):
- Todas las secciones tienen contenido; cada fórmula tiene tabla de variables, rango de salida y ejemplo; cada caso límite tiene resolución o una [PREGUNTA]; cada dependencia tiene interfaz; cada [PREGUNTA] del texto está en «Preguntas abiertas».
- Veredicto de pilares del autor: CONCERNS (ver el informe de la sesión). En el MVP, sin reforestación ni semillas de fuera, las especies húmedas (D24) no pueden aparecer; los valores de las especies son análisis propio sin fuente.
- Propagaciones que pide a documentos aprobados (las aplica la sesión principal): hidrología (los coeficientes `mejora_veg`, `sombra_veg` y `sombra_orilla` pasan a vegetación; definición de `cobertura_orilla`), generación (la regla 8 cita la condición de colocación de vegetación y el rango de edades de colocación adulto de las especies de arranque), recursos y terraformación (las cantidades de una planta dependen de su tamaño y de su estado, F11).

## Decisiones del usuario aplicadas — 2026-11-27
Sesión: aplicar-sve (rama `sesion/aplicar-sve`) · Estado de la especificación: borrador (sin cambio).
Resumen: el usuario eligió la opción recomendada en las 19 preguntas (y en 6b y 13b). Todas pasan a «Resuelta (usuario, 2026-11-27)», con su número, porque otros documentos las citan. Se confirman: fantasía de cuidar sitios y verde que sigue al agua (1); hay dispersión y germinación en el MVP y no llegan semillas de fuera del valle (5 y 9); caducifolias con cobertura reducida en invierno, y cómo se distingue en la vista una caducifolia en invierno de una planta muerta lo fija el art-director (7).
- **Contrato con suelo alineado** (S1 a S6; mismo texto que la regla 15 de suelo): la fertilidad es la salud del suelo 0–100; el aporte de materia orgánica se publica en **kg por celda y día natural** (`aporte_publicado` = `aporte_mo` / Δ, F10); las fijadoras actúan con el parámetro nuevo `factor_aporte_fijadora` (propuesta: 2), sin lectura de presencia; la herbácea de una celda terraformada entra como aporte (S4); orden de la fase 3 hidrología → suelo → vegetación → cultivos (S5); tolerancias de pH aplazadas (S6). `fertilidad_provisional` desaparece.
- `mejora_veg`, `sombra_veg` y `sombra_orilla` pasan a vegetación con los mismos valores (10); se acepta la definición de `cobertura_orilla` para hidrología (11).
- Montón suelto: no germina (12); banco de semillas en toda celda de tierra libre, también la excavada (15); retirada por obra sin rebrote (6); el consumo de cultivos lo suma vegetación (19).
- **Pruebas:** nuevos CA-43 a CA-52; condiciones comunes cambiadas (fertilidad = salud de suelo); CA-36 cita la pregunta 20.
- **Preguntas nuevas (no decididas):** 20 (fertilidad de las especies frente a la escala de suelo: se bajó como propuesta `fertilidad_min`/`fertilidad_opt` de chopo, sauce, junco y romero para que las plantas de arranque no mueran de entrada) y 21 (tolerancia por especie al pH y a la sal).
- **Aviso de calibración:** con la hojarasca y la biomasa propuestas, el aporte en kg convertido por suelo sale muy por debajo del objetivo de suelo (erial a fértil en unos 10 años); se calibra con el soak.
- **Sigue provisional:** viabilidad visible al plantar (13b) con ciclo de vida y reforestación; comandos talar, retirar y plantar con recolección, terraformación y ciclo de vida; cultivos (cobertura y consumo = 0 hasta que exista).
- Propagaciones para la principal: hidrología (los tres coeficientes, `cobertura_orilla` y `radio_orilla_m`, `humedad_campo_pct` por sustrato), `partida/tiempo` (orden de la fase 3 con suelo), clima (cobertura 0 en muro y roca), generación y recursos (F11). No cambia ningún `estado`.

## Decisiones del usuario aplicadas — 2026-11-27 (preguntas nuevas de suelo, vegetación y almacenamiento)
Estado de la especificación: borrador (sin cambio).
- **Pregunta 20 → Resuelta, opción (a):** se mantiene la bajada de `fertilidad_min`/`fertilidad_opt` de chopo (5–30), sauce (5–30), junco (5–25) y romero (0–20); CA-36 lo comprueba.
- **Pregunta 21 → Resuelta:** tolerancia por especie al pH y a la sal aplazada a `agricultura/cultivos` o `ecologia/estado-ecologico`; en el MVP las especies actúan solo por la salud del suelo.
- «Preguntas abiertas»: las preguntas 1 y 2 estaban duplicadas con su texto original; queda una sola vez cada una, resuelta. Total de preguntas abiertas: 0.
- Pruebas: la nota inicial y CA-36 citan 20 y 21 como resueltas.
- Sigue pendiente la calibración del aporte de materia orgánica con el soak (ver aviso anterior).

## Revisión — 2026-11-27 — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: world-builder, systems-designer, qa-tester, economy-designer, technical-artist; síntesis del creative-director (sin ux-designer ni ai-programmer: la interfaz es mínima y no hay ciudadanos) · Re-revisión: no (primera)
Bloqueos: 6 · Recomendaciones: ~25 · Veredicto anterior resuelto: primera
Resumen: la estructura, las fórmulas y los ejemplos numéricos son correctos (rehechos F1–F12 y 14 criterios, todos cuadran) y el diseño cumple los pilares 2 y 5. Pero con los números propuestos las plantas de arranque mueren de entrada, el suelo se empobrece bajo la vegetación, talar cada año es lo mejor sin coste y F10 crea masa cuando Δ cambia. Sin ventana: solo se aplicaron correcciones de una única lectura; las decisiones quedan para el usuario (informe de la sesión).
Hallazgos:
- [BLOQUEO] Reglas 7–8, F3–F4, catálogo, CA-36/CA-39: con H_ef = 10 del erial y salud inicial 2,5 (grava) / 7,5 (arena), chopo y sauce dan v = 0 en grava y ≤ 0,10 en arena; retama, romero y nopal en grava, v = 0,06–0,17 < `v_estres`; la ribera generada cae en lecho de grava o franja de arena. La afirmación de que «no mueren de entrada» (catálogo; pregunta 20) es falsa y CA-36 y CA-39 fallan por construcción. [world-builder W1–W2, systems-designer S4]
- [BLOQUEO] Regla 3, F10, pilar 1: el aporte de materia orgánica (p. ej. 8,4·10⁻⁵ %/día bajo un soto de chopo) es menor que la mineralización de suelo (`k_mineralizacion` 0,0004 → 2,7·10⁻⁴ %/día): equilibrio MO ≈ 0,25 %, salud ≈ 6; el soto muere en décadas y la sucesión no ocurre. Probable origen en suelo. Lo corrobora economía (+3 de salud/estación exigiría `factor_aporte_fijadora` ≈ 30, fuera de 1–5). [world-builder W3, economy-designer]
- [BLOQUEO] Reglas 14 y 21, F11, línea 58 y caso límite «talar a matarrasa» (l. 451): talar cada año rinde 1,9–2,6 veces más leña por planta que esperar a la adulta; F11 paga por S/`s_madurez` aunque la planta acabe de rebrotar a 0,15 (0,033 m³ de leña de chopo por tala sin crecimiento; varias talas en un paso); y «si se tala demasiado a menudo las cepas dejan de brotar» no tiene mecanismo. [systems-designer S2, economy-designer E1/E3]
- [BLOQUEO] F10, contrato S2, CA-43: `aporte_publicado` = `aporte_mo` / Δ del día; suelo multiplica por su Δ del día siguiente. El día 1 (Δ = 4,5656) se lee el día 2 (Δ = 6,0875): +33 % de masa, contra el pilar 3. [systems-designer S3, qa-tester]
- [BLOQUEO] Regla 14 y F1: el rebrote devuelve S a `s_rebrote` y la raíz (`alcance_raiz_m` × S) pasa de 15 m a 2,25 m: un chopo talado a 10 m del agua la pierde y muere en unos 100 días. Contradice «la raíz ya está hecha». [systems-designer S1]
- [BLOQUEO] Regla 15, F8, pregunta 15: en una celda excavada sin suelo F = 0 → f_suelo_herb = 0 → h_obj = 0; la herbácea está anulada, no «frenada». [world-builder W4]
- [RECOMENDADO] F3: el producto de cuatro factores castiga dos veces (tres factores a 0,5 dan v = 0,125, en estrés); alternativa: mínimo de los factores (da también la causa única para la interfaz). [systems-designer S5]
- [RECOMENDADO] Regla 27: falta H_ef inicial de las plantas germinadas y plantadas (propuesta: H_raiz del día). [S6]
- [RECOMENDADO] F5: el recorte a 1 se aplica antes de restar el anegamiento y rompe el invariante de tiempo; calcular la tasa neta y recortar una vez. [S7]
- [RECOMENDADO] Regla 24, F3, F7: el paso depende del orden de identificador (la sombra lee el S ya actualizado de las vecinas); usar la foto de S del inicio del paso. [S8, technical-artist]
- [RECOMENDADO] F12/regla 26: n = ⌊propágulos × σ⌋ y el sorteo de edad máxima desplazan los sorteos siguientes; sortear siempre `propagulos_por_anio` tríos y un subflujo por (año, especie, planta). [S9]
- [RECOMENDADO] F6/F10: el 365 debería ser `dias_anio_natural` (365,25, tiempo); el 5000 como «sin máximo», un campo opcional; definir sobre qué se aplica `fraccion_tocon`; F10 no incluye la herbácea terraformada ni lo restante al desaparecer. [S10–S11]
- [RECOMENDADO] Regla 14: la tala debe usar mín(S, `s_rebrote`) (no sube una plántula) y `factor_rebrote` solo si S > `s_rebrote`. [E2]
- [RECOMENDADO] F4: excluir d_agua = 0 salvo `germina_en_agua`; campo de rol de la especie (arranque, ribera, dispersa) o deducirlo de `madera_m3` > 0 (el nopal 0–5000 entra en la ribera; chopo y taray como «dispersas» con madera > 0 chocan con la generación). [W5–W6]
- [RECOMENDADO] Regla 21 y tabla de interacción: «aviso de zona modificada» solo consta en generación (Datos que expone, dueño terraformación); terraformación debe nombrarlo (propagación). La herbácea de una celda excavada se pierde (suelo, regla 7) en vez de volver al suelo (pilar 3). [W7]
- [RECOMENDADO] Clima l. 161 dice que vegetación lee humedad ambiental y viento; vegetación solo lee mínima y máxima locales: alinear clima. La umbría no tiene efecto en el modelo: declararlo aplazado (afecta a especies húmedas, fuera del MVP). [W8–W9]
- [RECOMENDADO] Economía: tabla de leña sostenible por planta y año en la especificación; pregunta a `colonos/necesidades` por m³ por colono e invierno (sin ella no se sabe si existe la tensión de D35); un soto talado cada año nunca llega a adulta ni dispersa (documentar y medir con soak; CA-37 tala solo una vez); el residuo de una tala queda en montón sin sumidero y bloquea germinación (propuesta a recursos: que se pudra); la retama del erial pesa más que el soto en leña. [E4–E6]
- [RECOMENDADO] Regla 19, F7: la copa solo cuenta si cubre el centro de una celda → escalones y matas pequeñas sin cobertura; proponer «fracción del área de la celda». Sin tope de plantas (`distancia_min_m` 0,5 admite millones) y la herbácea es una capa de ~64 millones de celdas en 8 km con celdas de 1 m: cifra objetivo y coste en el ADR. Escala visual (altura ∝ S) vs simulada (radio ∝ √S), caída de hoja instantánea (`fen` continuo), popping por etapa, nopal procedural frente a su caché, estados sin señal sin color en nopal y junco, MultiMesh sin comprobar en 4.7, trozos sucios. [technical-artist T1–T11]
- [RECOMENDADO] pruebas.md: CA-09/CA-10 fijar v = 1 y añadir Inundado; CA-17 «H_ef = 12» exige inyectar H_ef; CA-08/CA-13 y el día 1 (Δ = 4,5656); CA-12 `tolerancia_balance_frac` no definida en vegetación; CA-14, CA-15, CA-21, CA-25, CA-26, CA-46, CA-47, CA-48, CA-52, CA-34 con cifras; CA-37 y CA-38 sin umbral binario; CA-39 sin chopos a > 15 m (la generación los coloca a 0–15 m): plantar 10 con SimCli y exigir N ≥ 10; CA-28/CA-29/CA-30 fronteras y validaciones que faltan; CA-23 «lo que le queda» (masa o volumen); CA-42 es automático; falta soak de coste y memoria; IDs CA-43 a CA-52 colocados entre CA-33 y CA-34 (reordenar); sin criterio: R4, R6 con S < 1, R9 calor, R11, R14/`factor_rebrote`, R18 (junco en agua), R24/F0, R26 (especie de mod), R27, F10 hojarasca, F12 (sorteos siempre), estrés con Δ grande, edad máxima de plántula, rebrote que muere, retirar tocón, orden de comandos, límite del mapa, guardado el día de una dispersión. [qa-tester]
Correcciones aplicadas en esta revisión (una única lectura, sin cambio de diseño):
- Especificación, regla 24 y pregunta 18: «declararlo en `partida/tiempo` es propagación» → ya declarado (tiempo, regla 12 y dependencias; verificado).
- CA-49: las cifras 0,2/0,2/0,4 se leían como cobertura; son la fracción de F7: ahora 0,12/0,12/0,20 y 0,40 para la retama.
- CA-50: con `radio_orilla_m` = 4 la celda a 8 m no discriminaba; ahora celdas a 3 m (0,6) y a 5 m (0,2).
- CA-24: «se pudre por completo» no termina con una exponencial; ahora 100 pasos y conservación Σ aporte + restante = inicial.
Desacuerdos entre especialistas: ninguno de fondo. Para la tala del bloqueo 3 los dos proponen cosas distintas (daño por tala en σ; F11 no lineal; pagar solo lo crecido): se deja al usuario.
Huellas (git hash-object):
- docs/10-sistemas/ecologia/vegetacion/especificacion.md: 2e46304573cadce206353163f86ba2bd39ae551e (tras las correcciones; antes de ellas, 7ed69b51254b4fa781184540deab8617df86f2e3)
- docs/10-sistemas/ecologia/vegetacion/pruebas.md: b56c5cd3843e5ae405d3cdf595762748b4494e23 (antes, b12de45115e119a591270a59d8d5537c5a326835)
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- .claude/skills/design-review/SKILL.md: 39db36cb7a28ef2f2ba97db7f7cdae5c9bfd93ca
- docs/10-sistemas/mundo/suelo/especificacion.md: 30d84d51c05ff902e6053163ed6cd7cf7fb9a670
- docs/10-sistemas/agua/hidrologia/especificacion.md: 167b52d9926c8a57546b722ed32c95345713b96e
- docs/10-sistemas/mundo/clima/especificacion.md: 83e53b245a5a558bc1fbdbe0b31e50d907f91d35
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: da3ee6ed996a615ffb4c9cc40cf76211a7665a8d
- docs/10-sistemas/mundo/terraformacion/especificacion.md: b8eb0cfa1b5e05d5f66bb7f3273b15d0b9c11251
- docs/10-sistemas/partida/tiempo/especificacion.md: 58e1ee4a93c3aa5ca909660fcce30846cc8a57d2
- docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md: a5a04821f1d1eed7df22693a95d6484c5748f025

## Decisiones del usuario aplicadas — 2026-11-27 (tras la primera revisión)
Sesión: aplicar-rev1 (rama `sesion/aplicar-rev1`) · Estado de la especificación: borrador (sin cambio) · Re-revisión: pendiente (lean, tras estas decisiones).
Resumen: el usuario eligió la opción recomendada en todas las decisiones pendientes de la primera revisión (6 bloqueos), con una ampliación de diseño en la 1: el **paradigma de la viabilidad continua**. Entran como preguntas 22 a 28; las 29 a 31 son nuevas y quedan abiertas.
- **22 · paradigma y plantas de arranque (decisión 1a + ampliación).** La viabilidad es el mínimo de los factores (F3) y escala la tasa de crecimiento (factor v) y el tamaño potencial S_pot = mín(1, v / `v_pleno`) (F6); `v_estres` baja a 0,15 y `v_germinacion` a 0,2; F4 exige f_suelo ≥ `v_germinacion` con la salud inicial. Reglas 7, 9, 10, 8, 15 y 27 reescritas. Catálogo recalculado: fertilidad mín 0 en todo y máx 5–15 (chopo, sauce y romero 10; taray, retama y tomillo 5; nopal 8; junco 15), márgenes de humedad 10–20 (chopo, sauce, retama y romero 20; tomillo 15), banda de agua del chopo 0–12 m y del sauce 0–6 m. **Comprobación con cifras** (tabla de la especificación): todas las plantas de arranque viven en grava y arena, con v mínima 0,25 frente a `v_estres` 0,15 (antes, v = 0 y 0,06–0,17); S a los 12 años de un chopo plántula: 0,900 / 0,772 / 0,147 con v = 1 / 0,75 / 0,25.
- **23 · decisión 2a.** `factor_aporte_fijadora` 3 (rango 1–10); `k_mineralizacion` baja en suelo (0,00005); criterio conjunto de soak CA-60 (suelo CA-11d).
- **24 · decisión 3a.** `dano_tala` 0,5 (σ), `s_base` y solo se paga lo crecido desde el rebrote (F11), `S ← mín(S, s_rebrote)`. Estados y casos límite.
- **25 · decisión 4a.** `aporte_publicado` = `aporte_mo`, kg por celda y paso (F10, S2).
- **26 · decisión 5a.** `S_raiz` (F1, regla 6).
- **27 · decisión 6a.** `f_suelo_min_herb` 0,05 (F8, regla 15).
- **28 · decisión 7.** Cobertura por fracción del área de la celda (F7, regla 19; la hojarasca sigue la intersección de la copa, F10); viabilidad como mínimo (F3); umbrales binarios para CA-37 y CA-38.
Cambios coherentes con el paradigma: cobertura (menor tamaño, menos cobertura), madera, leña y residuo por planta (F11: g = lo crecido), aporte de materia orgánica (hojarasca ∝ área de copa), rebrote y tala, herbácea (F8, mínimo de factores).
Pruebas: recalculados CA-04, CA-07, CA-08, CA-11, CA-15, CA-19, CA-29, CA-30, CA-36 a CA-39, CA-43, CA-44 y CA-47; nuevos CA-53 a CA-60 (viabilidad de arranque, crecimiento y tamaño potencial, tala de lo crecido, `dano_tala`, `S_raiz`, herbácea, soak conjunto).
**Preguntas nuevas, sin elegir:** 29 (tamaño inicial de las plantas generadas en sitios pobres), 30 (el monte bajo anual rinde unas 3,6 veces más que esperar) y 31 (tope de plantas y coste de la herbácea, rol de especie y consumo de leña, que es de `colonos/necesidades`).
**Siguen pendientes, sin tocar** (recomendaciones de la revisión que no eran decisiones del usuario): `dias_anio_natural` en lugar de 365, recorte único de σ, foto de S al inicio del paso, sorteos de dispersión y de edad máxima, H_ef inicial de las plantas plantadas, `d_agua` = 0, propuestas a terraformación, clima y recursos, tabla de leña sostenible y varias de pruebas.md. Propagaciones a documentos aprobados (para la principal): generación (banda de agua del chopo, 15 → 12 m), terraformación (nombrar el aviso de zona modificada), clima (línea 161), recursos (que el residuo de una tala se pudra).
Huellas: no se calcularon (sin shell de hash; las tomará la re-revisión).

## Decisiones del usuario aplicadas — 2026-11-27 (preguntas tras la primera revisión)
Sesión: principal, modo admin · Estado de la especificación: borrador (sin cambio). Cierran las preguntas 29 a 31; no queda ninguna abierta.
- **29, opción (a):** la planta generada arranca con el tamaño de su edad y no encoge (V16 y V21 de generación se cumplen). Solo se quitan las marcas de «pregunta abierta».
- **30, opción (b):** tras una tala, el vigor de la cepa se recupera despacio: parámetro nuevo `recuperacion_vigor_tala_dia` (provisional, 0,001 por día natural, rango 0,0003–0,02; unos 500 días naturales para recuperar los 0,5 de `dano_tala`). F5 (ρ según la cepa esté en recuperación de tala), F11, regla 9 y 14, tabla de parámetros y caso límite del monte bajo. **Ejemplo recalculado** (chopo, v = 1, `factor_rebrote` 2): talar cada año da 0,086, 0,071, 0,055 y 0,038 m³ y agota la cepa en la tala del año 4 (unos 0,25 m³ en total); turnos de 2, 3, 4 y 5 años dan 0,088, 0,080, 0,071 y 0,063 m³ al año sin agotarla; esperar a la adulta, 0,033 m³ al año. (Sustituye el «3,6 veces».)
- **31:** cerrada tal como la dejó la sesión: sin tope de plantas y coste de la herbácea al ADR; rol de especie de la lista de generación; consumo de leña de colonos de `colonos/necesidades`.
Pruebas: CA-57 ajustado (recuperación de 500 días naturales) y nuevo CA-61 (monte bajo anual frente a turnos); cabecera de pruebas.md al día.
Nota: el parámetro nuevo lo recoge `data/` cuando se cree; vegetación no tiene `data/` todavía. Propagación pendiente (la principal, ya prevista): generación, banda de agua del chopo 15 → 12 m (hecha en el commit siguiente).

## Revisión — 2026-11-27 — Verdict: APPROVED
Modo: lean (comprobación ligera por decisión del usuario) · Tamaño: L · Especialistas: ninguno (comprobación de coherencia hecha por la sesión `vegetacion-rev2`, sin buscar hallazgos nuevos) · Re-revisión: sí (de la primera, NEEDS REVISION) · Veredicto anterior resuelto: sí (6 de 6)
Bloqueos: 0 · Recomendaciones: 0 nuevas
Alcance: solo que los seis bloqueos de la primera revisión estén aplicados, que las decisiones posteriores (suelo 17; vegetación 29 a 31; viabilidad continua; contrato en kg por celda y paso) sean coherentes entre sí y con suelo y las aprobadas, y que las cifras tocadas cuadren.
Bloqueos de la primera revisión:
- Plantas de arranque que mueren (reglas 7–8, F3–F4, catálogo): resuelto por la viabilidad continua (pregunta 22): v mínima 0,25 frente a `v_estres` 0,15 en grava y arena (tabla «Comprobación de las plantas de arranque», recalculada celda por celda: cuadra); validación de F4 con `v_germinacion` 0,2 pasa para todas las especies colocables y sustratos.
- Suelo que se empobrece (regla 3, F10): resuelto (pregunta 23): `k_mineralizacion` 0,00005 en suelo, equilibrio ≈ 3 % de MO con cobertura plena, igual en las dos especificaciones; el «erial a fértil en 10 años» solo con enmiendas (suelo 17).
- Tala anual (reglas 14 y 21, F11): resuelto (24 y 30b): `dano_tala`, `s_base`, recuperación lenta. Recalculado el ejemplo del monte bajo (4 talas de 0,086, 0,071, 0,055 y 0,038 m³, agotamiento en la quinta; turnos de 2 a 5 años de 0,088 a 0,063 m³ al año; esperar 0,033): cuadra, y coincide con CA-57 y CA-61 y con el caso límite de la estrategia degenerada.
- F10 y Δ (S2, CA-43): resuelto (25): `aporte_publicado` = `aporte_mo`, kg por celda y paso; idéntico en suelo (regla 15, F3, pregunta 15) y en el ejemplo de conversión de suelo.
- Raíz del rebrote (regla 14, F1): resuelto (26): `S_raiz`; CA-58 coincide.
- Herbácea sin suelo (regla 15, F8): resuelto (27): `f_suelo_min_herb` 0,05; CA-59 coincide.
Decisiones posteriores: 29a (no encoge, V16 y V21 de generación se cumplen con la edad mínima del chopo, S = 0,944), 30b y 31 son coherentes con reglas 10, 14, 27, F5, F6, F11, tabla de parámetros y casos límite. Cifras recalculadas sin discrepancias: F1 a F12, tabla de S a 12 años (0,900 / 0,772 / 0,147), 66 años en la grava, rebrote 0,959 / 0,236, cobertura del chopo pobre (0,498), hojarasca (20,1 kg al año; 6,7 veces menos), CA-54 (22 años), CA-57 (500 días naturales = 82 de juego).
Correcciones aplicadas (una única lectura, sin cambio de diseño):
- Dependencias, «Dependen de vegetación»: «kg por celda y día» → «kg por celda y paso» (contradecía S2).
- Pregunta 6b: la unidad antigua (kg por celda y día natural) queda marcada «Superada por la 25».
- Calibración conjunta (l. 547) y pregunta 23: la pregunta 17 de suelo figuraba como abierta; está resuelta (aporte realista, 10 años solo con enmiendas).
Para la principal (fuera de mis rutas): `docs/10-sistemas/mapa-de-sistemas.md` l. 129 aún dice «kg por celda y día»; debe decir «kg por celda y paso».
Recomendaciones que siguen pendientes de la primera revisión (no bloquean; no se buscaron de nuevo): `dias_anio_natural` en lugar de 365, recorte único de σ en F5, foto de S al inicio del paso, sorteos de dispersión siempre completos, H_ef inicial de las plantas plantadas, `d_agua` = 0, propuestas a terraformación, clima y recursos, tabla de leña sostenible y huecos de pruebas.md. Se tratan antes de la ADR o con el soak.
Desacuerdos entre especialistas: no aplica.
Huellas (git hash-object):
- docs/10-sistemas/ecologia/vegetacion/especificacion.md: 86e56d6def3bd9ecd8b1093ced6386d67f3b472b (tras las correcciones)
- docs/10-sistemas/ecologia/vegetacion/pruebas.md: 0520667deb2f57878d6cf5a91e1ea483497aae04
- docs/10-sistemas/mundo/suelo/especificacion.md: f71d4d731091d63866e751372c12bcad84cab814

## Aprobación del usuario — 2026-11-27 (tras la comprobación ligera)
- La comprobación ligera dio APPROVED (sin bloqueos ni preguntas abiertas). El usuario aprueba la especificación (estado: aprobado). Su `pruebas.md` sigue en borrador, como en las demás aprobadas.
- Quedan para antes del ADR o el soak las recomendaciones menores de la primera revisión que no eran decisiones (`dias_anio_natural`, recorte único de σ, foto de S al inicio del paso, sorteos de dispersión, H_ef inicial al plantar, `d_agua` = 0, tabla de leña sostenible, huecos de pruebas.md), la calibración conjunta con suelo y la lectura de una caducifolia en invierno frente a una planta muerta (art-director). ADRs de representación, copa, rendimiento y render (R-02).
- Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin.

## Cambio aprobado por el usuario (2026-11-27), enlace a necesidades
Sesión principal en modo admin, decisión del usuario («recomendadas en todas»). Sin /design-review; el estado sigue siendo aprobado.
- Pendientes de datos: `colonos/necesidades` pasa de «sin especificar» a enlace (borrador).


## Cambio aprobado por el usuario (2026-11-29): etiqueta de origen en plantar y árboles del difunto no talables
Sesión auxiliar de la principal en modo admin (ciclo de vida, requisito 12; R22 de recolección). El estado sigue siendo aprobado.
- **Regla 17:** el comando plantar admite una etiqueta de origen (`difunto`) y vegetación publica el estado de la planta por identificador. **Regla 21 y casos límite:** un árbol con etiqueta `difunto` no es talable (se rechaza el comando; sí se puede retirar).
- pruebas.md: CA-62 y CA-63.

## Cambio admin (2026-11-30): revisión cruzada
- **E-B1 (decisión del usuario, (a)):** la fruta del nopal pasa a vegetación: regla 28, F13, parámetros `comida_kg_adulta` (6), `s_fructifica_min`, `dia_inicio_fruto`, `dias_ventana`, `dias_maduracion` y fila de Interacción con recolección. La nopalera de arranque y su tope son de generación.
- **D-A3 (recomendada):** regla 29, plantación mínima en el MVP con el comando `plantar` (`[PREGUNTA: aplicada la recomendada …]` también en Preguntas abiertas).
- pruebas.md: CA-67 (fruta) y CA-68 (plantación mínima).

## Cambio admin (2026-11-30): propagación de ADR-0002/0005 y C3
Sesión admin sin ventana, ADR-0005 aprobado (A-3) y decisión del usuario del 2026-11-30. Regla 26, tabla de guardado, «Si se guarda y se carga» y fórmulas: «flujo aleatorio» con estado y orden de sorteo pasan a tiradas por clave (propósito `<sistema>.<propósito>`) sin estado que guardar. El comportamiento no cambia, solo el texto. Sin criterios nuevos. Sin cambio de `estado`.
