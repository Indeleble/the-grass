---
titulo: Atributos y habilidades
sistema: colonos/atributos-y-habilidades
estado: aprobado
fecha: 2026-12-17
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/00-vision/borradores/colonist-attributes.md
  - docs/00-vision/borradores/tech-tree.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - production/informes/cambios-de-diseno/impacto-2026-12-17-maestria-y-organizadores.md
---

# Atributos y habilidades

> **Cambio admin 2026-12-17** (propuesta «maestría, técnicas y organizadores», aprobada por el usuario). Reescritura: de diez atributos que crecían con la práctica a cuatro atributos innatos fijos; el oficio gana tres niveles y abre técnicas. La versión anterior está en el historial de git. Se conservan los números de regla (1 a 13) y de fórmula (F1 a F8), que otras especificaciones citan.

## Resumen
Cada colono tiene cuatro **atributos** innatos, heredados de su padre y su madre, que no crecen trabajando y que deciden lo rápido que aprende. Lo que crece es el **oficio**: una habilidad de 0 a 100 por cada categoría de trabajo, con tres niveles (aprendiz, oficial y maestro). La maestría abre **técnicas**: cosas que la colonia solo puede hacer mientras viva alguien con el nivel. Si muere el último que sabía, la técnica se duerme.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `partida/tiempo (fuerte); colonos/ciclo-de-vida y colonos/trabajo (en ciclo)` · Pilares: `Pilar 5. Una comunidad de generaciones; Pilar 4. Conocimiento recuperado, no regalado; Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece`

## Origen en la descripción
- §6 Núcleo de la primera versión (D9, D40): atributos heredados de padre y madre, oficio en tres niveles y técnicas que abre la maestría.
- §6 Necesidades y trabajo (D41): asignación manual hasta que una zona tiene organizador.
- §6 Inicio: un grupo de 12 colonos de 16 a 45 años con atributos aleatorios.
- §7 Progresión (D6): los saltos de capacidad exigen práctica, un investigador y a veces un libro.
- §6 Documentado para después (D9): techo genético, rasgos, especializaciones, educación y afinidades. No entran aquí.

## Visión general
Los **atributos** dicen cómo es un colono (su cuerpo, sus manos, su cabeza, su salud). El **oficio** dice qué sabe hacer. Separarlos tiene una consecuencia: al mirar a un colono, los atributos responden a «¿de qué podría llegar a ser bueno?» y el oficio a «¿de qué es bueno hoy?».

El oficio tiene dos efectos. El primero es continuo: quien sabe más rinde más (`colonos/trabajo`). El segundo es de umbral: hay técnicas que exigen un oficial o un maestro. **El conocimiento vive en personas**: la biblioteca guarda lo que la colonia sabe; las personas, lo que la colonia puede hacer.

## Fantasía del jugador
- **La maestría abre puertas.** Durante años la colonia levanta muros bajos. El día que alguien llega a maestro cantero, puede hacer algo que antes no podía.
- **El maestro y el aprendiz** (pilares 5 y 3). El viejo cantero es el único maestro. El jugador pone la cantera en *formar*, acepta producir menos tres años y, cuando el cantero muere, su aprendiza ya sabe. Si no lo hubiera hecho, la técnica se habría dormido con él.
- **El oficio que pasa de generación en generación** (pilar 5). Una hija hereda las manos de su madre, entra joven en el taller y llega a maestra antes que nadie.

## Diseño detallado
### Reglas
**Atributos**
1. **Lista.** Cada colono tiene cuatro atributos, definidos en `data/` con un ID de texto estable:
   - **Cuerpo:** fuerza, aguante y ligereza. Da la capacidad de carga y la velocidad al andar. Declina con la edad.
   - **Manos:** destreza y precisión.
   - **Cabeza:** inteligencia, atención y conocimiento del entorno. Además acelera el aprendizaje de cualquier oficio (F4).
   - **Salud:** robustez ante la enfermedad y recuperación. Declina con la edad. No es atributo de ningún puesto.

   **Correspondencia con los diez anteriores**, para leer documentos escritos antes del 2026-12-17: Fuerza, Resistencia y Velocidad → Cuerpo; Destreza → Manos; Inteligencia, Conocimiento natural y Creatividad → Cabeza; Salud → Salud; Carisma y Empatía desaparecen del MVP.
