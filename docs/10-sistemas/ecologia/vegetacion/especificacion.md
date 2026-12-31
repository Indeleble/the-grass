---
titulo: Vegetación
sistema: ecologia/vegetacion
estado: aprobado
fecha: 2026-12-31
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/00-vision/lore.md
  - docs/00-vision/borradores/ecology.md
  - docs/00-vision/borradores/water.md
  - docs/00-vision/borradores/world-generation.md
  - docs/00-vision/borradores/medicine.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
---

# Vegetación

> **Cambio admin 2026-12-30** (decisión del usuario del 2026-12-30: «la comida se estropea» y «el nopal tiene dos caras»; `production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md`). El nopal se extiende por la fruta que nadie coge y tiene su plaga (reglas 5, 16, 28 y 30). Vale para cuando entren plantas y colonos: el MVP sigue siendo solo hierba. Datos y código, pendientes en `production/epics/comida-y-nopal.md`. Las cifras nuevas son cuentas de papel, sin medir en el juego.

## Resumen
La vegetación del valle como un conjunto de plantas reales que nacen, crecen, enferman, mueren y se descomponen según el agua, el suelo, la luz y el microclima de su sitio. Las leñosas (árboles, arbustos, el nopal y las matas de junco) son individuos con especie, posición, edad, tamaño y vigor; la herbácea espontánea es una capa por celda que reverdece con la humedad y se agosta en verano. Nada se asigna: no hay biomas ni etapas de sucesión como entidades (D38). Cada especie tiene sus condiciones, y la sucesión sale de que unas especies preparan el sitio para otras. **La viabilidad no es un umbral de todo o nada, sino continua** (decisión del usuario, 2026-11-27, pregunta 22): una planta que vive en el margen de su rango (poca fertilidad, poca humedad, poca luz) sobrevive, pero crece más despacio y llega a un tamaño máximo menor, y con menos tamaño da menos cobertura, menos madera, menos leña y menos materia orgánica. Vegetación publica cada día la cobertura (con los cultivos según su fase), el consumo de agua de las plantas y el aporte de materia orgánica; hidrología, clima y suelo solo los leen. Talar no agota la leña: las especies que rebrotan vuelven a crecer de su cepa, y las adultas dispersan semillas donde el sitio lo permite. Lo que muere no desaparece: queda en pie, se pudre y vuelve al suelo.

> **Alcance del MVP** (cambio admin 2026-12-24, decisión del usuario del 2026-12-24: «Para MVP solo hierba»): en el MVP solo entra la **herbácea espontánea** (la capa por celda). Los árboles, los arbustos y las matas (también el nopal y el junco) quedan para después. Las reglas, fórmulas, parámetros y criterios sobre plantas individuales siguen siendo el diseño del sistema, pero no son del MVP; donde este documento diga «en el MVP» de ellos, manda esta nota.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` (solo la herbácea: decisión del usuario, 2026-12-24; las plantas individuales y su rebrote, después) · Depende de: `agua/hidrologia, mundo/clima, partida/tiempo, mundo/generacion-del-mapa (fuertes); mundo/suelo (contrato provisional); mundo/terraformacion, produccion/recursos-y-materiales, agricultura/cultivos, logistica/caminos, construccion/edificios (débiles)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Pilar 5 (árbol del difunto, D36); Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción
- §4 Flora y fauna reales (D10, D23, D24): "Flora mediterránea semiárida real, con el nopal naturalizado. Las especies de clima húmedo (haya, roble, aliso, morera) solo prosperan donde el agua y el microclima lo permiten: ribera, umbrías, zonas restauradas. El ecosistema tiene que merecerlas."
- §4 Suelo y ecología (D3): modelo híbrido, "hay datos por planta o especie y de ahí se derivan parámetros de 0 a 100 por zona (humedad, salud del suelo, cobertura, biodiversidad, temperatura local). La sucesión por estratos, los viveros, el compostaje y la fauna que llega con la reforestación se apoyan en ese modelo."
- §4 Clima y estaciones (D14): la vegetación cambia el microclima local, no la lluvia regional.
- §3 Largo plazo: "La sucesión ecológica se mide en años de juego, no en días." §3 Tensión: el combustible sale de talar (D35).
- §5 Estado inicial (D10, D37): casi un erial salvo las orillas del antiguo río; el paisaje inicial debe permitir apreciar los cambios. §5 Inicio garantizado: una vegetación mínima de arranque, solo como ayuda.
- §6 Muerte y duelo (D15, D28, D36): un árbol por difunto, elegido entre especies viables para el sitio; puede morir y el sitio queda reconocible.
- §8 Procedural y legible: el nopal se genera de forma procedural también en lo visual.
- D38: los biomas no son entidades del mapa; la vegetación está o no está según las condiciones de cada sitio.
- Lore 5.2 (Vegetación inicial), 6.2 (procesos de la vegetación: germinación, crecimiento, competencia, mortalidad, reproducción, dispersión, consumo de agua y nutrientes, producción de biomasa), 6.3 (sucesión), 6.4 (relaciones), 12.3 (criterios de aceptación del diseño ecológico).
- Paquete, R-02: algunas especies con pocos estados de crecimiento y otras procedurales en sus partes; el reparto inicial lo hace la generación por semilla; vegetación define cómo se representa y cómo crece.

## Visión general
Vegetación es un sistema de simulación con efecto visible: es "ambos".

- **Qué es.** El estado de cada planta del valle y de la herbácea de cada celda, y las reglas por las que cambian. Una planta vive si su sitio le da agua, suelo, luz y temperatura dentro de lo que tolera su especie; crece tanto más deprisa, y llega a un tamaño máximo tanto mayor, cuanto mejor es el sitio. En el margen de su rango vive, pero poco desarrollada. Si el sitio empeora por debajo de ese margen, pierde vigor y muere. Las adultas dispersan semillas a su alrededor, y las que caen en un sitio bueno germinan. Las que rebrotan vuelven a crecer de la cepa cuando se talan.
- **Cómo interactúa el jugador.** De forma indirecta, creando condiciones (pilar 2): lleva agua (canales, riego), cambia el relieve, tala, construye, y planta de forma mínima (regla 29; viveros y plantación por zonas en fases posteriores). Nunca ordena que una planta crezca ni elige su tamaño. En el MVP (solo herbácea: cambio admin 2026-12-24) actúa sobre la vegetación con el agua y la terraformación; la tala y el árbol del difunto (`colonos/ciclo-de-vida`) llegan con los árboles.
- **Qué publica.** La cobertura vegetal por celda (con los cultivos según su fase), el consumo de agua de las plantas por celda, el aporte de materia orgánica por celda, y el estado de cada planta para la vista y los demás sistemas.
- **Qué perdería el juego sin ella.** El pilar 1 se queda sin su tercera pata: el agua no tendría a quién dar vida, el microclima no cambiaría, la leña sería una reserva que se agota (el calor del invierno, un temporizador) y el valle no podría volverse verde.

Fuera del MVP (cambio admin 2026-12-24): las plantas individuales (árboles, arbustos y matas), con su tala, rebrote, dispersión y la plantación mínima de la regla 29; viveros y plantación por zonas (`ecologia/reforestacion`), fauna, plagas (salvo la del nopal, regla 30) y polinización (`ecologia/fauna`), pastoreo (`agricultura/ganaderia`), fuego, especies descubiertas fuera del valle (exploración, D22) y el uso medicinal de las plantas (`colonos/salud`). La especificación deja preparado dónde entran (Interacción con otros sistemas).

## Fantasía del jugador
Elegida por el usuario el 2026-11-27 (pregunta 1): la fantasía de cuidar sitios y que el verde siga al agua. El jugador no cuida plantas: cuida sitios, y la vegetación le contesta.

Al principio el valle es ocre. Solo la orilla del arroyo y la charca tienen chopos y tarays, y en el erial hay matas de retama y tomillo muy separadas. La primera primavera, tras las tormentas, el suelo se cubre de un verde ralo que el verano quema: el jugador ve que el verde sigue al agua y que no dura (pilar 1; principio transversal).

**Momento de referencia.** El jugador abre una acequia hacia una terraza. El primer año solo cambia la franja junto al agua: hierba que no se agosta. Al tercer año hay retamas y tarays nacidos solos donde nadie los plantó, porque las semillas del soto llegaron a un sitio que ahora sirve. Años después, junto a la acequia crecen chopos jóvenes, y la terraza está más fresca en verano. Si un verano seco corta el agua, los chopos jóvenes amarillean y algunos mueren; sus troncos secos siguen ahí, y el jugador entiende qué ha pasado sin que nada le avise.

La tensión de D35 también se ve: talar el soto junto al campamento da leña para el invierno, y la primavera siguiente las cepas brotan. Si se tala demasiado a menudo, o se seca la orilla, las cepas se agotan y dejan de brotar, y el soto se convierte en tocones: cada tala le cuesta vigor a la cepa (`dano_tala`, regla 14) y solo da lo que ha crecido desde el rebrote (F11) (pilar 3: nada desaparece; los recursos se regeneran cuando corresponde).

Alternativas descartadas por el usuario (pregunta 1): el foco en el bosque funerario (pilar 5) y el foco en la leña y la tensión industria-bosque (D35). Ambos siguen presentes como efectos del sistema, no como foco.

## Diseño detallado

### Reglas

**Qué se simula (alcance)**
1. **Dos representaciones** (R-02; B: ecology, «Plantación en el Mapa», densidades: árboles y arbustos por unidad, herbáceas por área).
   - **Plantas individuales:** árboles, arbustos, el nopal y las matas (el junco). Cada una tiene identificador estable, especie, posición, edad, tamaño, vigor, estado y su humedad efectiva (reglas 6 a 13). Son las que genera la generación (su regla 8) y las que se talan, se retiran y se plantan.
   - **Herbácea espontánea:** una capa por celda, sin individuos, con su cobertura verde y su biomasa seca (regla 15). La herbácea entra en el MVP (decisión del usuario, 2026-11-27, pregunta 2): es la forma más barata de que "el verde siga al agua" y es el primer paso de la sucesión (B: ecology, «Condiciones de Transición»: suelo → herbáceas).
2. **Catálogo de especies en `data/`** (CLAUDE.md, D17). Cada especie es un ID de texto estable con sus parámetros (Parámetros, «Esquema de especie»). Los mods añaden especies con el mismo esquema. Las especies no llevan lógica: el comportamiento es el mismo para todas y lo cambian sus valores.
   - **Catálogo del MVP** (cambio admin 2026-12-24, decisión del usuario del 2026-12-24): solo la herbácea espontánea (`herbacea_espontanea`).
   - **Catálogo del sistema** (decisión del usuario, 2026-11-27, pregunta 3; era el del MVP): chopo (`chopo`), sauce (`sauce`), taray (`taray`, el tamarisco del borrador), retama (`retama`), romero (`romero`), tomillo (`tomillo`), nopal (`nopal`) y junco (`junco`), más la herbácea espontánea (`herbacea_espontanea`). Salen de los árboles del oasis inicial (B: ecology, «Árboles del Oasis Inicial»), de los arbustos de reforestación que viven en un erial (B: ecology, «Arbustos y Plantas de Reforestación»), del nopal naturalizado (D23) y de la vegetación inicial del lore (lore 5.2: arbustos xerófilos, pequeñas comunidades de ribera). Las especies húmedas (haya, roble, aliso, morera) y las del bosque seco (encina, algarrobo, olivo, pino, espino albar) quedan en el catálogo como datos sin colocar: no hay semillas en el valle hasta que la reforestación o la exploración las traigan (D24, D22). El nopal es especie silvestre de vegetación además de cultivo (decisión del usuario, 2026-11-27, pregunta 4; D23 «naturalizado»).
3. **Sin biomas ni sucesión asignada** (D38; descarta la tabla «Biomas Objetivo» del borrador, que asignaba un bioma potencial en la generación). La sucesión emerge: cada especie tiene sus condiciones (reglas 6 a 8), y las plantas de un estrato cambian las condiciones del sitio para el siguiente con su sombra (luz), su materia orgánica (suelo), su cobertura (microclima e infiltración) y su consumo de agua. Las condiciones de transición del borrador (B: ecology, «Condiciones de Transición») se traducen en las condiciones de cada especie y en sus tiempos de crecimiento, y sus tiempos naturales (1–2 estaciones, 3–5 estaciones, 5–10 años, 15–30 años) son objetivos de calibración (pruebas, soak).
4. **Nada de lluvia** (D14). La vegetación nunca cambia la lluvia regional, la ET0 ni el tipo de año. Cambia el agua del suelo (a través de hidrología), el microclima (a través de clima) y el suelo (a través de suelo).
5. **Fuera del MVP** (decisión del usuario, 2026-11-27, preguntas 8 y 9): el fuego (B: ecology, «Regresión»: «Fuego»), el pastoreo y el ramoneo, las plagas (salvo la del nopal, regla 30), la polinización, la lluvia de semillas de fuera del valle y la poda o la recogida de leña muerta sin talar (que será de `produccion/recoleccion`).

**Condiciones de una especie en un sitio**
6. **Humedad efectiva.** Cada planta lee la humedad del suelo (H, de hidrología) en la celda más húmeda al alcance de sus raíces: las celdas cuyo centro está a `alcance_raiz_m` × `S_raiz` o menos de la planta, y siempre la suya. `S_raiz` es el **tamaño máximo que ha alcanzado** la planta (el S de la regla 10, que no baja nunca, salvo que un rebrote lo devuelva a `s_rebrote`; el alcance de la raíz no encoge: decisión del usuario, 2026-11-27, pregunta 26): una cepa rebrotada conserva la raíz que ya tenía y un chopo talado a 10 m del agua no pierde el agua. Una celda con lámina cuenta como H = 100, como en la humedad lateral de hidrología (su F7). La planta no reacciona a la humedad del día, sino a una media con memoria, la **humedad efectiva** H_ef, que sigue a esa H con un tiempo `tau_humedad_dias` propio de la especie (F1): una herbácea nota la sequía en días; un chopo, en semanas. Así un verano mediterráneo no mata a una retama, y un verano seco sí mata a un chopo lejos del agua (B: ecology, «Regresión», sequía prolongada).
7. **Viabilidad.** La viabilidad v de una especie en un sitio es un número **continuo** de 0 a 1 que resume cuánto le sirven las condiciones de hoy (F3). No es un umbral: v bajas significan una planta que vive mal, no una que muere (reglas 9 y 10). Es el **mínimo** de los factores de humedad, suelo y luz, y vale 0 si el sustrato no es admisible (decisión del usuario, 2026-11-27, pregunta 28: gana el factor más limitante, y encaja con el escalado continuo de la viabilidad). Los factores:
   - **sustrato:** 1 si el sustrato de la capa de la celda (`mundo/generacion-del-mapa`, regla 6; `mundo/terraformacion`, regla 6) está entre los `sustratos` de la especie, y 0 si no. Un sustrato de tipo roca nunca está (contrato con `mundo/clima`: cobertura 0 en roca);
   - **humedad:** cuánto cae H_ef dentro del rango `h_min_pct`–`h_max_pct` de la especie, con una rampa de `margen_humedad_pct` a cada lado (F2). Los rangos salen del borrador (B: ecology, «Árboles» y «Arbustos»: álamo > 40, sauce > 50, tamarisco < 30, retama 15–40, romero 15–35, tomillo 10–30, junco > 70);
   - **suelo:** la fertilidad de la celda, que es la **salud del suelo** (0–100) que publica `mundo/suelo` (su regla 6), entre la `fertilidad_min` y la `fertilidad_opt` de la especie (F3). El borrador (B: ecology, «Salud del Suelo»: por debajo de 20 las plantas no arraigan, de 40 a 70 crecen normal) habla de umbrales; aquí la fertilidad baja **no mata, frena**: con poca fertilidad la planta vive y crece menos y más despacio (decisión del usuario, 2026-11-27, pregunta 22). En el MVP la `fertilidad_min` es 0 y la `fertilidad_opt` es baja (5–20), para que el erial (salud inicial 2,5 en grava, 7,5 en arena, 20 en limo, 25 en arcilla) sea habitable con poco desarrollo (preguntas 20 y 22); Suelo es un borrador: el contrato (requisitos S1 a S6) vale entre los dos borradores hasta que se aprueben;
   - **luz:** la sombra que le hacen las copas más altas que ella, según la fracción de su celda que cubren (F7), atenuada por su `tolerancia_sombra` (F3; B: ecology, «Estratos»: cada estrato cambia la luz para el siguiente).
   - La temperatura no entra en v: daña el vigor por días (regla 9), porque una helada es un suceso, no una condición media.
8. **Viabilidad de colocación** (para la generación). La generación coloca las plantas antes de que exista agua (su regla 8, antes del asentamiento de la regla 9), así que no puede usar v. Usa en su lugar la **condición de colocación** de cada especie, que solo mira datos fijos del terreno: el sustrato de la capa (los mismos `sustratos` de la regla 7), la distancia en planta a la celda más cercana del cauce del río o de la charca inicial del mapa estático del agua, entre `distancia_agua_min_m` y `distancia_agua_max_m` (F4), y que la **fertilidad con la salud inicial del sustrato** (la que da suelo, su F2 con `mo_inicial_pct` y `ph_base`) no deje a la especie por debajo de `v_germinacion` (f_suelo ≥ `v_germinacion`; decisión del usuario, 2026-11-27, pregunta 22). Así nada se coloca de entrada donde no podría ni germinar. En las especies que no toleran la sequía (f_H = 0 con H_ef = 0) y tienen una raíz de 5 m o más (chopo y sauce), la banda de agua cabe en el alcance de su raíz adulta (`distancia_agua_max_m` ≤ `alcance_raiz_m` × 0,85; lo comprueba la validación), para que la raíz llegue al agua desde el principio y no mueran de entrada. El taray, el nopal y las xerófilas toleran la sequía por sus márgenes (F2) y no lo necesitan; el junco nace sobre la lámina o junto a ella. Sustituye al contrato provisional de la generación con la misma forma (lista de especies con sustrato y distancia al agua). Es una aproximación conservadora de v: las especies que piden agua solo se colocan junto al agua, y la prueba de que la aproximación es buena es que las plantas iniciales sobreviven al primer año normal (pruebas, soak).

