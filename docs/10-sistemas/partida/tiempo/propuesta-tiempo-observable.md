---
titulo: Propuesta — día observable con rendimiento escalado
sistema: partida/tiempo
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/colonos/transporte/especificacion.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/produccion/recoleccion/especificacion.md
  - docs/10-sistemas/agricultura/cultivos/especificacion.md
  - prototypes/vida-de-un-colono/INFORME.md
---

# Propuesta: día observable con rendimiento escalado

> **ADOPTADA (usuario, 2026-11-30): opción C, k = `factor_calendario`, día de 600 s, modo adaptativo.** Aplicada en `partida/tiempo` (regla 4 y `duracion_dia_real_s`), `interfaz/camara-y-controles` (regla 21) e `interfaz/ciclo-de-luz`. El resto de las especificaciones afectadas (lista más abajo) se propaga por sus dueños. Las preguntas abiertas 1 y 4 quedan cerradas por la decisión del usuario (C y 600 s); la 2, la 3 y la 5 siguen con la recomendada. El `estado` de este documento no cambia.

## Decisión del usuario (2026-11-30)
Tras probar `prototypes/vida-de-un-colono` (escenas `main` y `mapa1km`):
- **Opción C:** el trabajo va a ritmo k (cada acto se ve; el trabajo se ve k veces más deprisa que el andar), con **k = `factor_calendario`** (sin parámetro nuevo). Todo lo que la actividad de los colonos saca o mete del mundo (producción, consumo, obras, carga, desgaste) se multiplica por k; lo visible (horas, rutina, andar, niveles de necesidad) va a su ritmo.
- **Día de 600 s** reales a 1x (`duracion_dia_real_s` 240 → 600). A 1x un colono se ve a ~216 m/s; a 0,1x, ~21,6 m/s.
- **Modo adaptativo:** al seguir a un colono, el reloj se frena mientras anda para que se le vea a N veces lo real (N ajustable, por defecto 4) y vuelve a la velocidad elegida cuando se para. Es presentación: no cambia el resultado de la simulación.
- Velocidades: pausa, 0,1x, 0,25x, 1x, 5x y 50x (decidido antes el mismo día).
Las demás `[PREGUNTA: aplicada la recomendada …]` de esta propuesta (caducidad como tasa lenta, más nopales de arranque) se aplican con la recomendada al propagar.

## Qué pide el usuario (2026-11-30)
Que el jugador pueda seguir la vida de un colono como un día completo, pero que lo que el colono hace ese día cuente como los días de simulación que de verdad han pasado. Si en un día observado tala un árbol y el día equivale a N días de simulación, la madera obtenida debe ser la de N días de tala. Ver a un colono es opcional; la simulación no se puede estancar.

## Diagnóstico: hoy hay dos relojes que no cuadran
`partida/tiempo` (regla 4) ya separa dos relojes dentro de un día de juego:
- **Tasas lentas** (crecimiento, agua, suelo, edad y aprendizaje): ×`factor_calendario` = 6,0875 días naturales por día de juego (F2).
- **Reloj del día** (andar, trabajar, comer y dormir): ×1, un día de actividad por día de juego.

Consecuencia: **en un año natural de la naturaleza, los colonos viven 60 días de actividad**. Ya hay síntomas en las especificaciones aprobadas:

| Dato | Hoy (×1) | Con cifras reales (×6,0875) | Desfase |
|---|---|---|---|
| Comida de un adulto por año | 1,5 kg × 60 = 90 kg | 1,5 × 365,25 = 548 kg | Un cultivo alimenta a 6 veces más gente de la real |
| Comida de 12 colonos por año (cultivos, F8) | 1.080 kg | 6.574 kg | La superficie de cultivo necesaria sale 6 veces menor |
| Jornadas de trabajo en un año | 60 | 365 (o ~250 laborables) | Un canal de 100 m³ (2 h/m³) tarda 25 días de juego: 5 meses naturales |
| Práctica de un día con la jornada completa (atributos) | ya ×6,0875 | ×6,0875 | **El aprendizaje ya escala y la producción no**: un colono aprende 6 días por cada día que trabaja |
| Tala frente a rebrote | 31 talas por año natural de rebrote | 213 | El bosque se regenera 6 veces más deprisa de lo real frente a la tala |

Y si un mod cambia `dias_por_estacion` (por ejemplo a 30, con factor 3,04), hoy la naturaleza da lo mismo por año, pero los colonos trabajan y comen el doble por año: todo el balance humano-naturaleza cambia. Con cifras reales y un solo factor, no.

## Dos mandos independientes
1. **`duracion_dia_real_s`**: cuánto tarda en verse el día. Solo cambia lo deprisa que se ve todo.
2. **El factor k**: cuántos días de efecto vale un día de juego. Solo cambia las cantidades.