2. **Escala.** Un atributo va de 1 a 100. 1–20 muy bajo, 21–40 bajo, 41–60 normal, 61–80 notable, 81–100 excepcional. El jugador ve la parte entera.
3. **Composición.** De cada atributo se guarda solo el **innato**, fijado al nacer, que no cambia nunca. El **valor efectivo**, el que leen los demás sistemas, es el innato multiplicado por el factor de edad del atributo (regla 6) y acotado a 1–100 (F1).
4. **Infancia.** Un colono nacido en la colonia recibe al nacer sus innatos (regla 7) y empieza con todos los oficios a 0. El desarrollo por el entorno y la educación están aplazados (D9).
5. **Los atributos no crecen con la práctica** (decisión del usuario, 2026-12-17). Trabajar sube el oficio, nunca el atributo. Los atributos `practicable` de `data/` son los que un puesto puede declarar como principal o secundario: Cuerpo, Manos y Cabeza. Un puesto puede no tener secundario; si lo tiene, es distinto del principal.
6. **Declive con la edad.** Cuerpo y Salud declinan: levemente desde `edad_inicio_declive_anios` (propuesta: 46) y claramente desde `edad_declive_fuerte_anios` (propuesta: 56). Es un factor que depende solo de la edad y no se guarda. Manos y Cabeza no declinan.
7. **Herencia** (decisión del usuario, 2026-12-17). Al nacer, cada innato del hijo es una **ponderación de los innatos de su madre y de su padre**, con el peso sorteado con la semilla por separado para cada atributo, más una variación aleatoria (F3). No se hereda nada de lo practicado ni el declive de los padres.

**Oficio**
8. **Categorías.** Cada categoría de trabajo tiene una habilidad de 0 a 100. Viven en `data/` con un ID estable y cada puesto declara la suya (`colonos/trabajo`). Los dominios de `produccion/zonas` agrupan procesos y no son categorías.
   - En el MVP: Madera, Piedra, Agricultura, Construcción, Logística, Recolección, Minería, Artesanía y **Organización** (el oficio del organizador de una zona; nueva, 2026-12-17; atributo de referencia Cabeza).
   - Metales, Ganadería, Cocina, Medicina e Investigación se añaden con sus sistemas. Exploración queda fuera (D22).
9. **Aprendizaje.** Cada hora trabajada en un puesto hace crecer la habilidad de su categoría. La velocidad depende de la edad, del atributo principal del puesto y de la Cabeza, y es menor cerca de 100 (F4). Joven y bien dotado aprende antes; mayor, más despacio.
10. **Desuso.** Cada día de juego sin práctica en una categoría resta `decaimiento_desuso_por_anio` / 365,25 por cada día natural que suma ese día (propuesta: 1 punto al año). Nunca baja de `suelo_desuso` (propuesta: 5), y si ya estaba por debajo, no baja (F5).

**Práctica y tiempo**
11. **Qué es práctica.** Son las horas de mundo que el colono trabaja en un puesto, según `colonos/trabajo`. Se convierten en días naturales de práctica con `jornada_referencia_h` (propuesta: 8 h) y `factor_calendario` (F6). Con una jornada más corta, o con tiempo gastado en acarrear, se aprende menos.
12. **Cadencia.** `colonos/trabajo` acumula las horas y, al cerrar el día, entrega por colono las horas sumadas por (categoría, atributo principal, atributo secundario). El aprendizaje y el desuso se aplican una vez al día en el paso diario interno (tiempo, regla 12, fase 3), en el orden trabajo → atributos → ciclo de vida → necesidades.
    - **Foto del día.** Todos los Δ se calculan con las habilidades y los valores efectivos de antes de aplicar ninguno, con la edad del cierre. El resultado no depende del orden de las entradas.
    - El valor efectivo de un atributo se evalúa **al leer**, con la edad que tiene el colono en ese momento. Un Fallecido se evalúa con la edad que tenía al morir.
    - Cada categoría con horas mayores que 0 guarda como **último día de práctica** el día que se cierra. Solo lo lee la vista.
    - Los innatos del recién nacido se calculan al aplicarse el comando `nacer`. Las horas del día de quien muere antes del cierre se descartan.