**Vigor, crecimiento y muerte**
9. **Vigor** σ, de 0 a 1 (F5). Es la salud de la planta.
   - Con v ≥ `v_estres`, el vigor se recupera a `recuperacion_vigor_dia` por día natural; una cepa que se recupera de una tala (regla 14) lo hace a `recuperacion_vigor_tala_dia`, mucho más despacio, hasta que σ vuelve a 1. Una planta con v entre `v_estres` y 1 **vive y se recupera, pero poco desarrollada** (regla 10): `v_estres` es el borde de lo habitable, no el de lo cómodo.
   - Con v < `v_estres`, cae tanto más deprisa cuanto más baja es v, hasta `dano_estres_dia` por día natural con v = 0.
   - **Helada:** cada día de juego en que la mínima local de su sitio (clima, F7) queda por debajo de `t_helada_letal_c` de la especie, pierde `dano_helada`. **Calor:** cada día de juego en que la máxima local pasa de `t_calor_max_c`, pierde `dano_calor`. Son muestras por día de juego (`partida/tiempo`, regla 4; clima, regla 6): no se escalan con `factor_calendario`, y se acepta que con otro `dias_por_estacion` cambie el número de días de helada (como acepta clima).
   - **Anegamiento:** cada día que la celda de la planta está Con agua o Inundado (estado de hidrología), pierde `dano_anegamiento_dia` por día natural (tasa lenta). Es 0 en las especies de ribera que lo toleran (sauce, junco).
   - Con σ = 0, la planta muere (regla 13).
10. **Tamaño** S, de 0 a 1 (adulta plena = 1), y **tamaño potencial** S_pot. Es el paradigma de la viabilidad continua (decisión del usuario, 2026-11-27, pregunta 22): la viabilidad escala a la vez **cuánto crece** y **hasta dónde puede crecer**.
    - **Tasa:** crece de forma saturante, tanto más deprisa cuanto mejores son v y σ, con la tasa de la especie (F6). La tasa sale de `anios_hasta_adulta`: los años naturales que tarda en pasar de plántula a adulta con v = 1 y σ = 1. Con v baja tarda proporcionalmente más.
    - **Potencial:** S tiende a S_pot = mín(1, v / `v_pleno`), no a 1 (F6). Con v ≥ `v_pleno` el sitio deja llegar a la adulta plena; con v menor, a una planta más pequeña (con `v_pleno` 0,8, una v de 0,25 deja un tamaño máximo de 0,31: una planta joven y pobre toda su vida). La planta solo llega a adulta (S ≥ `s_madurez`) si v > `v_pleno` × `s_madurez` (0,72 con los valores propuestos; con v = 0,72 exacto, S se acerca a 0,9 sin alcanzarlo); mientras no, no dispersa.
    - **Lo que se deduce del tamaño:** cobertura (F7), sombra, hojarasca (F10), madera, leña y residuo (F11) y alcance de la raíz (F1) siguen a S. Una planta pequeña por un sitio pobre da poca cobertura, poca madera y poco aporte de materia orgánica, y su tala rinde poco.
    - El tamaño no baja por estrés ni porque empeore v (una planta estresada deja de crecer y pierde vigor, no encoge): si S supera S_pot por un empeoramiento posterior, S se queda como está y no crece más.
11. **Etapas** (R-02: especies con pocos estados de crecimiento). Salen del tamaño: **plántula** (S < `s_joven`), **joven** (S < `s_madurez`) y **adulta** (S ≥ `s_madurez`). Solo las adultas dispersan semillas. La vista elige la malla o los parámetros por etapa (Requisitos visuales).
12. **Edad.** Cuenta los días naturales desde que la planta nació o se generó (el contador de `partida/tiempo`). Al nacer, cada planta recibe su edad máxima: `edad_max_anios` de la especie, con una variación sorteada de ± `variacion_edad_max_frac` (determinista con la semilla). Al llegar a ella, muere de vieja (regla 13).
13. **Muerte.** Una planta viva muere por vigor 0 (por estrés, helada, calor o anegamiento, regla 9) o por edad (regla 12). Al morir pasa a **muerta en pie**: conserva su madera, su leña y su residuo vegetal (F11), que se pudren poco a poco y vuelven al suelo como materia orgánica (F10). Cuando le queda menos de `fraccion_tocon` de lo que tenía al morir, pasa a **tocón**; al cabo de `anios_tocon`, desaparece y lo que quede va entero al suelo. Ninguna planta desaparece de golpe sin dejar su masa (pilar 3; D36: el árbol muerto o su tocón dejan ver el sitio).

**Reproducción y rebrote** (decisión del usuario, 2026-11-26: el MVP exige crecimiento o rebrote)
14. **Rebrote y agotamiento de la cepa** (decisión del usuario, 2026-11-27, pregunta 24). Las especies con `rebrota` = sí (chopo, sauce, taray, retama, nopal, junco) brotan de cepa o de raíz cuando se talan vivas: la planta conserva su identificador y su edad; su tamaño pasa a `mín(S, s_rebrote)` (una planta más pequeña que `s_rebrote` no crece por talarla) y crece con su tasa por `factor_rebrote`, porque la raíz ya está hecha, hasta llegar a su S_pot (regla 10). Cada tala **cuesta vigor**: σ baja `dano_tala`; si σ llega a 0, la cepa muere (queda muerta en pie, regla 13) y no rebrota. La planta recuerda su `s_base`, el tamaño con el que quedó tras la última tala (0 si nunca se taló), y la tala siguiente solo paga lo crecido por encima de él (F11). Así talar cada año no da más leña que esperar: se paga el crecimiento, no el tamaño, y una cepa talada a menudo se agota: tras una tala el vigor se recupera despacio (`recuperacion_vigor_tala_dia`, pregunta 30b), así que talar cada año agota la cepa y un turno de varios años rinde más. Si las condiciones no le sirven, pierde vigor y muere como cualquier planta. La raíz no encoge con el rebrote (`S_raiz`, regla 6). Las especies sin rebrote (romero, tomillo; el borrador no lo dice, análisis propio: son germinadoras obligadas) pasan a tocón al talarlas. Una planta muerta nunca rebrota.
15. **Herbácea espontánea.** En cada celda de tierra libre (regla 18) hay una cobertura verde h, de 0 a 1, y una biomasa seca. La h tiende a un objetivo que dan la humedad efectiva de la celda (con el `tau_humedad_dias` corto de la herbácea), la fertilidad y la luz que dejan las copas (F8). Cuando sube, sube despacio; cuando baja (el verano), la parte que se pierde pasa a herbácea seca, que se pudre y va al suelo (F8, F10). No necesita semillas que lleguen: se supone un banco de semillas en todo el suelo de tierra (lore 5.3: el valle no está muerto). También lo hay en una celda excavada hasta un fondo sin suelo, **frenado, no anulado**: su fertilidad baja el objetivo pero deja un mínimo `f_suelo_min_herb` en F8 (decisión del usuario, 2026-11-27, pregunta 27), coherente con la viabilidad continua. Como el resto de la vegetación, la herbácea con poca fertilidad, humedad o luz crece menos: su objetivo h_obj es el **mínimo** de sus factores (F8). **Bajo una pasarela también crece**, pero menos, porque el tablero le quita luz (F8; decisión del usuario, 2026-12-24, pregunta 33).
16. **Dispersión y germinación** (lore 6.2: reproducción y dispersión; B: ecology, «Crecimiento autónomo»: los maduros dispersan semillas a zonas adyacentes). Entra en el MVP (decisión del usuario, 2026-11-27, pregunta 5): sin ella el valle solo podría perder plantas, y la fantasía (el verde que sigue al agua sin que nadie lo plante) no se cumpliría.
    - Una vez al año, al empezar su `estacion_dispersion`, cada planta adulta viva lanza `propagulos_por_anio` × σ propágulos (redondeado hacia abajo) a puntos sorteados en un círculo de `radio_dispersion_m` (F12).
    - Un propágulo germina si cae en una celda libre para germinar (regla 18), a `distancia_min_m` o más de cualquier tronco o tocón de otra planta individual, en una celda donde la especie tiene v ≥ `v_germinacion`, y si un sorteo da menos que `prob_establecimiento` × v.
    - La planta nueva nace como plántula, con S = `s_plantula`, σ = 1 y edad 0, y recibe un identificador nuevo.
    - En el MVP solo dispersan las especies que hay en el valle: no llegan semillas de fuera del valle (decisión del usuario, 2026-11-27, pregunta 9).
    - **Dispersión por la fruta** (decisión del usuario, 2026-12-30). Al cerrar la ventana de fruta, cada `fruit_kg_per_far_seed` kg que nadie ha cosechado en una planta lanza un propágulo a un punto sorteado hasta `far_dispersal_radius_m`. Germina con las mismas condiciones que los demás, con `far_establishment_probability` × v. Lo que no llega a un propágulo entero se decide por sorteo (propósito `vegetation.far_dispersal`). Hasta que haya fauna, «los animales se llevan la fruta» es solo esta regla. Se frena cosechando, dando sombra o cubriendo el suelo: un nopal no nace en una celda ocupada.
17. **Plantar** (comando para otros sistemas). Crea una planta de una especie en una posición, como plántula, si la celda está libre para germinar y se cumple `distancia_min_m`; si no, el comando se rechaza y no crea nada. No mira la viabilidad: se puede plantar donde la especie morirá, y morirá (pilar 2: plantar es poner una causa; D36: el árbol del difunto puede morir). Lo usan en el MVP `colonos/ciclo-de-vida` (el árbol del difunto) y después `ecologia/reforestacion`.
    - **Etiqueta de origen** (decisión del usuario, 2026-11-29, ciclo de vida, requisito 12): el comando admite una etiqueta de origen opcional (`difunto`, con el identificador del difunto como dato) que vegetación guarda en la planta; no cambia cómo crece ni cómo muere. Una planta sin etiqueta es una planta normal.
    - **Estado por identificador:** vegetación publica el estado de una planta por su identificador estable (Viva, muerta en pie, tocón o desaparecida), para que quien la plantó la encuentre al aplicarse el comando y la siga.

**Dónde puede haber vegetación**
18. **Celda libre para germinar.** Una celda donde puede nacer una planta o crecer la herbácea: su capa es de tierra (no de tipo roca); no es de un muro, una pared de roca, un edificio, un camino construido, un acopio ni la huella de una obra en curso; no tiene un montón suelto (el montón tapa el suelo y no germina nada; decisión del usuario, 2026-11-27, pregunta 12); y no tiene agua visible (estado Con agua o Inundado), salvo para las especies con `germina_en_agua` (el junco) (el tablero de una pasarela **no** es un camino construido a estos efectos: las celdas bajo él siguen libres y solo pierden luz, F8; pregunta 33); y **no tiene un cultivo anual en curso** de `agricultura/cultivos` (la celda es del cultivo, no libre para la herbácea ni para la dispersión; propuesta 1a de cultivos, aplicada 2026-11-30; el escardado queda fuera del MVP). La herbácea de una celda que deja de ser libre tiende a 0 (F8), y la de una celda terraformada se pierde por la regla 21.
19. **Cobertura** (F7). Cada día, vegetación publica en cada celda la cobertura vegetal, de 0 a 1: la unión de la de las copas vivas que cubren la celda, la de la herbácea verde y la de los cultivos según su fase, que publica `agricultura/cultivos` (decisión del usuario, 2026-11-26: el campo verde cuenta, el segado no; clima, regla 11).
    - La copa de una planta viva es un disco cuyo radio crece con el tamaño (F7). Cada celda recibe de ella una cobertura proporcional a la **fracción del área de la celda** que cubre el disco, y no solo si le cubre el centro (decisión del usuario, 2026-11-27, pregunta 28): una copa pequeña (planta joven o pobre) cubre una fracción pequeña, no cero ni toda la celda. Las plantas muertas y los tocones no cuentan.
    - En una celda de muro, de pared de roca o de capa de roca, la cobertura publicada es siempre 0, aunque una copa vecina pase por encima (contrato con clima: «que su cobertura sea 0 en un muro o en roca lo garantiza vegetación»).
    - En una celda con agua visible, vegetación publica la cobertura tal cual y la ponen a 0 quienes la leen, clima e hidrología (clima, regla 11; hidrología, F2 a F4; contexto decidido). La cobertura de la orilla de un sitio con lámina (hidrología, F4) la calcula hidrología con las celdas vecinas: la media de la cobertura publicada en las celdas sin agua visible a `radio_orilla_m` o menos (aceptada por el usuario el 2026-11-27, pregunta 11; `radio_orilla_m` es parámetro nuevo de hidrología, propagación).
    - Las especies caducifolias (chopo, sauce, taray) cubren `cobertura_invierno_frac` en invierno (decisión del usuario, 2026-11-27, pregunta 7). Cómo se distingue en la vista una caducifolia en invierno de una planta muerta lo fija el art-director (requisito visual, abajo).
20. **Agua que consumen las plantas** (F9). Cada día, vegetación publica por celda T_plantas, el consumo que piden las plantas (hidrología, F3), con la ET0 de la estación y el `kc` de lo que cubre la celda (método del coeficiente de cultivo de FAO-56, Allen et al., 1998, simplificado: un solo coeficiente por especie). Hidrología decide cuánto se consume de verdad (su tope de F3). El consumo de los cultivos lo suma vegetación con el que publique `agricultura/cultivos`, como la cobertura (vegetación suma el de los cultivos y publica un solo T_plantas; decisión del usuario, 2026-11-27, pregunta 19).

**Cambios que vienen de fuera**
21. **Talar, retirar y cambios del terreno** (terraformación, regla 13; recursos, regla 10).
    - **Talar** (comando de `produccion/recoleccion`): la planta entrega su madera, su leña y su residuo vegetal (F11): **solo lo crecido desde su último rebrote**, y proporcional a su tamaño, así que una planta pequeña o pobre rinde poco. Si está viva y rebrota, rebrota (regla 14); si está viva y no rebrota, pasa a tocón; si está muerta en pie, pasa a tocón. Un tocón no se tala. **Un árbol con la etiqueta de origen `difunto` no es talable** (decisión del usuario, 2026-11-29, R22 de recolección): vegetación rechaza el comando de talar sobre él. Sí se puede retirar (una obra lo despeja, regla siguiente) y muere o se seca como cualquier planta.
    - **Retirar** (comando de `mundo/terraformacion`, o de quien despeje una huella): la planta entrega lo mismo que al talarla (F11; si es un tocón, lo que le quede) y **desaparece con su raíz**: no rebrota ni deja tocón, porque la obra cambia la capa donde está (decisión del usuario, 2026-11-27, pregunta 6). El trabajo de talar y de retirar es el mismo parámetro, `horas_retirar_planta`, que no es de vegetación (terraformación, regla 13).
    - Vegetación entrega las cantidades a quien envió el comando; no crea montones ni lotes. Dónde nacen lo decide quien tala o retira, con la regla 9 de recursos (montón en su sitio o en tránsito).
    - **Cambio de una celda** (aviso de zona modificada de terraformación): la herbácea verde y seca de esa celda pasa entera al aporte de materia orgánica de la celda en ese paso y se pone a 0 (requisito S4, aceptado por suelo en su regla 15).
22. **Lo que el jugador no puede hacer:** ordenar que una planta crezca, elegir su tamaño, curarla, moverla, ni cambiar la lluvia plantando (D14). Solo cambia las condiciones (agua, relieve, tala, en el futuro plantar) y la vegetación responde.
23. **Sin avisos ni predicciones** (criterio del usuario, 2026-11-25). La muerte de una planta, de un soto o de un bosque no genera aviso: se ve en el mundo. Vegetación no publica previsiones (cuánto crecerá, cuándo morirá); solo el estado actual.

**Tiempo, fases y determinismo**
24. **Paso diario interno en la fase 3** (`partida/tiempo`, regla 12). Vegetación no tiene procesos por paso. En el paso que cierra el día corre su paso diario, después del de hidrología (porque lee la humedad y los estados del día; caminos no se lee con ella, así que su orden relativo es indiferente), con la fecha del anuncio, en este orden (F0):
    1. aplica las reacciones al cambio de estación, si lo hay: la dispersión de las especies cuya `estacion_dispersion` empieza (regla 16);
    2. actualiza cada planta en el orden de su identificador: humedad efectiva, viabilidad, vigor, tamaño, edad, muerte;
    3. pudre las plantas muertas y los tocones;
    4. actualiza la herbácea de cada celda;
    5. calcula y publica la cobertura, el consumo de las plantas y el aporte de materia orgánica del día.
    - Hidrología, que corre antes en la fase 3, usa la cobertura del día anterior; clima, en la fase 5, la de hoy (mapa de sistemas, ciclo 3). Suelo corre **entre hidrología y vegetación**: orden hidrología → suelo → vegetación → cultivos (decisión del usuario, 2026-11-27, pregunta 18; ya declarado en `partida/tiempo`, regla 12 y tabla de dependencias). Vegetación lee la salud que suelo cerró hoy, y suelo lee el aporte y la cobertura que vegetación publicó el día anterior.
    - Los comandos (talar, retirar, plantar) se aplican en la fase 1 del paso siguiente al que se emiten (`partida/tiempo`, regla 12), en el orden total de comandos.