El ejemplo del usuario (un día observado = 15 días de simulación) es k = 15. En el juego ya existe un factor así para la naturaleza: `factor_calendario` (6,0875 con 15 días por estación). La propuesta es usar **el mismo k para la actividad de los colonos**.

### Velocidad visible según la duración del día (andar a 1,5 m/s)

| `duracion_dia_real_s` | Uniforme (5x o más, dividido entre v) | 1x, franja «resto» (peso 1) | 1x, franja de trabajo (0,6) | Año a 1x | Año a 50x | 0–16 años a 50x |
|---|---|---|---|---|---|---|
| 240 (aprobado) | 540 m/s | 299 m/s | 498 m/s | 4 h | 4,8 min | 1,3 h |
| 600 | 216 m/s | 120 m/s | 199 m/s | 10 h | 12 min | 3,2 h |
| 900 (tope del rango) | 144 m/s | 80 m/s | 133 m/s | 15 h | 18 min | 4,8 h |
| 1.440 (fuera del rango) | 90 m/s | 50 m/s | 83 m/s | 24 h | 29 min | 7,7 h |

Las columnas de 1x usan las franjas propuestas (Σ = 13,28 h; F1). Por encima de 796,8 s, la latencia acotada (regla 11, con un paso de 60 s y `paso_real_max_s` = 1) rechaza las franjas propuestas; 1.440 s exige cambiar el paso o la latencia. Ninguna duración razonable hace que andar se vea a ritmo humano: el día se ve siempre como un «timelapse». **El factor k no lo arregla ni lo empeora.** Lo que decide k es si lo que pasa en ese timelapse cuenta lo bastante.

## Qué se ve a su ritmo y qué escala su efecto
Se proponen tres grupos:
- **Se ve a su ritmo (reloj del día, ×1 en tiempo):** la rutina y sus horas (dormir, comer, ir, volver, el ocio), la velocidad de andar, el estado de las necesidades dentro del día (niveles, horas de agotamiento letal), la luz y el agua superficial. Es lo que el jugador sigue.
- **Escala su efecto por k (flujos de la actividad):** lo que la actividad saca o mete en el mundo y en las existencias:
  - producción (tala, cosecha, minería, excavación);
  - consumo (comida, agua y leña retiradas de las existencias);
  - avance de obras (horas de trabajo por unidad);
  - transporte (carga movida por viaje);
  - práctica (ya escala hoy);
  - desgaste por uso, si lo hay.
- **Ya escala (tasas lentas, sin cambios):** naturaleza, edad y aprendizaje por años.

**Un factor común, k = `factor_calendario`, sin parámetro nuevo.** Por qué:
- **Un factor común conserva todos los balances entre flujos humanos ya calibrados.** Producir y consumir, talar y quemar, excavar y cobrar escalan igual, así que sus cocientes no cambian. Con un factor por clase (por ejemplo, producción ×6 y consumo ×3), cambia el signo del balance de cada colono: cada clase necesitaría su propia calibración.
- **Atarlo a `factor_calendario` hace reales los cocientes entre colonos y naturaleza**: 548 kg de comida al año por adulto, rebrote frente a tala y superficie de cultivo. Además, deja los totales anuales invariantes frente a `dias_por_estacion`, como ya lo son las tasas lentas. Cualquier otro k (como el 15 del ejemplo) haría que colonos y naturaleza fueran a ritmos distintos, en un cociente k / 6,0875.
- **Queda fuera de k lo que es estado y no flujo**: los niveles de necesidad, la muerte por frío tras `horas_agotado_letal` y la dieta de los últimos días siguen en tiempo de mundo. Así, un colono sin comida sigue muriendo hacia el tercer o cuarto día de juego (unos 20 días naturales). Es una abstracción aceptada: se ve lo que se juega.

## Equivalencias con el balance ya calibrado (k = 6,0875)