**Colonos iniciales**
13. **Generación.** Cuántos son y qué edades tienen lo decide `partida/inicio-y-fin`. Este sistema les da:
    - un innato por atributo, sacado con la semilla (F8);
    - un **oficio previo**, solo si su edad es mayor que `edad_aprendizaje_pleno_anios`: entre `oficios_previos_min` y `oficios_previos_max` categorías (propuesta: 1 y 2), distintas y elegidas con la semilla, por igual, entre las que llevan la marca `oficio_previo` en `data/`. Su habilidad es la que habría ganado trabajando `fraccion_jornada_vida_previa` de la jornada desde esa edad hasta la suya (F7). Organización no es oficio previo (propuesta).
    - **Un fundador maestro cantero garantizado** (decisión del usuario, 2026-12-17): uno de los fundadores, elegido con la semilla entre los de más edad, tiene Piedra en `habilidad_maestro_fundador` o más (propuesta: 80), sea cual sea su sorteo.

**Niveles y técnicas** (decisiones del usuario, 2026-12-17)
14. **Niveles de oficio.** Cada habilidad se lee en tres niveles, con umbrales en `data/`:
    - **aprendiz:** por debajo de `habilidad_oficial` (propuesta: 40);
    - **oficial:** desde `habilidad_oficial` y por debajo de `habilidad_maestro` (propuesta: 75);
    - **maestro:** desde `habilidad_maestro`.

    El nivel se deduce de la habilidad y no se guarda. Con el desuso se puede bajar de nivel.
15. **Técnicas.** Una técnica es contenido de `data/` con ID estable, una categoría y un nivel exigido. Sistemas como obras, procesos o cultivos declaran qué contenido requiere qué técnica.
    - **Descubierta.** La colonia la conoce. En el MVP, todas las técnicas de `data/` nacen descubiertas. Con `progresion/investigacion` (vertical slice), descubrirla exigirá que un maestro de la categoría la haga **intuir** y que un investigador la estudie con él, a veces con un libro de las ruinas. Una vez descubierta, no se vuelve a investigar.
    - **Ejercible.** Está descubierta y **al menos un colono vivo** tiene el nivel exigido en su categoría. Solo entonces se puede encargar o ejecutar el contenido que la requiere.
    - **Afianzada.** Está ejercible con `colonos_para_afianzar` colonos vivos o más con el nivel (propuesta: 3). Es un estado de lectura, para que el jugador sepa que ya no depende de una persona. No la protege: si todos faltan, se duerme igual.
    - **Dormida.** Está descubierta y ningún colono vivo tiene el nivel. Vuelve a ser ejercible en cuanto alguien lo alcance, sin reinvestigar. Lo ya construido con ella no desaparece; qué pasa con lo que está a medias o hay que reparar lo decide el dueño de ese contenido.
    - **Margen para dormirse.** Una técnica que ya es ejercible sigue siéndolo mientras algún vivo tenga habilidad ≥ nivel exigido − `margen_dormir_tecnica` (propuesta: 3). Para despertar una dormida hace falta el nivel entero. Así no se duerme y se despierta cada pocos días por décimas de desuso.
    - De cada técnica se guardan «descubierta» y «despierta» (por el margen); lo demás se deduce de las habilidades de los vivos. **No se guarda quién sabe qué técnica.**

**Lo que el jugador no puede hacer:** cambiar atributos o habilidades ni decidir la herencia.

**Lo que sí puede:** decidir quién trabaja en qué mientras la zona no tenga organizador, y poner la palanca de enseñanza de una zona en *producir*, *equilibrado* o *formar* (`produccion/zonas`).

### Estados y transiciones
**Colono.** Vivo (aprende los días con práctica, decae los días sin ella en cada categoría) → Fallecido (innatos y habilidades se congelan; no cuenta para ninguna técnica).

**Habilidad de una categoría**