25. **Clases de procesos** (`partida/tiempo`, regla 4):
    - **Tasas lentas** (por día natural, × `factor_calendario` en cada paso diario): la humedad efectiva, el vigor por estrés y por anegamiento, el crecimiento, la edad, la herbácea, la descomposición y la hojarasca.
    - **Muestras por día de juego:** el daño por helada y por calor (lee la foto del microclima del día).
    - **Eventos:** la dispersión, una vez por año en su estación (el año de calendario es un año natural: no cambia con `dias_por_estacion`).
    - Las tasas lentas se aplican con su solución exacta para v constante en el paso (F1, F6, F8, F10), así que el invariante por proceso de tiempo se cumple por construcción mientras v no cambie dentro del día (→ ADR si se quiere más fino).
26. **Determinismo.** Vegetación usa tiradas por clave (ADR-0005, A-3), con propósitos propios con nombre `<sistema>.<propósito>` (uno por sorteo: edad máxima, dispersión y germinación; p. ej. `vegetacion.edad_maxima`; los nombres definitivos los fija la historia), separados de los de clima. Cada tirada depende solo de la semilla, el propósito y su clave (ID de texto de la especie, identificador de la planta, año, etc.), no de las tiradas anteriores: añadir una especie o una planta no desplaza los sorteos de las demás y no hay generador con estado ni orden de sorteo que respetar. Con la misma semilla, los mismos datos y los mismos comandos en los mismos pasos, la vegetación es la misma en el mismo equipo, a cualquier velocidad.
27. **Estado inicial.** La generación entrega cada planta con identificador, especie, posición y edad (su regla 8). Al terminar el asentamiento del agua, vegetación completa cada planta: S sale de su edad con v = 1 y σ = 1 (F6 invertida), `S_raiz` = S, `s_base` = 0, σ = 1, H_ef es la H de su raíz con el agua asentada, y sortea su edad máxima en el orden de identificador. **Decisión del usuario (2026-11-27, pregunta 29a):** S no se limita a S_pot en el arranque: una planta generada en un sitio pobre (grava) arranca con el tamaño de su edad, no con el que su sitio le permitiría, y no encoge (regla 10); lo que cambia con el sitio es lo que crece después. Se hace así para que V16 y V21 de la generación se cumplan con las cantidades de la lista. La herbácea de cada celda empieza en su objetivo con el agua asentada (F8), sin biomasa seca. Durante el asentamiento, vegetación no avanza, e hidrología usa la cobertura de las plantas generadas, sin herbácea (contrato provisional de hidrología).
28. **Fruta del nopal** (decisión del usuario, 2026-11-30, E-B1 (a): la fruta pasa a vegetación; antes era una propuesta de `produccion/recoleccion`). Una especie puede tener `comida_kg_adulta` > 0: la fruta que da una adulta plena por temporada, en kg de `prickly_pear_fruit` (unidades naturales: la fruta no escala con k; k se aplica al retirar, `partida/tiempo`, F2). En el MVP solo el `nopal` (6 kg). La fruta de una planta es la de F13: crece con su tamaño y vigor, madura durante `dias_maduracion` desde `dia_inicio_fruto` y se puede cosechar en la ventana de `dias_ventana` días. **Vegetación publica cuánta fruta madura hay en cada planta (`disponible`); no la recoge ni la lleva**: recoger frutos y su destino son de `produccion/recoleccion` (regla 8), que descuenta `cosechado_p` (estado de la planta, va al guardado) y le avisa a vegetación. Lo no cosechado al acabar la ventana cae al suelo como materia orgánica y dispersa la especie (regla 16); no se acumula entre temporadas. Fruta no es madera, leña ni residuo: una planta con fruta sigue necesitando al menos una de las tres (recursos, regla 2). Una planta muerta o con S < `s_fructifica_min` no da fruta. La nopalera de arranque (cuántas plantas y dónde) es de `mundo/generacion-del-mapa`, regla 8 (nopalera).
29. **Plantación mínima en el MVP** (D-A3, revisión cruzada 2026-11-30; `[PREGUNTA: aplicada la recomendada — el MVP trae una plantación mínima con el comando plantar, para que la fantasía de «después de reforestar» de hidrología sea posible; el diseño de viveros y de plantación por zonas sigue en Vertical slice]`). Además del árbol del difunto, el jugador puede plantar plántulas de una especie en celdas libres con una herramienta mínima (marca individual, sin zonas ni vivero, sin coste de semilla propio del MVP) que emite el comando `plantar` (regla 17); lo especifica `ecologia/reforestacion` y mientras no exista, el comando se envía desde SimCli. Sigue valiendo la regla 17: no se comprueba la viabilidad y la planta puede morir.
30. **Plaga del nopal** (decisión del usuario, 2026-12-30; la cochinilla, *Dactylopius opuntiae*). Una vez al año, si a `pest_radius_m` de un nopal adulto hay al menos `pest_min_hosts` nopales adultos y son al menos `pest_host_share` de las leñosas, su nopalar puede infestarse con `pest_annual_probability` (sorteo por clave, propósito `vegetation.prickly_pear_pest`). Un nopal infestado pierde vigor, y con él fruta (F13), hasta morir en `pest_years_to_kill` años, y la pasa a los nopales que están a `pest_spread_m` o menos. Retirar la planta la elimina. El estado va al guardado. **Se ve** en motas blancas en las palas; sin aviso ni pronóstico (regla 23): los umbrales son condiciones internas. Se frena dejando huecos, mezclando especies o arrancando las enfermas (`produccion/recoleccion`, desbroce).
    - **Plantas de arranque adultas.** Para que se cumplan tal cual V16 y V21 de la generación (madera y leña de arranque con la cantidad por planta de la lista), el rango de edades de colocación de las especies que pueden ser de arranque empieza en una edad que da S ≥ `s_madurez`, y una planta con S ≥ `s_madurez` entrega la cantidad entera de la lista (F11). Lo comprueba la validación de datos (Parámetros).

### Estados y transiciones

Estado de una planta individual. Las etapas (plántula, joven, adulta) son subestados de Viva y salen del tamaño (regla 11).

| Estado | Pasa a | Cuándo |
|---|---|---|
| (no existe) | Viva (plántula) | Germina un propágulo (regla 16) o llega un comando de plantar válido (regla 17) |
| (no existe) | Viva (su etapa por S) | La generación la coloca (regla 27) |
| Viva | Viva, otra etapa | S cruza `s_joven` o `s_madurez` al crecer (regla 10) |
| Viva | Viva (rebrote: S = `mín(S, s_rebrote)`, σ − `dano_tala`) | Se tala y su especie rebrota, y σ − `dano_tala` > 0 (regla 14) |
| Viva | Muerta en pie | Se tala y σ − `dano_tala` ≤ 0: la cepa se agota (regla 14) |
| Viva | Muerta en pie | σ llega a 0, o la edad llega a su edad máxima (reglas 9, 12, 13) |
| Viva | Tocón | Se tala y su especie no rebrota (regla 14) |
| Muerta en pie | Tocón | Se tala, o lo que le queda baja de `fraccion_tocon` de lo que tenía al morir (regla 13, F10) |
| Tocón | Desaparece | Pasan `anios_tocon` desde que es tocón; lo que le quede va entero al suelo (regla 13) |
| Viva, Muerta en pie o Tocón | Desaparece | Se retira (regla 21) |

No hay transiciones de Muerta en pie ni de Tocón a Viva. Una planta Viva con σ > 0, por debajo de su edad máxima y que no se tala sigue Viva.

Estado de la herbácea de una celda: no tiene estados discretos; es h (verde) y la biomasa seca (regla 15). La vista distingue verde, agostada y desnuda por esos dos números (Requisitos visuales).

### Interacción con otros sistemas

Vegetación cambia solo su propio estado. Los demás sistemas le mandan comandos (talar, retirar, plantar) y leen lo que publica.

| Sistema | Entra a vegetación | Sale de vegetación | Dueño de la interfaz |
|---|---|---|---|
| partida/tiempo | Contador de días naturales, `factor_calendario`, estación y cambio de estación, fase 3 (regla 12) | — | Tiempo |
| agua/hidrologia | Humedad del suelo H y estado (Con agua, Inundado) por celda, cerrados en la fase 3 de hoy | Cobertura por celda (la del día anterior, en su F0); T_plantas por celda; `mejora_veg`, `sombra_veg` y `sombra_orilla` (pasan a vegetación con los mismos valores, globales en el MVP; decisión del usuario, 2026-11-27, pregunta 10; propagación a hidrología); `cobertura_orilla` según la regla 19 (pregunta 11) | Hidrología (la humedad y el tope del consumo); vegetación (cobertura, consumo y coeficientes) |
| mundo/clima | Foto del microclima del día (mínima y máxima locales de la celda de microclima, de 8 m, en la que está la celda de la planta, sin interpolar; clima, regla 10; ADR-0023); ET0 de la estación (F9) | Cobertura por celda (la de hoy, en la fase 5) | Clima (el microclima); vegetación (la cobertura, y que sea 0 en muro y roca) |
| mundo/generacion-del-mapa | Plantas iniciales (identificador, especie, posición, edad); sustrato de la capa; mapa estático del agua | Condición de colocación de cada especie (regla 8, F4); madera, leña y residuo vegetal por planta adulta; rango de edades de colocación | Vegetación (las condiciones y las cantidades); generación (dónde coloca) |
| mundo/terraformacion | Comando retirar (plantas de la huella); aviso de zona modificada; sustrato de la capa, muros y paredes | Madera, leña y residuo vegetal de cada planta retirada (F11); plantas de una huella (para su F3) | Terraformación (la obra y su coste); vegetación (lo que da cada planta) |
| produccion/recoleccion | Comando talar; cosecha de fruta (`cosechado_p`) | Madera, leña y residuo vegetal de la planta talada (F11); fruta madura disponible (F13, regla 28); qué plantas hay y en qué estado | Recolección (el trabajo y el destino); vegetación (lo que da y lo que pasa con la planta) |
| produccion/recursos-y-materiales | IDs `madera`, `lena`, `residuos_vegetales`; `masa_por_unidad_kg` de cada uno (F10); celdas con montón (regla 18) | Cantidades por planta (m³) | Recursos (catálogo); vegetación (cantidades) |
| mundo/suelo | Salud del suelo 0–100 por celda, cerrada en la fase 3 de hoy (la fertilidad de F3); `MO` y `pH` en bruto (sin uso por especie en el MVP) | Aporte de materia orgánica por celda, en kg por celda y paso (el total del paso, sin dividir por Δ; F10), con las fijadoras ya incluidas en su valor (requisitos S1–S6, contrato con suelo, su regla 15) | Suelo (la salud y qué hace con la materia orgánica); vegetación (el aporte) |
| agricultura/cultivos | Cobertura y consumo de agua de sus campos por celda, según su fase (provisional: 0) | — (vegetación los suma a lo que publica) | Cultivos (sus valores); vegetación (la suma publicada) |
| colonos/ciclo-de-vida | Comando plantar (el árbol del difunto) | Viabilidad de cada especie en un sitio (para elegir una viable, D36) | Ciclo de vida (dónde y qué); vegetación (la planta y su suerte) |
| ecologia/reforestacion (Vertical slice) | Comando plantar | Viabilidad; más adelante, semillas producidas | Reforestación |
| logistica/caminos, construccion/edificios, mundo/terraformacion (acopios, obras) | Qué celdas están ocupadas (regla 18) | — | Ellos |
| ecologia/estado-ecologico, ecologia/fauna, agricultura/ganaderia (después) | — | Cobertura, especies presentes, plantas (biodiversidad, hábitat, forraje) | Ellos (sus índices); vegetación (el dato) |
| interfaz/herramientas-de-trazado, interfaz/capas-de-informacion | — | Estado de cada planta y de la herbácea; cobertura por celda; causa del estrés del día | Vegetación (el dato) |
| Presentación | — | Por planta: especie, posición, S, etapa, σ, estado, fracción restante si está muerta, si rebrota, identificador (semilla visual); por celda: h, biomasa seca, cobertura | Vegetación (el dato) |
| partida/guardado | — | Todo el estado de las plantas y de la herbácea (el azar por clave no tiene estado que guardar) | Guardado (→ ADR) |

## Fórmulas

Especificación de intención: se formulan las respuestas de una planta a su sitio con funciones simples y acotadas, no un modelo fisiológico. Las tasas son por día natural (`partida/tiempo`, regla 4) y en un paso diario se aplican Δ = días naturales del paso (`factor_calendario`, ≈ 6,0875 con 15 días por estación; 4,565625 el primer día con inicio a las 6:00). Los valores de los ejemplos son los propuestos en Parámetros, que son análisis propio sin fuente citada salvo donde se dice (pregunta 14, decidida: se calibran con el soak y se citan después).

### F0. Orden del paso diario
Es el de la regla 24. Cada paso usa la H y los estados de hidrología de hoy, la foto del microclima del día que se cierra y la salud del suelo que suelo cerró hoy (suelo corre antes en la fase 3).

### F1. Humedad efectiva

La fórmula H_ef se define como:

`H_ef ← H_ef + (H_raiz − H_ef) × (1 − e^(−Δ / τ))`, con `H_raiz = máx(H de su celda y de las celdas cuyo centro está a alcance_raiz_m × S_raiz o menos de la planta)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| H_ef | float | 0–100 | % | calculado | Humedad que la planta "siente", con memoria |
| H_raiz | float | 0–100 | % | calculado | La mayor H al alcance de su raíz; una celda con lámina cuenta 100 (hidrología, F7) |
| H | float | 0–100 | % | agua/hidrologia | Humedad del suelo de la celda, cerrada en la fase 3 de hoy |
| `alcance_raiz_m` | float | 0–30 | m | data/ | Alcance de la raíz de la especie adulta |
| S_raiz | float | 0–1 | — | calculado | Tamaño máximo alcanzado (máx de S en toda su vida, F6); no baja con un rebrote (decidido, pregunta 26) |
| τ = `tau_humedad_dias` | float | 1–365 | días naturales | data/ | Memoria de la especie; ≥ 1 (validación: divide) |
| Δ | float | > 0 | días naturales | partida/tiempo | Días naturales del paso diario |

**Provisional para el MVP (decisión del usuario, 2026-12-25).** Mientras no haya infiltración, la humedad del suelo H no la da la hidrología: se calcula según la distancia d del centro de la celda al agua más cercana (río, estanque o zanja con agua):
- d ≤ 4 m: H = 15 %, el mínimo con el que la herbácea crece del todo;
- de 4 a 12 m: baja en línea recta del 15 % al 10 %, la humedad del suelo seco;
- más allá: 10 %.

Con estos valores la hierba sale entera hasta 4 m del agua y ralea hasta apagarse a los 12 m en limo y arcilla (decisión del usuario, 2026-12-31). En arena y grava manda antes el suelo (F8, el menor de los factores), así que allí el degradado es más corto. Es una humedad solo para la herbácea: las plantas leñosas, aplazadas, no deben leerla (el chopo pide 40 %).

El agua no se consume. Los valores van en `data/`. Se sustituye por la H de la hidrología cuando entre la infiltración (historia hidrología 033a).

**Rango de salida:** 0 a 100, sin recortes: es una media entre dos valores del rango. Con τ muy alto, H_ef casi no cambia; el mínimo de 1 evita la división por 0. Con `alcance_raiz_m` = 0, la planta solo lee su celda. Con `S_raiz` y no con S, un chopo talado (S vuelve a 0,15) a 10 m del agua sigue leyéndola: con `S_raiz` 0,9, su alcance es 15 × 0,9 = 13,5 m ≥ 10 m; con S = 0,15 habría sido 2,25 m y habría perdido el agua.
**Ejemplo:** chopo con τ = 60, H_ef = 30, y su raíz solo llega a suelo con H = 10; Δ = 6,0875: 1 − e^(−0,1015) = 0,0965; H_ef = 30 − 20 × 0,0965 = 28,07.

### F2. Respuesta a la humedad

La fórmula f_H se define como:

`f_H = 1` si `h_min ≤ H_ef ≤ h_max`; `f_H = máx(0, 1 − (h_min − H_ef) / margen)` si `H_ef < h_min`; `f_H = máx(0, 1 − (H_ef − h_max) / margen)` si `H_ef > h_max`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h_min = `h_min_pct`, h_max = `h_max_pct` | float | 0–100 | % | data/ | Rango de humedad de la especie; h_min < h_max (validación) |
| margen = `margen_humedad_pct` | float | 1–50 | % | data/ | Ancho de la rampa a cada lado; > 0 (validación: divide) |
| H_ef | float | 0–100 | % | calculado | F1 |

**Rango de salida:** 0 a 1. Con h_max = 100, la humedad alta nunca molesta (el chopo); con h_max bajo, el exceso de agua estorba (la retama junto a la acequia).
**Ejemplos** (con los márgenes del catálogo, ensanchados por la viabilidad continua: los márgenes más anchos hacen que una humedad algo baja frene sin matar): chopo (40–100, margen 20): H_ef = 35 → 0,75; 30 → 0,5; 20 → 0; 50 → 1. Retama (15–40, margen 20): H_ef = 45 → 0,75; 50 → 0,5; erial con H_ef = 10 → 0,75; H_ef = 0 → 0,25 (vive aun en seco total). Herbácea (15–100, margen 5): erial con H_ef = 10 → 0.

### F3. Viabilidad

La fórmula v se define como:

`v = adm_sustrato × mín(f_H, f_suelo, f_luz)`, con
`f_suelo = clamp((F − fert_min) / (fert_opt − fert_min), 0, 1)` y
`f_luz = 1 − sombra × (1 − tolerancia_sombra)`, `sombra = 1 − Π_j (1 − densidad_copa_j × fen_j × frac_j)` sobre las plantas vivas j más altas que la planta, con `frac_j` la fracción del área de la celda de su tronco que cubre la copa de j (F7)

La viabilidad es **continua** y limitada por el peor factor (decisión del usuario, 2026-11-27, preguntas 22 y 28). Escala el crecimiento y el tamaño potencial (F6): v = 1 es un sitio perfecto; v = 0,25, uno donde la planta vive poco desarrollada.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| adm_sustrato | int | 0 o 1 | — | calculado | 1 si el sustrato de la capa está en los `sustratos` de la especie (regla 7) |
| F | float | 0–100 | — | mundo/suelo | Fertilidad de la celda = salud del suelo (su regla 6), la de hoy |
| fert_min = `fertilidad_min`, fert_opt = `fertilidad_opt` | float | 0–100 | — | data/ | Fertilidad mínima y óptima de la especie; fert_min < fert_opt (validación: divide) |
| densidad_copa_j = `densidad_copa` | float | 0–1 | — | data/ | Cuánta luz intercepta la copa de j |
| frac_j | float | 0–1 | — | calculado | Fracción del área de la celda del tronco cubierta por el disco de la copa de j (F7; → ADR: cálculo sobre la rejilla) |
| fen_j | float | 0–1 | — | calculado | 1, o `cobertura_invierno_frac` de j en invierno si es caducifolia |
| `tolerancia_sombra` | float | 0–1 | — | data/ | 1: la sombra no le afecta |
| altura | float | ≥ 0 | m | calculado | `altura_adulta_m` × S; «más alta» es estrictamente mayor |

**Rango de salida:** 0 a 1. Cada factor está en [0, 1], así que el mínimo también. No hay bonificación por encima de 1: una fertilidad alta no hace crecer más deprisa que el óptimo (la mejora del suelo se ve en F). Con el mínimo, un factor excelente no compensa uno malo (a diferencia del producto, que además castigaba varios factores medios a la vez hasta casi 0).
**Ejemplos:** chopo joven con f_H = 0,75 (H_ef = 35, margen 20) en suelo con F = 45 (fertilidad 0–10: f_suelo = 1), bajo un chopo adulto (densidad 0,6) cuya copa cubre toda su celda (frac = 1), fuera del invierno: sombra = 0,6; con tolerancia 0,1, f_luz = 1 − 0,6 × 0,9 = 0,46; v = mín(0,75, 1, 0,46) = 0,46 (con el producto habría sido 0,35). Chopo en grava del erial (F = 2,5; fertilidad 0–10) con la raíz al agua (H_ef = 100): f_suelo = 0,25, v = 0,25. En arena (F = 7,5), v = 0,75.

### F4. Condición de colocación (para la generación)

La condición se define como:

`colocable = adm_sustrato ∧ distancia_agua_min_m ≤ d_agua ≤ distancia_agua_max_m ∧ f_suelo(F_ini[sustrato]) ≥ v_germinacion`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| adm_sustrato | int | 0 o 1 | — | calculado | Como en F3, con el sustrato de la capa generada |
| F_ini[sustrato] | float | 0–100 | — | mundo/suelo | Salud inicial del sustrato de la capa generada: suelo, F2 con `mo_inicial_pct` y `ph_base` (grava 2,5; arena 7,5; limo 20; arcilla 25) |
| d_agua | float | ≥ 0 | m | calculado | Distancia en planta, entre centros de celda, a la celda más cercana del cauce del río o de la charca inicial del mapa estático del agua (generación, regla 7), sin ramblas ni meandros (generación, regla 8) |
| `distancia_agua_min_m`, `distancia_agua_max_m` | float | 0–5000 | m | data/ | Banda de la especie; mín ≤ máx. «Sin máximo» es 5000 (más que el mapa) |

**Rango de salida:** sí o no.
**Ejemplo:** chopo (limo, arena, grava, arcilla; 0–12 m; fertilidad 0–10): una celda de limo a 10 m de la charca es colocable; a 40 m, no; una de grava a 10 m también (f_suelo = 2,5/10 = 0,25 ≥ `v_germinacion` 0,2). Con la fertilidad antigua del chopo (5–30), la grava habría dado f_suelo = 0 y la colocación se habría rechazado, o el chopo habría empezado a morir. Retama (grava, arena, limo; 20 m o más; fertilidad 0–5): una celda de grava de una ladera a 300 m del cauce es colocable (f_suelo = 0,5).

### F5. Vigor

La fórmula σ se define como:

`σ ← mín(1, σ + ρ × Δ)` si `v ≥ v_estres`, con `ρ = recuperacion_vigor_tala_dia` mientras la planta está en recuperación de tala (desde que se talló hasta que σ vuelve a 1) y `ρ = recuperacion_vigor_dia` si no; `σ ← σ − dano_estres_dia × (v_estres − v) / v_estres × Δ` si `v < v_estres`
y después, en el mismo paso: `σ ← σ − dano_helada × [T_min_loc < t_helada_letal_c] − dano_calor × [T_max_loc > t_calor_max_c] − dano_anegamiento_dia × Δ × [agua visible en su celda]`, y `σ ← máx(0, σ)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| σ | float | 0–1 | — | calculado | Vigor |
| v | float | 0–1 | — | calculado | F3 |
| `v_estres` | float | 0,05–0,5 | — | data/ | Viabilidad por debajo de la cual la planta sufre; > 0 (validación: divide) |
| `recuperacion_vigor_dia` | float | 0,001–0,2 | 1/día natural | data/ | Recuperación con buenas condiciones |
| `recuperacion_vigor_tala_dia` | float | 0,0003–0,02 | 1/día natural | data/ (provisional) | Recuperación de una cepa tras una tala (pregunta 30b); la planta guarda una marca «en recuperación de tala» (en el guardado) hasta que σ vuelve a 1 |
| `dano_estres_dia` | float | 0,001–0,2 | 1/día natural | data/ | Pérdida con v = 0 |
| `dano_helada`, `dano_calor` | float | 0–1 | por día de juego | data/ | Pérdida por un día de helada o de calor letal (muestra por día de juego, sin escalar) |
| `t_helada_letal_c`, `t_calor_max_c` | float | −40–10 / 25–60 | °C | data/ | Umbrales de la especie, sobre la foto del microclima (clima, F7) |
| T_min_loc, T_max_loc | float | — | °C | mundo/clima | Mínima y máxima locales del día en la celda de microclima del sitio |
| `dano_anegamiento_dia` | float | 0–0,2 | 1/día natural | data/ | Pérdida por día natural con la celda en Con agua o Inundado |
| [·] | int | 0 o 1 | — | calculado | 1 si se cumple |

**Rango de salida:** 0 a 1, con el recorte a 0 al final (la muerte). Con `dano_estres_dia` en 0 una planta no moriría nunca de sed; por eso su rango empieza en 0,001.
**Ejemplos:** con los valores propuestos (`v_estres` 0,15, `dano_estres_dia` 0,01), un chopo con v = 0,10 pierde 0,01 × (0,05 / 0,15) × 6,0875 = 0,0203 por día de juego y muere en unos 49 días de juego (3,3 estaciones) si nada cambia; con v = 0, pierde 0,0609 y muere en 16,4 días de juego (unos 100 días naturales). Con v ≥ 0,15 recupera 0,02 × 6,0875 = 0,12 por día de juego: **un chopo con v = 0,25 (grava) vive y no se deteriora**, aunque crezca poco (F6). `v_estres` bajó de 0,2 a 0,15 (pregunta 22) para que las plantas de arranque en grava (v mínima 0,25) y los márgenes de humedad (retama con H_ef = 0, v = 0,25) queden dentro de lo habitable. Un nopal (−6 °C) en una hondonada con una mínima local de −8 °C pierde 0,2 ese día: cinco noches así lo matan.

### F6. Tamaño (crecimiento)

La fórmula S se define como:

`S_pot = mín(1, v / v_pleno)`; si `S < S_pot`: `S ← S_pot − (S_pot − S) × e^(−r × f × v × σ × Δ)`; si no, S no cambia. Después, `S_raiz ← máx(S_raiz, S)`. Con `r = ln((1 − s_plantula) / (1 − s_madurez)) / (anios_hasta_adulta × 365)`; `f = factor_rebrote` si la planta está rebrotando (desde la tala hasta llegar a su S_pot o a `s_madurez`), 1 si no

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| S | float | 0–1 | — | calculado | Tamaño relativo a la adulta plena |
| r | float | > 0 | 1/día natural | calculado | Tasa de la especie |
| `anios_hasta_adulta` | float | 0,1–200 | años naturales | data/ | De plántula a adulta con v = σ = 1 |
| `s_plantula`, `s_joven`, `s_madurez`, `s_rebrote` | float | 0–1 | — | data/ (globales) | 0 < s_plantula < s_joven < s_madurez < 1 y s_plantula ≤ s_rebrote < s_madurez (validación) |
| `factor_rebrote` | float | 1–5 | — | data/ | Cuánto más deprisa crece un rebrote |
| `v_pleno` | float | 0,3–1 | — | data/ (global) | Viabilidad a partir de la cual el sitio deja llegar a la adulta plena; por debajo, el tamaño potencial es v / `v_pleno` |
| S_pot | float | 0–1 | — | calculado | Tamaño máximo que el sitio permite hoy |
| v, σ | float | 0–1 | — | calculado | F3, F5 (los del paso, ya actualizados) |

**Rango de salida:** S < S_pot ≤ 1 al crecer, y nunca baja (sí lo devuelve a `mín(S, s_rebrote)` una tala, regla 14). Es la solución exacta de dS/dt = r f v σ (S_pot − S), así que aplicar Δ días de golpe da lo mismo que en subpasos con v y σ constantes (invariante de `partida/tiempo`, regla 4). Con v = 0 o σ = 0, S no cambia. Con v ≥ `v_pleno` es la fórmula de la tasa de antes. **Viabilidad continua:** la viabilidad escala a la vez la tasa (el factor v del exponente) y el potencial (S_pot): una planta en el margen crece más despacio y se queda más pequeña.
**Inversa (estado inicial, regla 27):** S(edad) = 1 − (1 − s_plantula) × e^(−r × edad_dias), con v = σ = 1.
**Ejemplos:** chopo, 12 años, `s_plantula` 0,02, `s_madurez` 0,9: r = ln(9,8) / 4380 = 5,21 × 10⁻⁴. Con v = 0,8 (S_pot = 1), σ = 1 y S = 0,5, en un día de juego: 1 − 0,5 × e^(−0,00254) = 0,5013. Un chopo generado con 15 años tiene S = 1 − 0,98 × e^(−2,853) = 0,944 (adulto).
**El mismo chopo plántula (S = 0,02), con σ = 1 constante, a los 12 años naturales (4.380 días):**
| Sitio | v | S_pot | Exponente r × v × 4380 | S a los 12 años |
|---|---|---|---|---|
| Perfecto (limo con agua) | 1 | 1 | 2,282 | 0,900 (adulto) |
| Arena (F = 7,5; fertilidad 0–10) | 0,75 | 0,9375 | 1,712 | 0,772 (joven grande) |
| Grava (F = 2,5) | 0,25 | 0,3125 | 0,5706 | 0,147 (plántula alta) |
Y en la grava el chopo nunca pasa de S = 0,3125 (una planta joven toda su vida, que no dispersa) y tarda unos 66 años en llegar a S = 0,3, frente a unos 12 años en un sitio perfecto. Es lo que pide la viabilidad continua: en la grava vive, pero poco desarrollado. **Rebrote con `factor_rebrote` 2** (S = 0,15, v = 1): a los 8 años (2.920 días), S = 1 − 0,85 × e^(−2 × 5,21 × 10⁻⁴ × 2920) = 0,959; en la grava (v = 0,25) el mismo rebrote llega a S = 0,3125 − 0,1625 × e^(−2 × 1,30 × 10⁻⁴ × 2920) = 0,3125 − 0,1625 × 0,468 = 0,236.

### F7. Cobertura de una celda

La fórmula cob se define como:

`cob = 1 − (1 − c_leñ) × (1 − c_herb) × (1 − c_cult)`, con `c_leñ = 1 − Π_j (1 − densidad_copa_j × fen_j × frac_j)` sobre las plantas vivas j cuya copa toca la celda, `frac_j = área(disco de copa de j ∩ celda) / área de la celda`, `r_copa_j = r_copa_adulta_m_j × √S_j`; `cob = 0` en muro, pared de roca o capa de roca

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| c_leñ | float | 0–1 | — | calculado | Cobertura de las copas |
| frac_j | float | 0–1 | — | calculado | Fracción del área de la celda que cubre el disco de la copa de j (decisión del usuario, 2026-11-27, pregunta 28); 1 si el disco cubre la celda entera |
| `r_copa_adulta_m` | float | 0,1–15 | m | data/ | Radio de la copa adulta plena; el área crece con S |
| densidad_copa, fen | float | 0–1 | — | data/ · calculado | F3 |
| c_herb = h | float | 0–1 | — | calculado | Herbácea verde (F8) |
| c_cult | float | 0–1 | — | agricultura/cultivos | Cobertura de sus campos según su fase, leída **del cierre de ayer** (0 si no hay cultivo). El nopal plantado y demás perennes cuentan como plantas de esta especificación con su cobertura propia: sin suma de cultivos (propuesta 1b) |

**Rango de salida:** 0 a 1. La unión nunca pasa de 1. La copa de una plántula de chopo (S = 0,02) mide 4 × 0,14 = 0,57 m de radio, 1,0 m² en una celda de 16 m² (frac = 0,063): aporta una cobertura pequeña y no nula, en lugar de 0 o de toda la celda. El cálculo exacto de la intersección con la rejilla es del ADR.
**Ejemplos** (celda de 16 m² de ejemplo, 4 m de lado; el área real es del ADR): una celda bajo un chopo adulto (radio de copa 4 m, que cubre toda la celda del tronco: frac = 1; densidad 0,6) con h = 0,3 y sin cultivo: c_leñ = 0,6; cob = 1 − 0,4 × 0,7 = 0,72. En invierno (caducifolia, 0,2): c_leñ = 0,12; cob = 1 − 0,88 × 0,7 = 0,384. **Chopo pobre de la grava** (S = 0,15 a los 12 años, F6): radio de copa 4 × √0,15 = 1,549 m, disco de 7,54 m² dentro de su celda: frac = 0,471 y c_leñ = 0,6 × 0,471 = 0,283, menos de la mitad que el adulto; con h = 0,3, cob = 1 − 0,717 × 0,7 = 0,498. Menos tamaño, menos cobertura (y menos T_plantas, F9).

### F8. Herbácea espontánea

Las fórmulas se definen como:

`h_obj = libre × mín(f_H_herb, máx(f_suelo_min_herb, f_suelo_herb), f_luz_herb)`, con `f_luz_herb = 1 − sombra_herb × (1 − tolerancia_sombra_herb)` y `sombra_herb = 1 − (1 − c_leñ) × (1 − c_tablero)`
si `h_obj ≥ h`: `h ← h_obj − (h_obj − h) × e^(−r_crec × Δ)`; si no: `h_nueva = h_obj + (h − h_obj) × e^(−r_agost × Δ)`, `seca ← seca + (h − h_nueva) × biomasa_herb_kg_m2`, `h ← h_nueva`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h | float | 0–1 | — | calculado | Cobertura verde de la celda |
| seca | float | ≥ 0 | kg/m² | calculado | Biomasa seca en pie (agostada) |
| libre | int | 0 o 1 | — | calculado | 1 si la celda es libre para germinar (regla 18) |
| f_H_herb, f_suelo_herb | float | 0–1 | — | calculado | F2 y F3 con los parámetros de `herbacea_espontanea` y la H_ef de la celda (F1 con la H de la propia celda y su τ) |
| `c_tablero` | float | 0–1 | — | calculado | `sombra_pasarela` si la celda está bajo el tablero de una pasarela terminada (construida, cortada o desmantelándose; `logistica/caminos`, regla 9); 0 en las demás. La celda entera, sin fracción ni efecto de la altura (pregunta 33) |
| `sombra_pasarela` | float | 0–1 | — | data/ (global) | Luz que quita el tablero de una pasarela; valor sin fijar (pregunta 33) |
| `tolerancia_sombra_herb` | float | 0–1 | — | data/ | La `tolerancia_sombra` de la herbácea |
| `f_suelo_min_herb` | float | 0–0,3 | — | data/ (global) | Mínimo de f_suelo_herb: una celda sin suelo o con salud 0 deja la herbácea frenada, no anulada (decisión del usuario, 2026-11-27, pregunta 27) |
| r_crec = `crecimiento_herb_dia`, r_agost = `agostamiento_herb_dia` | float | 0,001–0,5 | 1/día natural | data/ | Velocidad de reverdecer y de agostarse |
| `biomasa_herb_kg_m2` | float | 0–2 | kg/m² | data/ | Biomasa de una cobertura verde plena |

**Rango de salida:** h de 0 a 1 (es una media entre h y h_obj, los dos en [0, 1]); la biomasa seca nunca es negativa y se pudre por F10.
**Con poca fertilidad** (viabilidad continua): una celda de grava (F = 2,5; fertilidad 0–20: f_suelo = 0,125) con H_ef = 30 y sin copas tiene h_obj = mín(1, 0,125, 1) = 0,125: una herbácea rala. Una celda excavada hasta un fondo sin suelo (F = 0) con `f_suelo_min_herb` 0,05 tiene h_obj = 0,05: frenada, no anulada.
**Bajo una pasarela** (pregunta 33): sin copas, `sombra_herb = sombra_pasarela`; con la tolerancia de la herbácea (0,5) el factor de luz nunca baja de 0,5, así que la hierba crece siempre y menos cuanto más sombra. Solo cambia el objetivo h_obj, no la velocidad; y como manda el factor más limitante, en un suelo o una humedad ya peores que la luz no se nota. La sombra del tablero no suma cobertura (F7) ni cambia a las plantas individuales (F3).
**Ejemplo:** tras una tormenta de primavera, una celda de limo pasa a H_ef = 30 (f_H = 1) con F = 25 (fertilidad 0–20: f_suelo = 1) y sin copas: h_obj = 1. Con `crecimiento_herb_dia` 0,05 y h = 0: tras un día de juego, h = 1 − e^(−0,304) = 0,26; tras cinco, 0,78. En verano H_ef baja a 12: f_H = 1 − 3/5 = 0,4; con h = 0,78 y `agostamiento_herb_dia` 0,03, h = 0,4 + 0,38 × e^(−0,183) = 0,716; la biomasa seca sube 0,064 × 0,3 = 0,019 kg/m².