| Magnitud | Hoy | Con k | Qué hay que tocar |
|---|---|---|---|
| Comida por adulto y día de juego | 1,5 kg | 9,13 kg | F6 de necesidades pasa a «por día natural» × k |
| 12 colonos, por día de juego | 18 kg | 109,6 kg | — |
| Comida inicial para llegar al día 31 | 540 kg (30 días) | 3.287 kg | `dias_comida_inicial` = 30 se mantiene si generación la expresa en días de consumo; si está en kg, ×k |
| Leña del año 1 (recolección y necesidades F4) | 2,93–7,10 m³ | 17,8–43,2 m³ | Arranque de 7 m³ → ~42,6 m³ para la misma cobertura (generación, R21) |
| Árboles talados por la leña del año 1 (−2 °C, al raso) | 31 (31 h) | 213 (213 h) | En días de juego de un leñador: hoy 3,9; con k, 213 / (8 × 6,0875) = 4,4. **El mismo esfuerzo en días de juego** |
| Nopalera de arranque | hasta el día ~191 | hasta el día ~31 o antes | El rendimiento del nopal es una tasa lenta y no escala: hay que recalcular recolección F4 (estimación: el plazo se divide por ~k) |
| Cultivos para 12 colonos | 1.080 kg/año | 6.574 kg/año (unas 5 ha de mijo de secano a 1,3 t/ha) | cultivos F8–F10: superficie ×k. Es realista: unas 0,4 ha por persona |
| Canal de 100 m³ (2 h/m³) | 25 días de juego | 4,1 días de juego (25 días naturales) | obras y terraformación: horas por unidad ÷ k en tiempo de juego |
| Práctica por jornada completa | ×6,0875 | ×6,0875 | Ninguno: **atributos ya cumple el modelo** |
| Edad y generaciones | Natural | Natural | Ninguno. Una vida laboral de 40 años son 2.400 días de juego y, con k, 14.600 jornadas efectivas, como en la realidad |

Lectura: con k, todo lo que solo depende de colonos frente a colonos (la tala frente a la leña quemada, el esfuerzo en días de juego) **sale igual que hoy**. Lo que cruza con la naturaleza o con existencias iniciales en kg (la nopalera, los cultivos, las existencias de arranque y el rebrote del soto) **cambia en un factor k** y hay que recalibrarlo. La fecha clave del día 31 se puede mantener escalando las existencias iniciales; la del día ~191 no se mantiene sin más nopales.

## Qué rompe
1. **«Lo que se ve es lo que pasa»** (principio transversal). Un acto visible vale k actos. O se ve un acto y cambian k cosas (opción B), o se ven k actos a k veces la velocidad (opción C). No hay una tercera vía sin recursos sin origen: **multiplicar por k la madera de un solo árbol** (la lectura literal del ejemplo) **saca madera de la nada** y choca con el antipilar del pilar 3. Queda descartado.
2. **Unidades discretas con un k no entero.** 6,0875 = 1461/240. Un acumulador racional determinista reparte los actos: 6 árboles en la mayoría de las talas y 7 en una de cada ~11,4. Es exacto y no deriva, y su tipo es del ADR, como F2.
3. **Invariantes de tiempo.** El invariante por proceso de la regla 4 (tasas lentas) no se toca. Aparece uno nuevo, más simple: «el total anual de cada flujo de actividad no depende de `dias_por_estacion`». Las clases de la regla 4 cambian de texto: el reloj del día queda para las horas y el estado, y sus flujos pasan a «por día natural × k».
4. **Viajes cortos frente a pasos de 60 s.** k no cambia los pasos: un paso son 90 m andando. En C, una tala de 1 h dura 1/k h = 9,9 min de mundo, unos 10 pasos: cabe sin problema. Ninguna acción baja de un paso salvo si un mod sube mucho k. Con `dias_por_estacion` = 10 (k = 9,13), la tala dura 6,6 min: sigue cabiendo.
5. **Transporte.** Si la producción escala y la carga no, el acarreo se vuelve k veces más caro que en la realidad: un colono tardaría el día entero en llevar lo que tala en una hora. La carga por viaje escala también por k (un fardo vale k cargas). Lo visible cambia solo de tamaño.
6. **Caducidad de la comida.** Hoy va con el reloj del día. Si las existencias son k veces mayores y caducan en días de juego, caducan k veces más despacio en días naturales. **[PREGUNTA: aplicada la recomendada — la caducidad pasa a tasa lenta (por día natural × k)]**.
7. **Muertes por carencia.** Siguen en horas de mundo: el colono aguanta, en días naturales, k veces más de lo real. Se acepta (véase arriba).

## Opciones

### A. Día literal (lo aprobado hoy)
k de actividad = 1; la naturaleza va ×6,0875.
- **Gana:** no cambia ninguna especificación; cada acto visible es exactamente un acto.
- **Renuncia:** cifras humanas reales (todo se calibra por día de juego); coherencia entre colonos y naturaleza (la comida y el bosque sobran ×6); invariancia frente a `dias_por_estacion`; y coherencia con atributos, que ya escala. Es la simulación «que se estanca» que teme el usuario: en un año de juego, un colono hace 60 jornadas.