| Estado | Condición | En el paso diario |
|---|---|---|
| Sin práctica | 0 y nunca practicada | Nada |
| Practicada hoy | Con horas en la categoría ese día | Crece (F4) |
| En desuso | Mayor que `suelo_desuso` y sin horas ese día | Baja (F5) hasta el suelo |
| En el suelo | Menor o igual que `suelo_desuso` y sin horas ese día | Nada |

**Técnica**

| Estado | Condición | Sale a |
|---|---|---|
| Sin descubrir | No está descubierta (no se da en el MVP) | Ejercible o Dormida, al descubrirse |
| Ejercible | Descubierta y ≥ 1 vivo con el nivel | Afianzada o Dormida |
| Afianzada | Descubierta y ≥ `colonos_para_afianzar` vivos con el nivel | Ejercible o Dormida |
| Dormida | Descubierta y 0 vivos con el nivel | Ejercible |

### Interacción con otros sistemas
Este sistema es el dueño de los innatos, las habilidades, los niveles y el estado de las técnicas. Nadie los escribe directamente.

| Sistema | Entra a atributos | Sale de atributos |
|---|---|---|
| partida/tiempo | Contador de días naturales, `factor_calendario`, cambio de día | — |
| colonos/ciclo-de-vida | Edad; nacimiento con madre y padre; muerte | Valores efectivos (la Salud, para el riesgo de muerte) |
| colonos/trabajo | Horas por (categoría, principal, secundario) al cierre; horas de hoy para la vista | Valores efectivos, habilidad y nivel por categoría (eficiencia, asignación, organizadores) |
| colonos/transporte | — | Cuerpo efectivo (velocidad al andar) |
| logistica/transporte | — | Cuerpo efectivo (capacidad de carga) |
| colonos/salud | — | Salud efectiva |
| produccion/zonas | — | Habilidad y nivel en Organización del organizador, y sus atributos |
| construccion/obras, produccion/procesos-y-subproductos, agricultura/cultivos | Qué contenido requiere qué técnica | Si una técnica es ejercible |
| progresion/investigacion, progresion/tecnologias (vertical slice) | Técnicas descubiertas | Si hay un maestro en la categoría |
| partida/inicio-y-fin | Número y edades de los colonos iniciales | Innatos y oficio previo |
| partida/guardado | — | Innatos, habilidades, último día de práctica, edad al morir, técnicas descubiertas |
| interfaz/capas-de-informacion, interfaz/avisos | — | Los datos de «Requisitos de interfaz» |

### Requisitos para otros sistemas
1. **`colonos/trabajo`:** donde asigna solo (zonas con organizador), la asignación pondera la habilidad lo bastante para que un maestro con el Cuerpo en declive conserve su puesto frente a un joven medio.
2. **`colonos/trabajo`:** estabilidad. Nadie cambia de puesto por su cuenta sin superar un umbral de mejora y un tiempo mínimo, y nadie rota para no perder habilidad por desuso.
3. **`produccion/zonas` y `colonos/trabajo`:** la palanca de enseñanza decide cuánto se forma en cada zona.
4. **`colonos/trabajo`:** la diferencia de ritmo entre aprendiz y maestro se ve en el mundo, a la distancia normal de cámara.
5. **`colonos/transporte`:** el Cuerpo efectivo cambia la velocidad al andar de forma perceptible.
6. **`colonos/ciclo-de-vida`:** al menos tres etapas de edad se distinguen por silueta o postura, y se puede ver quiénes son los padres de un colono, también fallecidos.
7. **Dueños de contenido con técnica:** dicen qué pasa con lo que está a medias cuando su técnica se duerme.

## Fórmulas
Los valores iniciales son propuestas; su lugar es `data/`.

### F1. Valor efectivo de un atributo
`valor_efectivo = clamp(innato × factor_edad_atributo(edad), 1, 100)`

`factor_edad_atributo(edad)` vale 1 para Manos y Cabeza. Para Cuerpo y Salud, con e1 = `edad_inicio_declive_anios` y e2 = `edad_declive_fuerte_anios`:
- si edad < e1: 1;
- si e1 ≤ edad < e2: max(`factor_edad_min`, 1 − `pendiente_leve_por_anio` × (edad − e1));
- si edad ≥ e2: max(`factor_edad_min`, 1 − `pendiente_leve_por_anio` × (e2 − e1) − `pendiente_fuerte_por_anio` × (edad − e2)).