### F9. Agua que piden las plantas

La fórmula T_plantas se define como:

`T_plantas = ET0[e] × (kc_leñ × c_leñ + kc_herb × h × (1 − c_leñ)) + T_cultivos`, con `kc_leñ = Σ_j (kc_j × densidad_copa_j) / Σ_j densidad_copa_j` sobre las copas que cubren la celda (0 si no hay ninguna)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| ET0[e] | float | 0–10 | mm/día natural | mundo/clima | ET0 de la estación |
| kc_j = `kc` | float | 0–1,5 | — | data/ | Coeficiente de la especie (método de FAO-56, Allen et al., 1998; valores propuestos sin tabla citada) |
| kc_herb | float | 0–1,5 | — | data/ | `kc` de la herbácea |
| c_leñ, h | float | 0–1 | — | calculado | F7, F8 |
| T_cultivos | float | ≥ 0 | mm/día natural | agricultura/cultivos | Lo que piden sus campos anuales, leído **del cierre de ayer** (0 si no hay cultivo); el consumo de los perennes es el de su especie, sin sumarlo aquí otra vez (propuesta 1) |

**Rango de salida:** 0 a ET0 × 1,5 + T_cultivos. Es una demanda: hidrología la recorta con su tope de F3 (`f_transpiracion_max` × el ahorro de la sombra), así que el pilar 1 lo garantiza hidrología, no esta fórmula. Con los valores de hidrología, el tope casi siempre manda (Preguntas abiertas, 10).
**Ejemplo:** verano (ET0 = 7), celda bajo copas de chopo (kc 0,9, c_leñ 0,6) con h = 0,2 (kc 0,6): 7 × (0,54 + 0,6 × 0,2 × 0,4) = 4,12 mm por día natural.

### F10. Descomposición y aporte de materia orgánica

Las fórmulas se definen como:

`X ← X × e^(−k_X × Δ)`, `k_X = ln(10) / (anios_descomposicion_X × 365)`, para X = madera, leña y residuo de cada planta muerta o tocón, y para la biomasa seca de la herbácea
`aporte_mo = Σ (X_antes − X_después) × masa_por_unidad_kg[X] + (seca_antes − seca_después) × área_celda + Σ_j hojarasca_kg_m2_anio_j × f_fij_j × área_copa_j_en_la_celda × Δ / 365`, con `área_copa_j_en_la_celda = π × r_copa_j² × frac_j × área_celda / (π × r_copa_j²)`, es decir, el área de la intersección del disco de copa con la celda (F7), con `f_fij_j = factor_aporte_fijadora` si la especie de j es `fijadora` y 1 si no

`aporte_publicado = aporte_mo` (kg por celda y paso, **el total del paso**: la unidad del contrato con suelo, S2; ya no se divide por Δ, decisión del usuario, 2026-11-27, pregunta 25)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| X | float | ≥ 0 | m³ (kg/m² la seca) | calculado | Lo que le queda a la planta muerta o a la celda |
| `anios_descomposicion_madera`, `_lena`, `_residuo`, `_herb` | float | 0,1–100 | años naturales | data/ | Años hasta que queda el 10 % |
| masa_por_unidad_kg[X] | float | > 0 | kg/m³ | produccion/recursos-y-materiales | 600, 600 y 800 propuestos |
| `hojarasca_kg_m2_anio` | float | 0–2 | kg/m² y año | data/ | Hojas y ramillas que suelta una copa viva, por m² de copa |
| área_copa_j_en_la_celda | float | ≥ 0 | m² | calculado | Área de la intersección del disco de la copa de j con la celda (F7: `frac_j` × área de la celda); la suma sobre las celdas es el área de la copa |
| `factor_aporte_fijadora` | float | 1–10 | — | data/ (global) | Cuánto más aporta la hojarasca de una fijadora de nitrógeno (la retama): así actúan las fijadoras sobre el suelo, que no guarda nitrógeno (suelo, pregunta 2). Rango ampliado de 1–5 a 1–10 y valor inicial 3 (decisión del usuario, 2026-11-27, pregunta 23) |
| aporte_mo | float | ≥ 0 | kg | calculado | Materia orgánica que recibe el suelo de la celda en el paso (la de una planta muerta, en la celda de su tronco) |
| aporte_publicado | float | ≥ 0 | kg por celda y paso | calculado | `aporte_mo`, el total del paso. Lo que lee suelo, con un día de retraso, sin multiplicarlo por días: la masa se conserva aunque el Δ de vegetación y el de suelo sean distintos |

**Rango de salida:** aporte ≥ 0; en la práctica, de 0 a unos 10 kg por celda y paso (el rango de suelo, −2–10; la herbácea entera de una celda terraformada puede pasar de 10, evento puntual). Conservación (pilar 3): lo que pierde una planta muerta o la herbácea seca es exactamente lo que recibe el suelo; cuando la planta desaparece, lo que le queda va entero al aporte de ese paso. La hojarasca de las plantas vivas sale de su crecimiento (fotosíntesis), no de sus existencias de madera, leña y residuo, y sigue al área de la copa (que crece con √S: una planta pequeña por un sitio pobre aporta poco). Simplificación declarada: la raíz no se cuenta. Suelo no aplica el aporte en un sitio sin suelo o con agua visible (su regla 7): esa parte del flujo no llega al suelo. **El aporte total de la hojarasca de una planta viva es su área de copa × `hojarasca_kg_m2_anio` × Δ / 365**, repartido entre las celdas por la **intersección** del disco de la copa con cada celda (suma exacta del área de la copa; si no cubre ninguna celda entera, la celda del tronco).
**Ejemplos:** un chopo muerto con 0,4 m³ de madera y `anios_descomposicion_madera` 15: k = 4,21 × 10⁻⁴; en un día de juego (Δ = 6,0875) pierde 0,4 × (1 − e^(−0,00256)) = 0,00102 m³, 0,61 kg: `aporte_publicado` = 0,61 kg por celda y paso (no 0,10 por día). Un chopo adulto vivo (copa de 50,3 m², 0,4 kg/m² y año) suelta 20,1 kg al año, 0,335 kg por paso, repartidos por su copa (0,11 kg por paso en una celda de 16 m² completamente bajo la copa). **El chopo pobre de la grava** (S = 0,15, copa 7,54 m²) suelta 7,54 × 0,4 = 3,0 kg al año, 0,05 kg por paso: 6,7 veces menos que el adulto. Una retama adulta (copa de 3,14 m², hojarasca 0,1, `factor_aporte_fijadora` 3): 3,14 × 0,1 × 3 = 0,94 kg al año, el triple que una no fijadora igual.

### F11. Lo que da una planta al talarla o retirarla

La fórmula se define como:

`g = máx(0, mín(S, s_madurez) − s_base) / s_madurez`; `X_entregado = X_adulta[especie] × g` si está viva; `X_entregado = X` (lo que le queda) si está muerta en pie o es un tocón. Al talar una rebrotadora viva: `S ← mín(S, s_rebrote)`, `s_base ← S` (el nuevo), `σ ← σ − dano_tala` (regla 14), y la cepa entra en recuperación de tala (F5: `recuperacion_vigor_tala_dia` hasta que σ vuelve a 1)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| X_adulta = `madera_m3`, `lena_m3`, `residuo_m3` | float | ≥ 0 | m³ | data/ | Cantidades de una planta adulta; cualquiera puede ser 0, nunca las tres (recursos, reglas 2 y 10) |
| S, `s_madurez` | float | 0–1 | — | calculado · data/ | F6 |
| `s_base` | float | 0–`s_rebrote` | — | calculado | Tamaño con el que quedó la planta tras su última tala (0 si nunca se taló): lo que ya se pagó. Va en el estado de la planta y en el guardado |
| `dano_tala` | float | 0–1 | σ | data/ (global) | Vigor que pierde una cepa por cada tala (decisión del usuario, 2026-11-27, pregunta 24) |
| X | float | ≥ 0 | m³ | calculado | Al morir, X = X_adulta × g (lo que tenía por encima de `s_base`); después, F10 |

**Rango de salida:** 0 a X_adulta. Una adulta que nunca se taló (S ≥ `s_madurez`, `s_base` 0) da la cantidad entera de la lista, que es la que usan V16 y V21 de la generación (regla 27). Talar y retirar dan lo mismo (recursos, regla 10). **Solo se paga lo crecido desde el último rebrote:** talar cada año no da más que esperar (se paga el crecimiento, no el tamaño), y una planta pequeña o pobre (S bajo por un sitio con v baja, F6) da poco.
**Ejemplos:** un chopo joven con S = 0,45 que nunca se taló da 0,4 × 0,5 = 0,2 m³ de madera, 0,1 de leña y 0,075 de residuo; queda con S = 0,15 y `s_base` = 0,15, σ − 0,5. Si crece hasta S = 0,45 otra vez y se tala, da 0,4 × (0,45 − 0,15) / 0,9 = 0,133 m³ de madera, no 0,2. **El chopo pobre de la grava** (S = 0,147 a los 12 años, v = 0,25) da 0,4 × 0,147 / 0,9 = 0,065 m³ de madera, 0,033 de leña y 0,024 de residuo: 6 veces menos que un adulto. **Rendimiento del monte bajo con la recuperación lenta (pregunta 30b).** Chopo en un sitio perfecto (v = 1), `factor_rebrote` 2, r = 5,21 × 10⁻⁴ por día natural, cepa con σ = 1 recién talada (S = 0,15, σ = 0,5), `recuperacion_vigor_tala_dia` 0,001 (σ sube 0,365 al año y vuelve a 1 a los 500 días). El crecimiento de F6 usa σ, así que una cepa débil crece menos: S = 1 − 0,85 × e^(−r × f × v × ∫σ dt), con ∫σ dt la integral del vigor en el intervalo. Madera por tala = 0,4 × (S − 0,15) / 0,9 m³.
- **Cada año:** año 1 (σ de 0,5 a 0,865; ∫σ = 249): S = 0,344, 0,086 m³; tras la tala, σ = 0,365. Año 2 (∫σ = 200): S = 0,310, 0,071 m³; σ = 0,23. Año 3 (∫σ = 150): S = 0,273, 0,055 m³; σ = 0,095. Año 4 (∫σ = 101): S = 0,235, 0,038 m³; σ al talar = 0,46 − 0,5 < 0: **la cepa se agota en la tala del año 4 (la quinta contando la primera)** (queda muerta en pie). Total: unos 0,25 m³ en 4 años (0,06 m³ al año) y nada después; en 12 años, 0,25 m³ frente a los 0,4 de esperar.
- **Turnos de varios años (σ vuelve a 1 antes de cada tala, así que no se agota nunca):** 2 años (∫σ = 605): S = 0,548, 0,177 m³ por turno, **0,088 m³ al año**; 3 años (∫σ = 970): S = 0,691, 0,240 m³, **0,080 al año**; 4 años (∫σ = 1.335): S = 0,789, 0,284 m³, **0,071 al año**; 5 años (∫σ = 1.700): S = 0,855, 0,314 m³, **0,063 al año**.
- **Esperar a la adulta** (12 años): 0,4 m³ una vez, unos **0,033 m³ al año**.
Así, un turno de 2 a 5 años rinde de 1,9 a 2,7 veces más por año que esperar a la adulta y es sostenible, y talar cada año rinde menos que esos turnos y acaba con la cepa: el monte bajo real. (Antes de esta decisión, con `recuperacion_vigor_dia` la cepa se curaba en unos 4 días de juego y el monte bajo anual rendía unas 3,6 veces lo de esperar.) Un chopo muerto hace 5 años de calendario (unos 1.826 días naturales, cualquiera que sea `dias_por_estacion`) con 0,4 m³ al morir conserva 0,4 × e^(−4,21 × 10⁻⁴ × 1.826) = 0,186 m³ de madera: aún es muerta en pie (46 % > `fraccion_tocon`).

### F13. Fruta madura de una planta (E-B1, 2026-11-30)

`C_p = comida_kg_adulta[e] × g_f × σ` con `g_f = mín(S, s_madurez) / s_madurez` si S ≥ `s_fructifica_min` y la planta está viva, y `g_f = 0` si no.
`maduro(d) = C_p × mín(1, k / dias_maduracion)` con `k = d − dia_inicio_fruto + 1` (días de juego) si `1 ≤ k ≤ dias_ventana`, y 0 fuera de la ventana.
`disponible(d) = máx(0, maduro(d) − cosechado_p)`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `comida_kg_adulta[e]` | float | ≥ 0 | kg por temporada (natural) | data/ | Fruta de una adulta plena; 0 = sin fruta. Nopal: 6 |
| S, `s_madurez`, σ | float | 0–1 | — | calculado · data/ | F6 y F5 |
| `s_fructifica_min` | float | 0–`s_madurez` | — | data/ | Tamaño mínimo para dar fruta (nopal: 0,5) |
| `estacion_fruto`, `dia_inicio_fruto`, `dias_ventana`, `dias_maduracion` | estación; int | ≥ 1; `dias_maduracion` ≤ `dias_ventana`; `dia_inicio_fruto` + `dias_ventana` − 1 ≤ `dias_por_estacion` | días de juego (`dia_inicio_fruto` es el día dentro de `estacion_fruto`; d en F13 también) | data/ | Nopal: verano, 1, 15 y 8 (con 15 días por estación, los días 16 a 30 del año; la cuenta de recolección F4) |
| `cosechado_p` | float | 0–`C_p` | kg | calculado (estado de la planta) | Lo ya cosechado esta temporada |

**Rango de salida:** 0 a `comida_kg_adulta`. **Ejemplo:** nopal adulto (S ≥ 0,9, σ = 1): el día 1 de la ventana, 0,75 kg maduros; el 4, 3 kg; del 8 al 15, 6 kg. Un nopal joven con S = 0,45 (< `s_fructifica_min`) no da nada; con `s_fructifica_min` = 0,4 y S = 0,45, g_f = 0,5 y da 3 kg. La aritmética es exacta (recursos, regla 3).

### F12. Dispersión

La fórmula se define como:

`n = ⌊propagulos_por_anio × σ⌋`; para cada propágulo i: `d = radio_dispersion_m × √u₁`, `θ = 2π × u₂`, destino = posición + d × (cos θ, sen θ); germina si la celda de destino cumple la regla 16 y `u₃ < prob_establecimiento × v`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `propagulos_por_anio` | int | 0–200 | — | data/ | Propágulos efectivos de una adulta al año (no semillas brutas) |
| `radio_dispersion_m` | float | 0–500 | m | data/ | Alcance |
| `prob_establecimiento` | float | 0–1 | — | data/ | Probabilidad de germinar en un sitio perfecto |
| `v_germinacion` | float | 0–0,9 | — | data/ (global) | Viabilidad mínima para germinar |
| v | float | 0–1 | — | calculado | F3 de la especie en la celda de destino, con H_ef = H de esa celda |
| u₁, u₂, u₃ | float | [0, 1) | — | tirada por clave de vegetación | Sorteos (regla 26) |

**Rango de salida:** de 0 a `propagulos_por_anio` plantas nuevas por adulta y año. Un destino fuera del mapa se pierde. Los propágulos de una misma especie del mismo paso se resuelven en orden, y cada germinación cuenta para la distancia mínima de los siguientes. Los sorteos u₁ a u₃ se hacen siempre, germine o no, para que el resultado de un propágulo no desplace los siguientes.
**Ejemplo:** un taray adulto con σ = 1, 15 propágulos, radio 30 m y probabilidad 0,03, junto a una acequia donde v = 0,8 en la mitad de su círculo: unas 15 × 0,5 × 0,024 ≈ 0,18 plantas nuevas al año; un soto de 20 tarays da unas 3,6 al año.

## Casos límite