### B. Día tipo con efectos en lote
Cada acto visible vale k actos y su efecto se aplica en lote: el colono tala un árbol y, en ese instante, caen también los k − 1 más cercanos de la zona (acumulador racional). El fardo lleva k cargas y la comida retirada vale k raciones.
- **Gana:** el día visible es el de una persona: un árbol por hora, el ritmo humano dentro del timelapse. Es literalmente el ejemplo del usuario.
- **Renuncia:** cambios del mundo sin acto visible (k − 1 árboles caen sin que nadie los tale). El bosque clarea a saltos.

### C. Trabajo a ritmo k (recomendada)
El trabajo rinde k por hora: cada acto dura 1/k de lo que dura en la realidad (`horas_retirar_planta` = 1 → 9,9 min de mundo). Cada acto se ve y cambia una sola cosa. Andar, comer y dormir van a su ritmo. El fardo lleva k cargas y la ración retirada vale k.
- **Gana:** cada árbol que cae se ha visto talar (sin cambios sin origen visibles); los parámetros siguen en cifras reales; el día conserva su forma (sale, trabaja, come y vuelve).
- **Renuncia:** el trabajo se ve k veces más deprisa que el andar dentro del mismo timelapse. A 1x y con 240 s, un árbol cada 1,8 s reales; a 5x, cada 0,36 s. El fardo y la ración son lo único que «vale k» sin verse.

**[PREGUNTA: aplicada la recomendada — opción C, trabajo a ritmo k = `factor_calendario`, carga por viaje × k y consumo × k; B queda de respaldo si en el prototipo el trabajo a ritmo k se ve frenético]**. La sensación la juzga el usuario con el prototipo (`prototypes/vida-de-un-colono/`).

**[PREGUNTA: aplicada la recomendada — `duracion_dia_real_s` se queda en 240 s]**: k no depende de la duración del día. Si el usuario quiere un timelapse más lento, 600 s dan 120–200 m/s a 1x y años de 10 h a 1x (12 min a 50x). El prototipo deja probar 240, 600 y 900 s.

## Especificaciones aprobadas afectadas (si se adopta B o C)
- `partida/tiempo`: regla 4 (clases de procesos; nueva clase de «flujos de actividad × k» o redefinición del reloj del día), pregunta 2 (acarreo frente a cultivo), resumen y fantasía.
- `colonos/necesidades`: F6 (consumo por día natural × k), F4 (leña), caducidad, `dias_comida_inicial`; calibración del día 31 y del día 41.
- `colonos/trabajo`: rendimiento por hora y jornada (horas de trabajo × k).
- `colonos/atributos-y-habilidades`: ninguna regla cambia; solo hay que confirmar que no se escala dos veces.
- `colonos/ciclo-de-vida`: ninguno salvo las carencias (horas letales, que se mantienen) y que los niños consumen × k.
- `colonos/ocio`: el tiempo libre no escala; sus efectos sobre el ánimo, si son flujos, sí.
- `produccion/recoleccion`: F2 (tala), F4 (la nopalera pasa de ~191 a ~31 días) y la leña del año 1.
- `produccion/recursos-y-materiales`: el acumulador racional por acto y el origen de lo extraído (regla 6).
- `produccion/mineria`, `mundo/terraformacion` y `construccion/obras`: horas por unidad ÷ k.
- `construccion/edificios`: jornada y producción de los edificios.
- `logistica/almacenamiento`: montones k veces mayores por viaje.
- `logistica/caminos`: horas de obra de los caminos.
- `ecologia/vegetacion`: solo en la opción B (talar varias plantas con un comando); en C, nada.
- `mundo/generacion-del-mapa`: existencias de arranque (leña de 7 m³ → ~42,6 m³; comida ×k si va en kg).
- `agua/hidrologia`: acarreo y riego de los colonos × k.
- `partida/inicio-y-fin`: los umbrales de fin que cuenten producción o población por día de juego.
- Borradores: `colonos/transporte` (pregunta 3, que esta propuesta no resuelve; carga × k), `logistica/transporte` y `agricultura/cultivos` (F8–F10, superficie × k).

## Preguntas abiertas
1. [PREGUNTA: aplicada la recomendada — opción C, trabajo a ritmo k] ¿A, B o C? Depende del prototipo.
2. [PREGUNTA: aplicada la recomendada — k = `factor_calendario`, sin parámetro nuevo] ¿Factor propio de actividad? Solo si se quiere un juego más «generoso» que la realidad, a costa de la coherencia con la naturaleza.
3. [PREGUNTA: aplicada la recomendada — la caducidad pasa a tasa lenta] Caducidad de la comida.
4. [PREGUNTA: aplicada la recomendada — `duracion_dia_real_s` = 240 s] Duración del día (independiente de k).
5. [PREGUNTA: aplicada la recomendada — más nopales de arranque, no un k menor] La nopalera de arranque se queda corta (de ~191 a ~31 días): ¿más nopales en la generación o se acepta que el puente sea corto?