**Ejemplo:** Cuerpo con innato 70 a los 60 años: factor 0,78, valor efectivo 54,6, que se ve 54. Desde los 76 el factor está en su suelo de 0,3 y el valor es 21.

### F2. Factor de aprendizaje por edad
`factor_aprendizaje_edad(edad) = max(factor_aprendizaje_min, (edad_fin_aprendizaje_anios − edad) / (edad_fin_aprendizaje_anios − edad_aprendizaje_pleno_anios))`

Con los valores propuestos: 1,04 a los 14, 1 a los 16, 0,83 a los 25, 0,46 a los 45, 0,28 a los 55 y 0,05 desde los 67,3. (El antiguo crecimiento de atributos, que era el resto de F2, se ha eliminado.)

### F3. Innato heredado
Por atributo:

`w = peso_herencia_min + (peso_herencia_max − peso_herencia_min) × u`, con `u ~ Uniforme(0, 1)` sacado con la semilla, por atributo

`innato_hijo = clamp(w × innato_madre + (1 − w) × innato_padre + ruido, 1, 100)`, con `ruido ~ Normal(0, desviacion_herencia)` sacado con la semilla

Se usan innatos, nunca valores efectivos. Si un progenitor ha muerto, valen sus innatos congelados.

**Ejemplo:** madre 70, padre 50, `w` = 0,6: 62 + ruido. En otro atributo del mismo hijo `w` puede salir 0,35.
**Por qué 10 de desviación** (propuesta): con `w` uniforme entre 0,3 y 0,7, ponderar estrecha la distribución; un ruido de 10 mantiene la diversidad de la población cerca de la de los colonos iniciales (15) con el paso de las generaciones.

### F4. Aprendizaje de la habilidad
Por día y por categoría, sumando las entradas de horas de esa categoría, todas con la foto del día:

`Δhabilidad = tasa_habilidad_por_anio / 365,25 × dias_practica × factor_aprendizaje_edad(edad) × (principal_efectivo / 100) × factor_cabeza × factor_maestro × (100 − habilidad) / 100`

con `factor_cabeza = factor_cabeza_min + factor_cabeza_rango × cabeza_efectiva / 100`.

`factor_maestro` es `factor_aprender_con_maestro` (propuesta: 1,5) en las horas trabajadas **junto a un maestro de esa categoría** (`colonos/trabajo`, regla 44, que decide qué horas lo son) y 1 en las demás. La foto del día incluye quién era maestro antes de aplicar ningún Δ. Las calibraciones de abajo son sin maestro.

**Rango:** con 0,7 y 0,6, el factor va de 0,706 a 1,3. La habilidad tiende a 100 sin llegar.
**Calibración** (a tiempo completo, desde habilidad 0, principal y Cabeza en 50): de 16 a 46 años, 89,7; de 30 a 45, 61,2; de 40 a 50, 38,5; de 30 a 60, 76,7. Con principal y Cabeza en 80, de 16 a 46, 98,6; de 30 a 60, 93,6.
**Ejemplo de un día:** jornada completa, 25 años, principal 50, Cabeza 50, habilidad 0: **0,146** puntos.

### F5. Desuso
`habilidad' = max(min(suelo_desuso, habilidad), habilidad − decaimiento_desuso_por_anio / 365,25 × dias_naturales_del_dia)`

por día y por categoría sin ninguna hora ese día. **Ejemplo:** un maestro de 80 que pasa cinco años sin trabajar en su oficio baja a 75.

### F6. Días de práctica
`dias_practica = horas_trabajadas / jornada_referencia_h × factor_calendario`

Usa `factor_calendario` y no los días que suma el día: una hora vale siempre lo mismo, también el primer día parcial. `horas_trabajadas` son horas de reloj del puesto, sin la k de las horas efectivas de `colonos/trabajo`: `factor_calendario` entra una sola vez, aquí. **Ejemplo:** 6 h → 4,57 días naturales.