- **Si una planta queda en una celda que pasa a muro, pared de roca o roca:** no puede pasar con plantas vivas, porque terraformación las retira de la huella antes de cambiar la celda (su regla 13). Si un dato inconsistente lo permitiera, la planta tendría adm_sustrato = 0 y la cobertura publicada en esa celda sería 0 igualmente (regla 19).
- **Si la copa de una planta pasa sobre una celda de muro o de roca:** la cobertura publicada allí es 0 (regla 19). La sombra sobre otras plantas sí cuenta.
- **Si una celda con plantas tiene agua visible:** vegetación publica su cobertura tal cual y la ponen a 0 clima e hidrología (regla 19). Las plantas sufren anegamiento si su especie no lo tolera (F5). No germina nada salvo el junco (regla 18).
- **Si hidrología da H = 0 en toda la raíz:** f_H = 0 en las especies con h_min ≥ margen (chopo, sauce, junco, herbácea), que pierden vigor (F5) y mueren si la sequía dura; las xerófilas y el taray conservan f_H > 0 (retama y romero 0,25; tomillo 0,33; nopal y taray 0,5) y viven poco desarrolladas.
- **Si `tau_humedad_dias` es muy alto:** la planta casi no nota los cambios de agua; con 365 tarda más de un año en enterarse de una sequía. El rango seguro lo limita.
- **Si dos plantas tienen la misma altura:** ninguna da sombra a la otra (F3). Si dos copas cubren la misma celda, la cobertura es la unión (F7).
- **Si una plántula es más pequeña que una celda:** su copa puede no cubrir el centro de ninguna celda y no aporta cobertura hasta que crece (F7; → ADR). Su hojarasca va a la celda de su tronco (F10).
- **Si se tala una planta rebrotadora con poco vigor en un sitio malo:** pierde `dano_tala` de σ; si no le llega, la cepa se agota y queda muerta en pie con lo poco que tenía (regla 14, F11); si le llega, rebrota y, si v sigue baja, pierde vigor y muere. Talar en un verano seco puede matar el soto. Es física, sin aviso.
- **Si una planta vive en el margen de su rango** (v entre `v_estres` y `v_pleno`): vive, se recupera y crece más despacio hasta un tamaño menor, S_pot = v / `v_pleno` (reglas 9 y 10, F6). Con v > `v_pleno` × `s_madurez` llega a adulta; con menos, se queda joven o plántula toda su vida y no dispersa. No muere por ello.
- **Si el sitio mejora o empeora después de crecer:** si mejora, S_pot sube y la planta sigue creciendo hacia él; si empeora y S supera S_pot, S no baja (regla 10); solo se detiene el crecimiento, y si v cae por debajo de `v_estres`, pierde vigor y muere (regla 9).
- **Si una planta generada en un sitio pobre arranca con más tamaño del que su sitio permite** (decidido, pregunta 29a): conserva el tamaño de su edad y no encoge; su cobertura, su madera y su hojarasca son las de ese tamaño. Lo que crece después sí sigue a v.
- **Si se tala una planta cuyo S ≤ `s_base`:** no entrega nada (g = 0, F11), y baja σ en `dano_tala` igualmente: talar dos veces seguidas la misma cepa solo la debilita.
- **Si se tala una muerta en pie:** da lo que le queda (F11) y pasa a tocón. Un tocón no se tala; sí se retira, y da lo que le quede.
- **Si se retira una planta cuyas tres cantidades ya son 0** (un tocón agotado): se retira y no entrega nada. «Nunca las tres a 0» de recursos (regla 2) es una regla de la lista de especies, no de cada planta (confirmado por el usuario el 2026-11-27, pregunta 16: se retira sin entregar nada).
- **Si un comando de talar o retirar llega para una planta que ya no existe** (otro comando del mismo paso la quitó antes en el orden total): se ignora y no entrega nada. El primero en el orden total se la lleva.
- **Si un comando de talar llega para un árbol con la etiqueta `difunto`:** se rechaza y no entrega nada ni daña la planta (regla 21).
- **Si un comando de plantar cae en una celda no libre o a menos de `distancia_min_m` de otra planta:** se rechaza y no crea nada (regla 17). Quien lo envió decide qué hacer.
- **Si un propágulo cae fuera del mapa, en una celda ocupada o con agua:** se pierde (F12).
- **Si dos especies dispersan en el mismo paso:** se resuelven por orden de ID de especie, y dentro de cada una por identificador de planta; las germinaciones anteriores cuentan para la distancia mínima de las siguientes (regla 26). El resultado no depende del orden de carga.
- **Si la partida empieza en primavera, día 1:** la dispersión de las especies de primavera no ocurre ese año, porque el cambio a primavera no se anuncia. Empieza el año 2 (decisión del usuario, 2026-11-27, pregunta 17).
- **Si una especie tiene `propagulos_por_anio` = 0 y no rebrota:** sus plantas solo envejecen y mueren. Es válido (una especie relicta).
- **Si una planta llega a su edad máxima el mismo paso en que se tala:** el comando se aplica en la fase 1, antes del paso diario; se tala viva y, si rebrota, la edad máxima la mata en la fase 3 de ese mismo paso.
- **Si la generación coloca una especie de arranque con una edad que da S < `s_madurez`:** no puede pasar; la validación de datos exige que su rango de edades de colocación empiece en la adulta (regla 27). Así V16 y V21 de la generación siguen valiendo con la cantidad de la lista.
- **Si las plantas iniciales de ribera mueren en el primer verano:** es un fallo de calibración de la condición de colocación (regla 8), no de la semilla. Lo detecta el soak (pruebas) y se corrige con los datos.
- **Si se terraforma una celda con herbácea:** su herbácea y su biomasa seca van enteras al aporte de materia orgánica de la celda y la celda empieza de 0 (regla 21).
- **Si se juntan muchas adultas en poco sitio:** la distancia mínima limita cuántas plantas caben y la sombra frena a las de debajo. No hay tope global de plantas: el rendimiento es de arquitectura (→ ADR).
- **Estrategia degenerada: talar a matarrasa cada año para tener leña:** cada tala devuelve el rebrote a `mín(S, s_rebrote)`, resta `dano_tala` de σ y solo paga lo crecido desde la anterior (F11); la leña por año tiene un máximo que depende del sitio (v: una cepa en la grava crece mucho menos, F6) y talar en un sitio malo agota la cepa. Con la recuperación lenta del vigor (`recuperacion_vigor_tala_dia`, pregunta 30b) talar cada año agota la cepa a la quinta tala (la del año 4 tras la primera; unos 0,25 m³ de madera en total) y rinde menos que un turno de 2 a 5 años (0,063–0,088 m³ al año frente a 0,033 de esperar a la adulta; F11, ejemplo): la ventaja del monte bajo está en el turno de varios años, como en la realidad.
- **Si un mod añade una especie:** sus plantas solo aparecen si la generación la coloca, si se planta o si llega por dispersión. La misma semilla con otro catálogo da otro valle, y el guardado registra el mod.
- **Si la partida está en pausa o cambia de velocidad:** vegetación solo cambia en el paso diario de la fase 3 y por comandos; la velocidad no cambia el resultado.
- **Si se guarda y se carga:** el estado de cada planta (también su edad máxima sorteada, su H_ef y si está rebrotando), y la herbácea van en el guardado (las tiradas por clave no tienen estado que guardar: se recalculan de la semilla); la vegetación sigue igual que sin guardar (→ ADR).

- **Si una celda está bajo el tablero de una pasarela:** su herbácea sigue (la celda es libre si no lo impide otra cosa de la regla 18) y tiende a un objetivo menor por la luz (F8). Al terminar la pasarela, lo que sobra se agosta como en cualquier bajada; al desmantelarla, desaparece el tablero y la hierba sube a su objetivo sin esa sombra. En los extremos manda la regla 18 con el camino que haya.

## Dependencias

**Vegetación depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| partida/tiempo (aprobado) | Fuerte | Contador de días naturales, `factor_calendario`, cambio de estación, fase 3 (reglas 4 y 12) | — |
| agua/hidrologia (aprobado) | Fuerte | H y estado (Con agua, Inundado) por celda, cerrados en la fase 3 | — |
| mundo/clima (aprobado) | Fuerte | Foto del microclima (mínima y máxima locales de la celda de microclima del sitio, 8 m; ADR-0023); ET0 de la estación | — |
| mundo/generacion-del-mapa (aprobado) | Fuerte | Plantas iniciales; sustrato de la capa; mapa estático del agua (cauce y charca, F4) | — |
| mundo/suelo (borrador) | Fuerte | Salud del suelo 0–100 por celda como fertilidad (F3); `MO` y `pH` en bruto | Contrato entre dos borradores (requisitos S1–S6, abajo; regla 15 de suelo) hasta que los dos se aprueben. Sin suelo, el valor de F sería fijo por sustrato en `data/` (ya no hace falta `fertilidad_provisional`) |
| mundo/terraformacion (aprobado) | Débil | Comando retirar; aviso de zona modificada; sustrato de la capa; muros y paredes; acopios y obras en curso (regla 18) | — |
| produccion/recursos-y-materiales (aprobado) | Débil | IDs `madera`, `lena`, `residuos_vegetales`; `masa_por_unidad_kg` (F10); celdas con montón (regla 18) | — |
| agricultura/cultivos | Débil | Cobertura y consumo de sus campos por celda (F7, F9) | Provisional: 0 |
| logistica/caminos (aprobado), construccion/edificios | Débil | Celdas con camino construido o edificio (regla 18); celdas bajo el tablero de una pasarela (F8) | Edificios: ninguna celda ocupada. Pasarelas (épica aplazada): ninguna celda bajo tablero |
| produccion/recoleccion, colonos/ciclo-de-vida, ecologia/reforestacion | Débil (le envían comandos) | Talar, plantar | Sin comandos: para validar, se envían desde SimCli |

**Dependen de vegetación:** mundo/generacion-del-mapa (condición de colocación y cantidades por planta), agua/hidrologia (cobertura, T_plantas, coeficientes), mundo/clima (cobertura), mundo/suelo (aporte de materia orgánica en kg por celda y paso, con las fijadoras incluidas), mundo/terraformacion (lo que da cada planta retirada), produccion/recursos-y-materiales (cantidades por planta), produccion/recoleccion (talar), colonos/ciclo-de-vida (viabilidad y plantar), agricultura/cultivos (sombra y competencia, más adelante), agricultura/ganaderia, ecologia/reforestacion, ecologia/estado-ecologico, ecologia/fauna, interfaz/herramientas-de-trazado e interfaz/capas-de-informacion. Generación, hidrología, clima, terraformación y recursos ya nombran a vegetación; los demás tendrán que hacerlo cuando tengan especificación.

**Contrato con `mundo/suelo`** (los requisitos S1 a S6, ya alineados con la regla 15 de suelo; vigente entre los dos borradores y decidido por el usuario el 2026-11-27):
- S1. Suelo publica por celda la **salud del suelo** (0–100), que vegetación lee como su fertilidad (F3), con el significado del borrador (B: ecology, «Salud del Suelo»). Suelo la deriva de `MO` y `pH` (su F2); vegetación no lee otra cosa en el MVP.
- S2. Vegetación publica el **aporte de materia orgánica** por celda, en **kg por celda y paso, el total** (F10, `aporte_publicado` = `aporte_mo`, sin dividir por Δ; preguntas 6b y 25). Suelo lo lee con un día de retraso y lo convierte a su `mo_pct` (su F3) con la masa de los estratos con suelo de la capa activa, sin multiplicarlo por días: la masa se conserva aunque el Δ de vegetación y el de suelo sean distintos.
- S2b. Los coeficientes que dependen de los dos lados (`k_mineralizacion` y `k_desnudo` de suelo; `hojarasca_kg_m2_anio`, `anios_descomposicion_*` y `factor_aporte_fijadora` de vegetación) se calibran juntos con el criterio conjunto de soak CA-60 (pregunta 23; suelo CA-11d).
- S3. **No hay lectura de presencia de fijadoras.** Las fijadoras (la retama en el MVP) actúan con `factor_aporte_fijadora` en el aporte de su hojarasca (F10); suelo no guarda nitrógeno (su pregunta 2). El «+3 de salud por estación» del borrador (B: ecology, «Fijadoras») se calibra con ese factor.
- S4. La materia orgánica de la herbácea de una celda terraformada (regla 21) la recibe suelo como aporte en esa celda, en ese paso.
- S5. Orden en la fase 3: hidrología → suelo → vegetación → cultivos (regla 24). Vegetación lee la salud de hoy; suelo lee el aporte y la cobertura de ayer.
- S6. Suelo modela pH pero no salinidad. En el MVP vegetación no usa tolerancias de pH ni de sal por especie (el pH actúa en la salud). Tolerancia por especie al pH y a la sal: aplazada a `agricultura/cultivos` o `ecologia/estado-ecologico` (pregunta 21, resuelta).

## Parámetros (van a data/)

La validación al arrancar comprueba el rango de cada parámetro y estas restricciones: `s_plantula` < `s_joven` < `s_madurez` < 1 y `s_plantula` ≤ `s_rebrote` < `s_madurez`; en cada especie, `h_min_pct` < `h_max_pct`, `fertilidad_min` < `fertilidad_opt`, `distancia_agua_min_m` ≤ `distancia_agua_max_m`, `margen_humedad_pct` > 0, `tau_humedad_dias` ≥ 1, y al menos una de `madera_m3`, `lena_m3` y `residuo_m3` > 0 (recursos, regla 2); `v_estres` > 0 y `v_germinacion` ≥ `v_estres` (no germina nada donde moriría); `v_pleno` > 0 (divide) y `v_pleno` × `s_madurez` ≤ 1; `dano_tala` en 0–1; `f_suelo_min_herb` en 0–0,3; para cada especie colocable, en cada uno de sus `sustratos`, f_suelo con la salud inicial del sustrato ≥ `v_germinacion` (F4); en las especies con f_H = 0 con H_ef = 0 y `alcance_raiz_m` ≥ 5, `distancia_agua_max_m` ≤ `alcance_raiz_m` × 0,85 (regla 8); `sustratos` solo con sustratos del catálogo y ninguno de tipo roca; la edad mínima de colocación de cada especie de arranque da S ≥ `s_madurez` (F6 inversa; regla 27); `estacion_dispersion` es una de las cuatro estaciones. Un valor fuera de rango se rechaza con un mensaje que nombra el parámetro y la especie; no se recorta.

**Globales**

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `s_plantula` | 0,02 | 0,005–0,1 | Las plántulas nacen casi jóvenes | Plántulas invisibles mucho tiempo | F6, reglas 16 y 17 |
| `s_joven` | 0,3 | 0,1–0,6 | — | — | Etapas (vista) |
| `s_madurez` | 0,9 | 0,6–0,99 | Las adultas tardan en dispersar y en dar su madera entera | Adultas pequeñas | F6, F11, F12 |
| `s_rebrote` | 0,15 | `s_plantula`–0,5 | La tala casi no se nota | El rebrote parece una siembra | Regla 14 |
| `factor_rebrote` | 2 | 1–5 | La leña se regenera sola enseguida | El rebrote no compensa la tala (D35) | F6 |
| `v_estres` | 0,15 (antes 0,2) | 0,05–0,5 | Las plantas sufren con condiciones aceptables; el margen del rango no es habitable | Solo sufren en sitios imposibles | F5; viabilidad continua (pregunta 22) |
| `v_pleno` | 0,8 | 0,3–1 | Casi ningún sitio deja llegar a la adulta plena (con 1, solo v = 1) | Los sitios pobres dan árboles grandes: el margen no se nota | F6 (S_pot = v / `v_pleno`); adulta si v > `v_pleno` × `s_madurez` |
| `dano_tala` | 0,5 | 0–1 | Una tala mata la cepa | Talar no cuesta vigor: sin agotamiento | Regla 14, F11; `recuperacion_vigor_dia` |
| `f_suelo_min_herb` | 0,05 | 0–0,3 | La herbácea crece en un suelo que no existe | Una celda excavada queda desnuda para siempre | F8 (pregunta 27) |
| `sombra_pasarela` | `[PREGUNTA]` sin fijar (pregunta 33) | 0–1 | La hierba bajo el tablero se queda como bajo la sombra total | La pasarela no se nota en la hierba (con 0) | F8; `logistica/caminos`, regla 9 |
| `recuperacion_vigor_dia` | 0,02 | 0,001–0,2 | Una lluvia cura cualquier daño | Una mala racha deja secuelas eternas | F5 |
| `recuperacion_vigor_tala_dia` | 0,001 | 0,0003–0,02 | Talar cada año no agota la cepa (monte bajo anual sin coste) | La cepa no se recupera entre turnos de varios años | F5, F11; regla 14 (pregunta 30b). Provisional |
| `dano_estres_dia` | 0,01 | 0,001–0,2 | Un verano mata cualquier cosa | Nada muere de sed (lore 12.3) | F5 |
| `dano_helada` | 0,2 | 0–1 | Una helada mata | Las heladas no importan (D24) | F5; clima |
| `dano_calor` | 0,1 | 0–1 | Ídem con el calor | Ídem | F5; clima |
| `v_germinacion` | 0,2 (antes 0,3) | 0–0,9 | Casi nada germina | Germina donde apenas puede vivir | F12; F4 (colocación con la salud inicial) |
| `variacion_edad_max_frac` | 0,2 | 0–0,5 | Árboles que viven casi el doble | Los sotos mueren todos a la vez | Regla 12 |
| `anios_descomposicion_madera` / `_lena` / `_residuo` / `_herb` (hasta el 10 %) | 15 / 6 / 2 / 1 | 0,1–100 | Los muertos no se van nunca | La masa vuelve al suelo enseguida | F10; suelo |
| `fraccion_tocon` | 0,3 | 0,05–0,9 | Tocones con casi todo el tronco | Árboles muertos en pie casi sin nada | Regla 13 |
| `anios_tocon` | 5 | 0,5–30 | Tocones eternos | El sitio del difunto se pierde pronto (D36) | Regla 13 |
| `mejora_veg` (de hidrología; pasa aquí con su valor) | 0,5 | 0–1 | La vegetación es una solución mágica | Plantar no cambia el agua (pilar 1) | Hidrología F2 |
| `sombra_veg`, `sombra_orilla` (de hidrología; pasan aquí) | 0,4 | 0–0,8 | Anula la evaporación (D34) | Plantar en la orilla no ayuda | Hidrología F3, F4 |
| `factor_aporte_fijadora` | 3 (antes 2) | 1–10 (antes 1–5) | Las fijadoras enriquecen de golpe el suelo | Fijar nitrógeno no se nota (B: ecology, «Fijadoras») | F10; suelo (S3; CA-60 conjunto con `k_mineralizacion` de suelo) |

**Calibración conjunta con suelo (pregunta 23).** Con `k_mineralizacion` 0,00005 en suelo, la hojarasca de un soto (0,4 kg por m² y año bajo copa ≈ 0,0175 kg por día natural en una celda de 16 m²) supera a la mineralización y mantiene el suelo (equilibrio ≈ 3 % de materia orgánica con cobertura plena). Con el valor anterior (0,0004) la pérdida superaba al aporte y el soto empobrecía su propio suelo en décadas. Con la vegetación sola el erial tarda décadas en mejorar: los unos 10 años de erial a fértil solo valen con enmiendas (suelo, pregunta 17, resuelta el 2026-11-27 con el aporte realista; en el MVP la única enmienda es la ceniza).