### F7. Oficio previo de los colonos iniciales
Para cada uno de los `n_oficios` del colono, la integral cerrada de F4 desde `edad_aprendizaje_pleno_anios` hasta su edad:

`habilidad_inicial = 100 × (1 − exp(−k × I))`

`k = tasa_habilidad_por_anio × fraccion_jornada_vida_previa / n_oficios × (referencia_efectivo / 100) × factor_cabeza / 100`

`I = ∫ factor_aprendizaje_edad(t) dt` entre `edad_aprendizaje_pleno_anios` y la edad. `referencia_efectivo` es el **innato** del atributo de referencia que la categoría declara en `data/`, y `factor_cabeza` se calcula con el innato de Cabeza. **Ejemplo:** 40 años, Cuerpo 60, Cabeza 50, un oficio de Madera: **69** (oficial). Con dos oficios, 44,5 en cada uno.

### F8. Innato de los colonos iniciales
`innato_inicial = clamp(Normal(media_inicial, desviacion_inicial), 1, 100)`, por colono y atributo, con la semilla. Propuesta: media 50 y desviación 15.

## Casos límite
1. **Innato + ruido fuera de 1–100** (F3, F8): se acota.
2. **Habilidad por debajo de `suelo_desuso` y sin práctica:** no baja.
3. **Unos minutos de trabajo en un día:** cuenta como día practicado, con su Δ proporcional, y no decae.
4. **Puesto sin atributo secundario:** válido. Para el aprendizaje solo cuenta el principal.
5. **Puesto con el mismo atributo de principal y secundario, o con la Salud:** la validación lo rechaza nombrando el puesto y el atributo. Los puestos que antes combinaban dos atributos que ahora son el mismo (por ejemplo, Fuerza y Resistencia) se declaran sin secundario.
6. **Dos puestos de la misma categoría el mismo día:** la habilidad suma los Δ de las dos entradas, con la foto del día.
7. **Orden dentro del paso diario:** foto, cálculo y aplicación. Los colonos en orden estable de ID.
8. **Colono de 67,3 años o más:** sigue aprendiendo, muy despacio.
9. **Colono que trabaja antes de los 16:** el factor de edad pasa de 1. Quién puede trabajar lo decide ciclo de vida.
10. **Atributo principal efectivo muy bajo:** aprende casi nada. Si lo asigna el jugador, es su decisión.
11. **Declive de Cuerpo en un colono mayor:** aprende más despacio en los oficios de Cuerpo, pero conserva lo que sabe y su nivel.
12. **Un progenitor muerto antes del nacimiento:** F3 usa sus innatos congelados.
13. **Solo se conoce un progenitor:** el que falta cuenta con innato `media_poblacion`. `[PREGUNTA]` a `colonos/ciclo-de-vida`: si puede darse.
14. **El último colono con el nivel muere:** la técnica pasa a Dormida en el mismo paso en que se aplica la muerte.
15. **El último colono con el nivel baja por desuso:** la técnica pasa a Dormida cuando ninguno queda en el nivel − `margen_dormir_tecnica` o por encima. Vuelve en cuanto alguien tenga el nivel entero.
16. **El primer día de la partida:** F6 usa `factor_calendario`; F5, los días que suma ese día. Las técnicas se evalúan ya con el oficio previo de los fundadores.
17. **Jornada más larga que la de referencia:** se aprende proporcionalmente más; no se acota.
18. **Un mod cambia `dias_por_estacion`:** un año de calendario a tiempo completo sigue siendo un año de práctica.
19. **Un mod añade un atributo, una categoría o una técnica y se carga una partida que no lo tenía:** cada colono vivo recibe el atributo nuevo con F8 por clave (semilla, colono, atributo); una categoría nueva empieza en 0; una técnica nueva entra descubierta o no según diga su definición. Si el mod se quita, sus valores se conservan en el guardado y se ignoran.
20. **Un mod sube `habilidad_maestro` en una partida empezada:** los niveles se recalculan y alguna técnica puede quedar Dormida. Es correcto: el nivel no se guarda.
21. **Partidas muy largas:** todos los valores están acotados.
22. **Colonia sin ningún vivo:** todas las técnicas quedan Dormidas; la extinción es de `partida/inicio-y-fin`.

## Dependencias
**De qué depende:** `partida/tiempo` (fuerte: reloj natural y paso diario), `colonos/ciclo-de-vida` (fuerte: edad, nacimiento, muerte), `colonos/trabajo` (fuerte para aprender: horas y puestos), `partida/inicio-y-fin` (débil: número y edades), `colonos/necesidades` (débil: jornada por defecto).

**Qué depende de él:** `colonos/trabajo`, `colonos/transporte`, `logistica/transporte`, `produccion/zonas`, `colonos/ciclo-de-vida`, `colonos/salud`, `construccion/obras`, `produccion/procesos-y-subproductos`, `agricultura/cultivos`, `progresion/investigacion`, `progresion/tecnologias`, `produccion/herramientas`, `partida/guardado`, `partida/opciones-y-mods`, `interfaz/capas-de-informacion`, `interfaz/avisos`.

## Parámetros (van a data/)
**Validación al arrancar.** Un valor fuera de rango se rechaza, no se recorta, con un mensaje que nombra el parámetro. Además:
- los IDs de atributos, categorías y técnicas son únicos;
- `edad_declive_fuerte_anios` ≥ `edad_inicio_declive_anios`;
- `edad_fin_aprendizaje_anios` ≥ `edad_aprendizaje_pleno_anios` + 10;
- `peso_herencia_min` ≤ `peso_herencia_max`;
- `habilidad_oficial` < `habilidad_maestro`;
- `oficios_previos_min` ≤ `oficios_previos_max` ≤ número de categorías con `oficio_previo` = sí;
- el `atributo_referencia` de cada categoría existe y es practicable;
- la categoría y el nivel de cada técnica existen;
- `fraccion_jornada_vida_previa` > 0 y `suelo_desuso` > 0.

**Contenido**

| Definición | Campos | Valor inicial propuesto |
|---|---|---|
| `atributos` | `id`, `practicable`, `declina_con_edad` | Cuerpo (sí, sí), Manos (sí, no), Cabeza (sí, no), Salud (no, sí) |
| `categorias_habilidad` | `id`, `atributo_referencia`, `oficio_previo` | Madera, Construcción, Logística, Minería → Cuerpo; Piedra, Artesanía → Manos; Agricultura, Recolección, Organización → Cabeza. Todas con `oficio_previo` = sí salvo Minería, Artesanía y Organización |
| `tecnicas` | `id`, `categoria`, `nivel` (oficial o maestro), `descubierta_al_inicio` Las cuatro del MVP (decisión del usuario, 2026-12-17): **trasmocho** (Madera, oficial: talar dejando que el árbol rebrote; dormida, se tala a ras), **acolchado con paja** (Agricultura, oficial: menos evaporación en el campo), **acequia revestida de piedra** (Construcción, oficial: menos pérdida por el lecho; en el MVP sin colonos se puede construir sin la técnica: decisión del usuario, 2026-12-31) y **terraza de piedra seca alta** (Piedra, maestro, con puestos de principal Manos: permite cultivar laderas). Sus efectos los especifica cada dueño de contenido |

**Valores**