`fertilidad_provisional` desaparece: la fertilidad es la salud del suelo (suelo, su regla 6). Con los valores propuestos de suelo, el erial arranca con salud 2,5 (grava), 7,5 (arena), 20 (limo) y 25 (arcilla).

**Comprobación de las plantas de arranque en grava y arena** (viabilidad continua, F3 con el mínimo de factores; `v_estres` 0,15; salud inicial de suelo 2,5 en grava y 7,5 en arena; luz plena). «Ribera» = raíz al agua (H_ef = 100); «erial» = H_ef = 10 y, en seco total, H_ef = 0:

| Especie (fertilidad 0–…) | Caso | f_H | f_suelo grava / arena | v grava / arena | S_pot grava / arena | ¿Vive? (v ≥ 0,15) |
|---|---|---|---|---|---|---|
| `chopo` (0–10) | ribera | 1 | 0,25 / 0,75 | 0,25 / 0,75 | 0,31 / 0,94 | Sí / Sí |
| `sauce` (0–10) | ribera | 1 | 0,25 / 0,75 | 0,25 / 0,75 | 0,31 / 0,94 | Sí / Sí |
| `taray` (0–5) | ribera | 1 | 0,50 / 1 | 0,50 / 1 | 0,63 / 1 | Sí / Sí |
| `junco` (0–15; no grava) | ribera | 1 | — / 0,50 | — / 0,50 | — / 0,63 | — / Sí |
| `retama` (0–5, margen 20) | erial H_ef 10 | 0,75 | 0,50 / 1 | 0,50 / 0,75 | 0,63 / 0,94 | Sí / Sí |
| `retama` | seco total H_ef 0 | 0,25 | 0,50 / 1 | 0,25 / 0,25 | 0,31 / 0,31 | Sí / Sí |
| `romero` (0–10, margen 20) | erial H_ef 10 | 0,75 | 0,25 / 0,75 | 0,25 / 0,75 | 0,31 / 0,94 | Sí / Sí |
| `romero` | seco total H_ef 0 | 0,25 | 0,25 / 0,75 | 0,25 / 0,25 | 0,31 / 0,31 | Sí / Sí |
| `tomillo` (0–5, margen 15) | erial H_ef 10 | 1 | 0,50 / 1 | 0,50 / 1 | 0,63 / 1 | Sí / Sí |
| `tomillo` | seco total H_ef 0 | 0,33 | 0,50 / 1 | 0,33 / 0,33 | 0,42 / 0,42 | Sí / Sí |
| `nopal` (0–8, margen 10) | erial H_ef 10 | 1 | 0,31 / 0,94 | 0,31 / 0,94 | 0,39 / 1 | Sí / Sí |
| `nopal` | seco total H_ef 0 | 0,5 | 0,31 / 0,94 | 0,31 / 0,50 | 0,39 / 0,63 | Sí / Sí |

**Todas las plantas de arranque viven en grava y arena** (la v mínima es 0,25, por encima de `v_estres` 0,15; con las condiciones antiguas, v = 0 en grava para chopo y sauce y 0,06–0,17 en las xerófilas). En la grava son plantas pequeñas (S_pot ≈ 0,31–0,63): esto es lo que la viabilidad continua pide («arrancar con poco desarrollo en vez de morir»). Las plantas de arranque nacen adultas por edad (regla 27) y no encogen (pregunta 29a, decidida); lo que se desarrolla poco son las nacidas después. El chopo solo vive en grava con la raíz al agua: lejos del agua (H_ef ≤ 20, f_H = 0) muere (CA-39). Los valores que dependen de H_ef real junto a la charca se comprueban con el soak (CA-36).

**Dispersión por la fruta y plaga del nopal (reglas 16 y 30; cifras de papel, todas supuestas, se ajustan al probarlas):** `fruit_kg_per_far_seed` 6; `far_dispersal_radius_m` 60; `far_establishment_probability` 0,1 (× v); `pest_radius_m` 20; `pest_min_hosts` 30; `pest_host_share` 0,8; `pest_annual_probability` 0,1 por nopalar; `pest_years_to_kill` 3; `pest_spread_m` 10. La fila `nopal` de cosecha conserva «verano, 3, 3, 0,2, 1,5».

`f_transpiracion_max` sigue siendo de hidrología (su garantía del pilar 1). `horas_retirar_planta` es de terraformación (regla 13) y no se duplica. `masa_por_unidad_kg` es de recursos.

**Esquema de especie** (campos de cada especie del catálogo; los rangos valen para todas)

| Campo | Unidad | Rango | Para qué |
|---|---|---|---|
| `id` | texto | ASCII, estable | D17 |
| `forma` | `individual` / `capa` | — | Regla 1 (la herbácea es `capa`) |
| `estrato` | herbácea / arbusto / árbol bajo / árbol | — | Vista; estado ecológico |
| `representacion` | `etapas` / `procedural` | — | R-02; vista (→ ADR) |
| `sustratos` | lista de IDs de sustrato | sin tipo roca | F3, F4 |
| `h_min_pct`, `h_max_pct`, `margen_humedad_pct` | % | 0–100; margen 1–50 | F2 |
| `tau_humedad_dias` | días naturales | 1–365 | F1 |
| `alcance_raiz_m` | m | 0–30 | F1 |
| `fertilidad_min`, `fertilidad_opt` | — | 0–100 | F3 |
| `tolerancia_sombra` | — | 0–1 | F3, F8 |
| `altura_adulta_m` | m | 0,05–40 | F3 |
| `r_copa_adulta_m`, `densidad_copa` | m; — | 0,1–15; 0–1 | F3, F7 |
| `caducifolia`, `cobertura_invierno_frac` | sí/no; — | 0–1 | F3, F7 |
| `kc` | — | 0–1,5 | F9 |
| `anios_hasta_adulta`, `edad_max_anios` | años naturales | 0,1–200; 1–2000 | F6, regla 12 |
| `rango_edad_colocacion_anios` | años naturales | 0–`edad_max_anios` | Generación, regla 27 |
| `t_helada_letal_c`, `t_calor_max_c` | °C | −40–10; 25–60 | F5 |
| `dano_anegamiento_dia` | 1/día natural | 0–0,2 | F5 |
| `germina_en_agua` | sí/no | — | Regla 18 |
| `rebrota`, `fijadora` | sí/no | — | Regla 14; requisito S3 |
| `estacion_dispersion`, `propagulos_por_anio`, `radio_dispersion_m`, `prob_establecimiento`, `distancia_min_m` | estación; —; m; —; m | —; 0–200; 0–500; 0–1; 0–20 | F12, reglas 16 y 17 |
| `distancia_agua_min_m`, `distancia_agua_max_m` | m | 0–5000 | F4 |
| `madera_m3`, `lena_m3`, `residuo_m3` | m³ por planta adulta | ≥ 0, no las tres 0 | F11; generación V16, V21 |
| `comida_kg_adulta` | kg de `prickly_pear_fruit` por planta adulta y temporada (natural) | ≥ 0 (0 = sin fruta; nopal: 6) | F13, regla 28; recolección F1 y F4 |
| `s_fructifica_min` | — | 0–`s_madurez` (nopal: 0,5) | F13 |
| `estacion_fruto`, `dia_inicio_fruto`, `dias_ventana`, `dias_maduracion` | estación; días de juego | ≥ 1; `dias_maduracion` ≤ `dias_ventana` (nopal: verano, 1, 15, 8) | F13 |
| `hojarasca_kg_m2_anio` | kg/m² y año | 0–2 | F10 |
| Solo la herbácea: `crecimiento_herb_dia`, `agostamiento_herb_dia`, `biomasa_herb_kg_m2` | 1/día natural; kg/m² | 0,001–0,5; 0–2 | F8 |

**Catálogo del MVP** (decisión del usuario, 2026-11-27, pregunta 3; los valores son propuestas, pregunta 14). **Recalculado con la viabilidad continua el 2026-11-27 (preguntas 20 y 22):** el primer recalibrado de la pregunta 20 (chopo y sauce 5–30, junco 5–25, romero 0–20) no bastaba: con él, el chopo y el sauce daban v = 0 en grava y ≤ 0,10 en arena, y la retama, el romero y el nopal en grava 0,06–0,17, por debajo de `v_estres`. Ahora la fertilidad mínima es 0 en todo el catálogo y la óptima es baja (chopo, sauce y romero 10; taray, retama y tomillo 5; nopal 8; junco 15); los márgenes de humedad se ensanchan (chopo y sauce 20; retama y romero 20; tomillo 15; taray 10) para que una humedad algo baja frene sin matar; y la banda de agua del chopo pasa de 0–15 a 0–12 m y la del sauce de 0–8 a 0–6 m, dentro del alcance de su raíz (regla 8). Las xerófilas mantienen v ≥ 0,25 incluso con H_ef = 0. Comprobación con cifras en «Comprobación de las plantas de arranque» (arriba). Los rangos de humedad marcados (B) salen de `ecology.md`; el resto es análisis propio, sin fuente, para calibrar en el soak y citar después.

Condiciones y crecimiento:

| Especie | Forma / estrato | Sustratos | H (%) y margen | τ (días) | Raíz (m) | Fertilidad mín–ópt | Tol. sombra | Años a adulta / edad máx. | Helada letal / calor máx. (°C) | Anegamiento (/día) |
|---|---|---|---|---|---|---|---|---|---|---|
| `chopo` | individual / árbol | grava, arena, limo, arcilla | 40–100 (B), 20 | 60 | 15 | 0–10 | 0,1 | 12 / 100 | −25 / 45 | 0,005 |
| `sauce` | individual / árbol bajo | grava, arena, limo, arcilla | 50–100 (B), 20 | 45 | 8 | 0–10 | 0,2 | 6 / 60 | −25 / 42 | 0 |
| `taray` | individual / arbusto | grava, arena, limo, arcilla | 5–100 (B: «< 30, tolera extrema sequedad», leído como tolerancia; decidido por el usuario, 2026-11-27, pregunta 13), 10 | 90 | 10 | 0–5 | 0,1 | 6 / 80 | −15 / 50 | 0,002 |
| `retama` | individual / arbusto | grava, arena, limo | 15–40 (B), 20 | 90 | 6 | 0–5 | 0,3 | 4 / 40 | −10 / 50 | 0,01 |
| `romero` | individual / arbusto | grava, arena, limo | 15–35 (B), 20 | 60 | 2 | 0–10 | 0,3 | 3 / 25 | −10 / 45 | 0,02 |
| `tomillo` | individual / arbusto | grava, arena, limo | 10–30 (B), 15 | 30 | 1 | 0–5 | 0,2 | 2 / 15 | −12 / 48 | 0,02 |
| `nopal` | individual / arbusto | grava, arena, limo | 5–50, 10 | 120 | 3 | 0–8 | 0,2 | 4 / 50 | −6 / 55 | 0,02 |
| `junco` | individual / herbácea | arena, limo, arcilla | 70–100 (B), 10 | 20 | 1 | 0–15 | 0,4 | 1 / 20 | −20 / 45 | 0 |
| `herbacea_espontanea` | capa / herbácea | grava, arena, limo, arcilla | 15–100 (B: «Suelo → Herbáceas: humedad > 15»), 5 | 10 | 0 | 0–20 (B: «salud > 20», leído como óptimo) | 0,5 | crece 0,05 / se agosta 0,03 por día natural | — | — |

Forma, dispersión, colocación y lo que dan:

| Especie | Altura / copa (m), densidad | Caducifolia (invierno) | kc | Rebrota / fijadora | Dispersión: estación, propágulos, radio (m), prob., distancia mín. (m) | Colocación: distancia al agua (m) | Edad de colocación (años) | Madera / leña / residuo (m³) | Hojarasca (kg/m² y año) | Representación |
|---|---|---|---|---|---|---|---|---|---|---|
| `chopo` | 15 / 4, 0,6 | sí (0,2) | 0,9 | sí / no | primavera, 20, 50, 0,03, 4 | 0–12 | 15–40 | 0,4 / 0,2 / 0,15 | 0,4 | etapas |
| `sauce` | 6 / 3, 0,6 | sí (0,2) | 0,9 | sí / no | primavera, 15, 30, 0,03, 3 | 0–6 | 8–30 | 0,1 / 0,15 / 0,1 | 0,4 | etapas |
| `taray` | 4 / 2, 0,5 | sí (0,4) | 0,8 | sí / no | verano, 15, 30, 0,03, 2 | 0–30 | 8–40 | 0,05 / 0,12 / 0,08 | 0,2 | etapas |
| `retama` | 2 / 1, 0,4 | no | 0,5 | sí / sí | verano, 10, 10, 0,05, 1,5 | 20–5000 | 2–30 | 0 / 0,02 / 0,03 | 0,1 | etapas |
| `romero` | 1 / 0,6, 0,6 | no | 0,5 | no / no | primavera, 10, 5, 0,05, 1 | 20–5000 | 1–20 | 0 / 0,005 / 0,01 | 0,15 | etapas |
| `tomillo` | 0,3 / 0,3, 0,6 | no | 0,4 | no / no | primavera, 10, 3, 0,05, 0,5 | 20–5000 | 1–12 | 0 / 0 / 0,002 | 0,1 | etapas |
| `nopal` | 3 / 1,5, 0,5 | no | 0,3 | sí / no | verano, 3, 3, 0,2, 1,5 | 0–5000 | 2–40 | 0 / 0 / 0,1 | 0,05 | procedural (§8) |
| `junco` | 1 / 0,5, 0,7 | no | 1,0 | sí / no | primavera, 10, 10, 0,1, 0,5 | 0–3 | 1–15 | 0 / 0 / 0,005 | 0,3 | etapas |
| `herbacea_espontanea` | — | no | 0,6 | — | — (banco de semillas, regla 15) | — | — | — | biomasa 0,3 kg/m² | capa |

**Comprobación con la generación.** Con el chopo como especie de arranque, V16 da `plantas_arranque_max` (40) × 0,4 = 16 ≥ 6 m³ y V21 da 40 × 0,2 = 8 ≥ 3 m³: se cumplen. La edad mínima de colocación del chopo (15 años) da S = 0,944 ≥ `s_madurez` (F6). Con su condición de colocación (0–12 m del cauce o la charca; bajada de 15 m para que la raíz de 14,2 m de un chopo de 15 años llegue siempre al agua, regla 8), las plantas de arranque se concentran junto a la charca: el disco del punto de inicio, en la terraza, solo tendrá chopos a 12 m o menos del agua (**propagación a generación: el rango de colocación del chopo baja de 15 a 12 m, y puede reducir el número de chopos de arranque posibles**), y el taray (0–30 m) puede ser la especie de mayor madera en el resto. Es un efecto que se señala a generación, no un conflicto: V16 sigue siendo de datos. Las xerófilas dispersas de la generación son retama, romero y tomillo (madera 0, residuo > 0, como pide la generación, regla 8).

## Requisitos visuales y sonoros

Mientras se use greybox y Kenney, se describe qué debe leerse, no el arte final (art-director y technical-artist).

- **Lo que tiene que leerse sin depender del color** (principio transversal):

  | Estado | Señal de color | Señal sin color |
  |---|---|---|
  | Planta sana | Verde propio de la especie | Copa llena |
  | Planta con poco vigor (σ bajo) | Verde apagado, amarillento | Copa más rala |
  | Muerta en pie | Gris, sin hojas | Silueta de ramas desnudas, inclinada o quebrada |
  | Tocón | Madera gris | Solo la base, sin copa |
  | Rebrote | Verde claro | Brotes bajos sobre una cepa cortada |
  | Plántula, joven, adulta | — | Tamaño (S) y forma por etapa |
  | Herbácea verde | Verde | Textura de hierba sobre el suelo |
  | Herbácea agostada (seca) | Pajizo | Textura de paja, más rala |
  | Caducifolia en invierno | Ramas pardas | Silueta sin hojas con su forma entera, distinta de la muerta: **requisito visual que fija el art-director** (decisión del usuario, 2026-11-27, pregunta 7); no se decide aquí |

- **Respuesta a cada evento:** la tala deja la cepa o el tocón en el sitio; el rebrote se ve desde la tala si el sitio sirve; una muerte por sed se ve primero como copa rala (vigor) y luego como planta muerta en pie; nada desaparece de golpe salvo una retirada por obra, que se ve con la obra.
- **Representación (R-02):** las especies `etapas` usan unas pocas mallas o variantes por etapa, escaladas con S; las `procedural` (el nopal, §8) se generan con parámetros y una semilla visual que es su identificador estable, en caché por especie, etapa y parámetros. Todo cambio visual sale del paso diario, nunca por fotograma (paquete R-02, análisis propio; → ADR).
- **Presupuesto:** del orden de miles de plantas al empezar (unas 3.200 dispersas, unas 70 de ribera y hasta 40 de arranque en un mapa de 4 km, con los parámetros de la generación) y decenas o cientos de miles en un valle restaurado. Instanciado por trozos con rango de visibilidad, y escenas reales solo cerca (paquete R-02, hallazgos de la documentación). Viabilidad no comprobada contra la documentación de Godot 4.7 (→ ADR).
- **Datos que necesita la vista:** por planta, especie, posición, S, etapa, σ, estado, fracción que le queda si está muerta, si está rebrotando y su identificador; por celda, h, biomasa seca y la estación (caducifolias).
- **Sonido:** sin sonido propio en el MVP. El viento en las hojas o en la hierba es ambiente de la presentación con el viento local de clima (para el sound-designer).

## Requisitos de interfaz

- **Consultar un sitio o una planta** (`interfaz/herramientas-de-trazado`, regla 16, «consultar un sitio»): especie, etapa, estado y, si sufre hoy, por qué (falta de agua, exceso de agua, sombra, suelo pobre, helada o calor del día), en texto. Es estado actual, no previsión: no dice cuánto vivirá ni cuánto crecerá (regla 23).
- **Capa de cobertura** (`interfaz/capas-de-informacion`): cobertura por celda, y la herbácea verde y seca.
- **Sin avisos** (regla 23): la muerte de plantas no genera aviso en `interfaz/avisos`.
- **Viabilidad para el jugador:** si al plantar (árbol del difunto, reforestación) se muestra si la especie sirve en el sitio lo deciden esas especificaciones; vegetación solo da el dato (pregunta 13b: **contrato provisional**, depende de `colonos/ciclo-de-vida` y `ecologia/reforestacion`, sin especificar).

📌 Interfaz: el ux-designer debe especificar las pantallas en `docs/10-sistemas/interfaz/` antes de las historias.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| partida/tiempo | Reglas 4 (clases de procesos; muestra por día de juego) y 12 (fases; paso diario interno en la fase 3; comandos en la fase 1 del paso siguiente); `factor_calendario` | Reglas 24–26; F0, F1, F5, F6 |
| agua/hidrologia | H por celda; estados Con agua e Inundado; lámina cuenta 100 (F7); T_plantas y su tope (F3); cobertura y coeficientes `mejora_veg`, `sombra_veg`, `sombra_orilla` (F2–F4); cobertura de las plantas iniciales durante el asentamiento (Dependencias) | Reglas 6, 9, 19, 20, 27; F1, F5, F9 |
| mundo/clima | Foto del microclima (F7: T_min_loc, T_max_loc); ET0 (regla 5); cobertura con cultivos y 0 con agua visible (regla 11); cobertura 0 en muro y roca (contrato de vegetación, Casos límite) | Reglas 9, 19; F5, F9 |
| mundo/generacion-del-mapa | Regla 6 (columna de estratos, sustratos y `tipo`); regla 7 (mapa estático del agua); regla 8 (plantas iniciales; contrato de la lista de especies; V16, V21; `plantas_arranque_max`) | Reglas 7, 8, 27; F4; Parámetros |
| mundo/terraformacion | Regla 6 (capa); regla 13 (retirada, `horas_retirar_planta`, lo que dejan); aviso de zona modificada | Reglas 18, 21 |
| produccion/recursos-y-materiales | Reglas 2 y 10 (madera, leña y residuo; nunca las tres 0); regla 9 (dónde nace lo que se extrae; montones); `masa_por_unidad_kg` | Reglas 18, 21; F10, F11 |
| logistica/caminos | Camino construido como celda ocupada; celdas bajo el tablero de una pasarela | Regla 18; F8 |

## Pendiente de arquitectura (→ ADR)

- **Representación de las plantas en `Simulation`:** almacenamiento (el ECS u otro, sin elegirlo aquí) e índice espacial para la raíz (F1), la sombra (F3), la copa (F7), la distancia mínima y la dispersión (F12).
- **Rasterizado de las copas** sobre la rejilla (resolución del ADR del spike R-01, R-04 y R-06): con qué celdas cuenta una copa, también la menor que una celda.
- **Coste a escala:** cientos de miles de plantas en un valle restaurado; si el paso diario cabe en el presupuesto del cierre del día, o hay que repartirlo.
- **Flujos aleatorios de vegetación** y su derivación (por año y especie), separados de los de clima.
- **Orden fijo en la fase 3** frente a suelo y caminos.
- **Guardado** del estado de las plantas y de la herbácea (el azar por clave no se guarda).
- **Render (R-02):** MultiMesh por trozos con rango de visibilidad, escenas reales cerca, generador procedural del nopal con caché, LOD o billboards, y el cambio de estación de las caducifolias. Viabilidad no comprobada contra la documentación de Godot 4.7.
- **Comandos** talar, retirar y plantar: formato y lugar en el orden total.

## Preguntas abiertas

**32. Resuelta (usuario, 2026-12-24): «Para MVP solo hierba».** En el MVP solo la herbácea espontánea; árboles, arbustos y matas, después (cambio admin). Supera a la 3 y aplaza para las plantas individuales las preguntas 5 (dispersión), 7 (caducifolias) y la plantación mínima. `[PREGUNTA]` Sin plantas leñosas, el MVP se queda sin origen de leña, madera y residuo vegetal, sin la comida de la nopalera (generación, V16, V21, V23 y V24) y sin especie para el árbol del difunto: ¿qué las sustituye, o se aplazan con ellas?

Las preguntas 1 a 21 (con 6b y 13b) están **resueltas por el usuario el 2026-11-27, con la opción recomendada en todas**, y las 22 a 28, que salen de la primera `/design-review`, también (con la ampliación de diseño del paradigma de la viabilidad continua, 22). Las 29 a 31, surgidas al aplicarlas, se resolvieron el 2026-11-27 con la opción recomendada: **no queda ninguna pregunta abierta** salvo la de la revisión cruzada (2026-11-30). Se conservan numeradas porque otros documentos las citan.

- `[PREGUNTA: aplicada la recomendada — plantación mínima en el MVP con el comando plantar (regla 29, D-A3 de la revisión cruzada); ¿se mantiene, o la reforestación entera sigue en Vertical slice?]`

1. **Resuelta (usuario, 2026-11-27): fantasía del jugador.** (a) Cuidar sitios y que el verde siga al agua.
2. **Resuelta (usuario, 2026-11-27): herbácea espontánea en el MVP.** Sí, como capa por celda.
3. **Resuelta (usuario, 2026-11-27): catálogo del MVP.** Chopo, sauce, taray, retama, romero, tomillo, nopal, junco y herbácea. **Superada por la 32.**
4. **Resuelta (usuario, 2026-11-27): nopal silvestre.** Especie de vegetación naturalizada, además de cultivo (D23).
5. **Resuelta (usuario, 2026-11-27): dispersión y germinación en el MVP.** Sí; no llegan semillas de fuera del valle (pregunta 9).
6. **Resuelta (usuario, 2026-11-27): retirada por obra.** La planta desaparece con su raíz y no rebrota. **6b. Resuelta: unidad de la materia orgánica para suelo (S2):** kg por celda y día natural, la de vegetación; suelo la convierte a su `mo_pct` (F3 de suelo). **Superada por la 25:** la unidad es kg por celda y paso, el total.
7. **Resuelta (usuario, 2026-11-27): caducifolias en el MVP.** Sí, con `cobertura_invierno_frac` (cobertura reducida en invierno). Cómo se distingue en la vista una caducifolia en invierno de una planta muerta lo fija el art-director (requisito visual, no se decide aquí).
8. **Resuelta (usuario, 2026-11-27): fuego.** Fuera del MVP.
9. **Resuelta (usuario, 2026-11-27): semillas de fuera del valle.** No en el MVP; las especies nuevas llegan con reforestación o exploración.
10. **Resuelta (usuario, 2026-11-27): coeficientes de hidrología.** `mejora_veg`, `sombra_veg` y `sombra_orilla` pasan a vegetación con los mismos valores y siguen siendo globales en el MVP (propagación a hidrología, aprobada). Nota para el spike R-04: con los valores de hidrología, su tope de F3 casi siempre manda sobre T_plantas.
11. **Resuelta (usuario, 2026-11-27): cobertura de la orilla.** Se acepta la propuesta a hidrología: `cobertura_orilla` es la media de la cobertura publicada en las celdas sin agua visible a `radio_orilla_m` o menos (parámetro nuevo de hidrología; propagación).
12. **Resuelta (usuario, 2026-11-27): germinación bajo un montón suelto.** No germina: el montón tapa el suelo.
13. **Resuelta (usuario, 2026-11-27): taray.** Tolerancia a la sequía (5–100), no límite superior 30. **13b. Resuelta: viabilidad visible para el jugador al plantar**: la deciden ciclo de vida y reforestación; vegetación solo da el dato (contrato provisional, sin esas especificaciones).
14. **Resuelta (usuario, 2026-11-27): valores sin fuente.** Los rangos de humedad son del borrador; el resto es análisis propio, que se calibra con el soak y se cita después.
15. **Resuelta (usuario, 2026-11-27): banco de semillas de la herbácea.** En toda celda de tierra libre, también la excavada sin suelo, frenada por su fertilidad baja.
16. **Resuelta (usuario, 2026-11-27): planta sin existencias al retirarla.** Se retira sin entregar nada; no choca con la regla 2 de recursos, que es de la lista de especies.
17. **Resuelta (usuario, 2026-11-27): primera dispersión de primavera.** No hay el año 1 (la partida empieza en primavera sin anuncio).
18. **Resuelta (usuario, 2026-11-27): orden de suelo en la fase 3.** Hidrología → suelo → vegetación → cultivos (S5); ya declarado en `partida/tiempo` (regla 12).
19. **Resuelta (usuario, 2026-11-27): consumo de los cultivos.** Vegetación suma el de cultivos y publica un solo T_plantas, como la cobertura.
20. **Resuelta (usuario, 2026-11-27): fertilidad de las especies frente a la escala de suelo.** Opción (a): se mantiene la bajada de `fertilidad_min`/`fertilidad_opt` de chopo (5–30), sauce (5–30), junco (5–25) y romero (0–20). Motivo: la fertilidad de vegetación es la salud del suelo (0–100) y el erial arranca con salud 2,5 (grava), 7,5 (arena), 20 (limo) y 25 (arcilla). CA-36 lo comprueba. **Superada por la 22:** la primera revisión mostró que esa bajada no bastaba (chopo y sauce v = 0 en grava; xerófilas por debajo de `v_estres`); el catálogo se recalcula con la viabilidad continua.
21. **Resuelta (usuario, 2026-11-27): tolerancia por especie al pH y a la sal** (requisito S6). Aplazada a `agricultura/cultivos` o `ecologia/estado-ecologico`; en el MVP las especies actúan solo por la salud del suelo (que ya incluye el pH) y el taray no modela su tolerancia a la sal.

33. **Resuelta (usuario, 2026-12-24): «Si, crece hierba debajo pasarela pero menos si hay menos luz».** El tablero entra en el factor de luz de F8 y las celdas bajo él siguen libres. `[PREGUNTA: aplicada la recomendada — una sombra única para toda pasarela (`sombra_pasarela`, en data/), sobre la celda entera, combinada con las copas como unión, sin depender de la altura, la anchura ni la orientación; los pilares no ocupan la celda para la hierba]`. `[PREGUNTA]` Cuánta luz quita el tablero: el valor de `sombra_pasarela` se fija al hacer las pasarelas.

**Decisiones tomadas tras la primera `/design-review` (2026-11-27).** El usuario eligió la opción recomendada en todas, con una ampliación de diseño en la 22:
22. **Resuelta (usuario, 2026-11-27, tras la primera revisión; decisión 1): las plantas de arranque no mueren de entrada, y la viabilidad es continua.** (a) F4 exige f_suelo ≥ `v_germinacion` con la salud inicial del sustrato, y se bajan las fertilidades y los umbrales de humedad. **Ampliación del usuario (nuevo paradigma):** la viabilidad no es un umbral de todo o nada; se pueden bajar las necesidades de fertilidad y ajustar los márgenes de viabilidad, y en los valores bajos las plantas y los árboles se desarrollan menos y más despacio. Una planta en el margen de su rango (poca fertilidad, poca humedad, poca luz) sobrevive, pero con una tasa de crecimiento y un potencial de tamaño menores. Queda escrito en las reglas 7, 9 y 10 y en F3 (mínimo de factores) y F6 (tasa × v y tamaño potencial S_pot = v / `v_pleno`), y recalculado en el catálogo, F7 (cobertura), F10 (aporte), F11 (leña) y los criterios (CA-36, CA-39, CA-53 a CA-60). Descartadas: solo recalibrar el catálogo; subir la salud inicial por sustrato (decisión de suelo).
23. **Resuelta (usuario, 2026-11-27, tras la primera revisión; decisión 2): el suelo no se empobrece bajo la vegetación.** (a) `k_mineralizacion` de suelo baja de 0,0004 a 0,00005 y `factor_aporte_fijadora` amplía su rango a 1–10 (valor inicial 3), con el criterio conjunto de soak CA-60 (suelo CA-11d). Descartadas: subir la hojarasca; dejarlo al soak. Consecuencia, en suelo: pregunta 17, resuelta (aporte realista; los 10 años solo con enmiendas).
24. **Resuelta (usuario, 2026-11-27, tras la primera revisión; decisión 3): agotamiento de la cepa.** (a) `dano_tala` en σ, solo se paga lo crecido desde el rebrote (`s_base`, F11) y `S ← mín(S, s_rebrote)`. Descartadas: F11 no lineal; no agotar la cepa. El valor 0,5 de `dano_tala` es provisional.
25. **Resuelta (usuario, 2026-11-27, tras la primera revisión; decisión 4): unidad del aporte.** (a) Se publica kg por celda y paso, el total (F10, S2). Descartada: publicar también el Δ.
26. **Resuelta (usuario, 2026-11-27, tras la primera revisión; decisión 5): raíz del rebrote.** (a) El alcance de la raíz usa el tamaño máximo alcanzado, `S_raiz` (regla 6, F1). Descartada: conservar el alcance N años.
27. **Resuelta (usuario, 2026-11-27, tras la primera revisión; decisión 6): herbácea de una celda sin suelo.** (a) `f_suelo_min_herb` pequeño en F8: frenada, no anulada. Descartada: corregir el texto.
28. **Resuelta (usuario, 2026-11-27, tras la primera revisión; decisión 7): cobertura, viabilidad y umbrales.** Cobertura de copa por **fracción del área de la celda** (F7), no por el centro de celda; viabilidad como el **mínimo** de los factores (F3), no el producto; umbrales **binarios** para CA-37 y CA-38 (pasa o falla, con el umbral escrito).
29. **Resuelta (usuario, 2026-11-27, opción (a)): tamaño inicial de las plantas generadas en sitios pobres.** Se deja así: la planta generada arranca con el tamaño de su edad y no encoge, de modo que se cumplen V16 y V21 de la generación. Descartadas (b) y (c). Texto original, como registro: hoy una planta generada arranca con el tamaño de su edad (F6 inversa con v = 1), aunque su sitio solo le permita S_pot menor (por ejemplo, un chopo de 15 años en grava, con S = 0,944 frente a S_pot = 0,31); no encoge. Opciones: (a) lo actual (simplificación declarada: V16 y V21 de la generación se cumplen con las cantidades de la lista); (b) limitar S inicial a S_pot (más fiel al paradigma, pero V16 y V21 pueden no cumplirse en grava y la generación tendría que contar con ello); (c) dejar que S baje hacia S_pot despacio (la planta se «encoge» sin morir), que choca con la regla «el tamaño no baja».
30. **Resuelta (usuario, 2026-11-27, opción (b)): el monte bajo anual.** Tras una tala, el vigor de la cepa se recupera despacio, del orden de una estación a un año de juego: parámetro nuevo `recuperacion_vigor_tala_dia` (provisional, 0,001 por día natural: 0,5 de vigor en unos 500 días naturales, 1,4 años). Talar cada año agota la cepa (a la quinta tala) y un turno de varios años rinde más, como el monte bajo real; los números, en el ejemplo de F11. Descartadas (a) y (c). Texto original, como registro: con pagar solo lo crecido y `dano_tala` 0,5, talar cada año en un sitio perfecto da unas 3,6 veces más leña por año que esperar a la adulta (F11, ejemplo), y la cepa no se agota con intervalos de un año, porque `recuperacion_vigor_dia` (0,12 por día de juego) devuelve el vigor en unos 4 días. Opciones: (a) aceptarlo como el monte bajo real, y que el agotamiento solo ocurra con talas muy seguidas o en sitios pobres; (b) una recuperación del vigor tras la tala más lenta (parámetro nuevo), o un `dano_tala` mayor; (c) bajar `factor_rebrote` a 1.
31. **Resuelta (usuario, 2026-11-27): tal como la dejó la sesión.** Sin tope de plantas y el coste de la herbácea, al ADR; el rol de especie viene de la lista de la generación; el consumo de leña de colonos, de `colonos/necesidades`. Texto original: (i) **tope de plantas y coste de la herbácea**: no hay tope global de plantas ni de celdas con herbácea; el coste es del ADR (hoy, solo el conservador: sin tope, rendimiento del ADR); (ii) **rol de especie** (arranque, ribera, dispersa): hoy lo da la lista de la generación (su regla 8) y vegetación no lo guarda; CA-36 usa esos grupos tal como los coloca la generación; si se quiere un campo `rol` en el esquema, hay que decidirlo; (iii) **consumo de leña por colono e invierno**: es de `colonos/necesidades` (`colonos/necesidades/especificacion.md`, borrador); vegetación solo da la leña (F11). Los valores conservadores quedan como provisionales.

### Cambio admin 2026-12-30: preguntas abiertas
- `[PREGUNTA: aplicada la recomendada — un nopalar es el grupo de nopales que cumplen la condición y distan entre sí `pest_spread_m` o menos; un sorteo por grupo y año, con la clave de su menor identificador, al empezar la primavera]` «Su nopalar» y el momento del año no están definidos.
- `[PREGUNTA: aplicada la recomendada — la plaga se pasa una vez al año a todo nopal a `pest_spread_m` o menos de uno infestado, y el vigor baja por igual hasta 0 en `pest_years_to_kill` años sin recuperarse]` No están decididos el ritmo del contagio ni la forma de la bajada de vigor.
- `[PREGUNTA: aplicada la recomendada — `far_establishment_probability` se aplica con las condiciones de la regla 16, incluida `v_germinacion`]` Con 0,1 × v y sin umbral podría germinar donde no vive.

### Cambio admin 2026-12-31: la hierba ralea al alejarse del agua
F1, «Provisional para el MVP»: la humedad junto al agua pasa del 60 % al 15 %. Criterio: CA-71.
- `[PREGUNTA: aplicada la recomendada — solo se cambia el dato y se juzga en pantalla]` Para que ralee igual en arena y grava habría que multiplicar la humedad por el suelo, en lugar de tomar el menor: cambia F8, CA-59 y CA-70.