| Parámetro | Propuesta | Rango seguro |
|---|---|---|
| `edad_inicio_declive_anios` | 46 | 35–60 |
| `edad_declive_fuerte_anios` | 56 | `edad_inicio_declive_anios`–75 |
| `pendiente_leve_por_anio` | 0,01 | 0–0,03 |
| `pendiente_fuerte_por_anio` | 0,03 | 0–0,08 |
| `factor_edad_min` | 0,3 | 0,1–1 |
| `edad_aprendizaje_pleno_anios` | 16 | 10–25 |
| `edad_fin_aprendizaje_anios` | 70 | `edad_aprendizaje_pleno_anios` + 10 a 100 |
| `factor_aprendizaje_min` | 0,05 | 0–0,5 |
| `media_poblacion` | 50 | 30–70 |
| `peso_herencia_min`, `peso_herencia_max` | 0,3 y 0,7 | 0–1 |
| `desviacion_herencia` | 10 | 0–25 |
| `tasa_habilidad_por_anio` | 21 | 5–50 |
| `factor_cabeza_min` | 0,7 | 0,3–1 |
| `factor_cabeza_rango` | 0,6 | 0–1 |
| `decaimiento_desuso_por_anio` | 1 | 0–10 |
| `suelo_desuso` | 5 | mayor que 0 hasta 30 |
| `jornada_referencia_h` | 8 | 4–12 |
| `fraccion_jornada_vida_previa` | 0,5 | mayor que 0 hasta 1 |
| `oficios_previos_min` / `oficios_previos_max` | 1 / 2 | 0–3 |
| `media_inicial` | 50 | 30–70 |
| `desviacion_inicial` | 15 | 5–25 |
| `habilidad_oficial` | 40 | 10–70 |
| `habilidad_maestro` | 75 | 41–99 |
| `colonos_para_afianzar` | 3 | 2–20 |
| `margen_dormir_tecnica` | 3 | 0–15 |
| `factor_aprender_con_maestro` | 1,5 | 1–3 |
| `habilidad_maestro_fundador` | 80 | `habilidad_maestro`–99 |

## Requisitos visuales y sonoros
Sin señales propias ni sonido. Se ve por sus efectos: el ritmo de trabajo, el andar de un anciano y, sobre todo, lo que la colonia puede o no puede levantar.

## Requisitos de interfaz
**Panel del colono** (dueño: `interfaz/capas-de-informacion`)
- Los cuatro atributos con su valor efectivo en entero y una barra. Nunca solo por color. En Cuerpo y Salud, si la edad resta, un desglose en partes enteras que suma el valor mostrado: «70 innato, −16 por la edad».
- Sus oficios practicados o de oficio previo, de mayor a menor, con número, barra y **nivel en texto** (aprendiz, oficial, maestro) y su estado en texto: «Practicando», «Sin practicar desde hace N días», «Sin practicar desde ‹estación› del año A» (a partir de un año) u «Oficio previo». Un colono sin ninguno muestra «Aún no ha trabajado». Un Fallecido no muestra estado de práctica.
- Todos los nombres y estados salen de claves de traducción.

**Vista de lista:** todos los colonos, ordenables por atributo o habilidad y filtrables por categoría, nivel y estado (también fallecidos, con sus habilidades congeladas).

**Técnicas:** el jugador puede consultar qué técnicas hay, cuáles son ejercibles, cuáles están dormidas y **quién tiene hoy el nivel** («Injerto: solo Marta»). Es estado, nunca predicción: no hay aviso de «podrías perder esta técnica». Si `interfaz/avisos` emite algo, es al dormirse la técnica, cuando ya ha pasado. Una herramienta o un encargo que necesita una técnica dormida lo dice en el momento, con la causa.

**Panel de zona:** quién trabaja en ella y con qué nivel en la categoría de cada puesto.

## Pendiente de arquitectura (→ ADR)
1. Tipo numérico determinista para habilidades con sumas diarias pequeñas durante cientos de años, y para `exp` en F7.
2. Tiradas por clave (semilla, colono, atributo, propósito) para el peso y el ruido de F3, F8, el caso 19 y el sorteo de oficios previos.
3. Almacenamiento de cientos de colonos × 4 atributos × N categorías, con el valor efectivo evaluado al leer. Los Fallecidos, fuera del paso diario.
4. Cómo se mantiene el recuento de vivos con nivel por categoría para evaluar técnicas sin recorrer la población en cada consulta, sin que cambie el hash.
5. Validación cruzada de `data/`: puestos contra atributos practicables y contenido contra técnicas.

## Preguntas abiertas
1. **[PREGUNTA] (a `colonos/ciclo-de-vida`)** Si puede darse un nacimiento con un solo progenitor conocido (caso 13).
2. **Resuelta (usuario, 2026-12-17):** las técnicas del MVP son trasmocho, acolchado con paja, acequia revestida de piedra y terraza de piedra seca alta (Parámetros).
3. **[PREGUNTA] Umbrales de nivel (40 y 75) y `colonos_para_afianzar` (3).** Aplicada la recomendada; se calibran con la primera partida jugable.
