---
titulo: Salud
sistema: colonos/salud
estado: borrador
fecha: 2026-12-09
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/00-vision/borradores/medicine.md
  - docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/40-decisiones/adr-0003-comandos.md
---

# Salud

## Resumen
Cada colono tiene una lista corta de afecciones activas (heridas, quemaduras, fracturas, infecciones y enfermedades respiratorias), cada una con su gravedad (leve, grave o crítica), que se sortean a diario con una probabilidad que fijan las condiciones de vida: Salud, hacinamiento, higiene, aire, dieta y frío. Las afecciones restan rendimiento y, en gravedad crítica, matan con su propia causa por el comando de muerte de ciclo de vida. Las contagiosas se propagan por convivencia y se frenan con una cuarentena por edificio o zona. Los remedios de plantas son un servicio que el colono busca solo. Retira `riesgo_extra_anual`.

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `Vertical slice` · Depende de: `colonos/ciclo-de-vida, colonos/atributos-y-habilidades, colonos/necesidades, colonos/trabajo (fuertes); construccion/edificios, produccion/zonas, mundo/clima, produccion/procesos-y-subproductos, produccion/recoleccion, produccion/recursos-y-materiales, logistica/almacenamiento, colonos/transporte, interfaz/avisos (débiles); colonos/animo y colonos/nutricion (sin especificar)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Pilar 1. El ecosistema es la infraestructura; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción
- §4 Medicina y salud (B: medicine, D5, D13): «Riesgo ambiental, enfermedad y accidentes son las amenazas del juego. Prevención (dieta, higiene, hacinamiento, entorno) y atención (herboristería, enfermería, cuarentena). Las letrinas dan saneamiento sin agua […] sin simular agua contaminada».
- D5: sin combate ni fauna hostil. D12 y D13: sin agua contaminada. D22: sin exploración. §9: sin microgestión y sin adicciones.
- Tensión industrial (descripción, Tensión): «humo que daña la salud».
- Decisión del usuario (2026-12-08): muerte solo por causas explícitas; cada enfermedad o accidente se sortea aparte con su causa.
- Borrador `medicine.md` (principalmente prevención, afecciones y herboristería). Lo no incluido: enfermería, hospital, quirófano, médico, crónicas y por carencia, herbario, expediciones (aplazadas).

## Visión general
Salud es el sistema de las amenazas del juego. No hay combate (D5): lo que mata a un colono es el entorno, la enfermedad y los accidentes. Cada colono tiene, además de su atributo Salud (su robustez innata, que ya define `colonos/atributos-y-habilidades`), un **estado de salud actual**: sano, herido o enfermo, con la gravedad de cada afección (leve, grave o crítica; bajar de gravedad es recuperarse). Ese estado cambia con los eventos y decide cuánto rinde en el trabajo y si muere.

Las enfermedades y los accidentes se sortean a diario, cada uno con su propia causa de muerte y a cualquier edad. Su probabilidad la fijan las condiciones de vida que el jugador construye: la dieta, la higiene (letrinas), el hacinamiento, el humo y el polvo del trabajo, el frío y el atributo Salud. Las contagiosas se propagan por convivencia y el jugador las frena con una política de cuarentena por zona o edificio. Las plantas medicinales dan remedios que acortan o evitan lo peor.

El jugador no cura a nadie: prepara el valle. Ve el resultado en el mundo: el colono que tose y rinde menos, la letrina que baja los casos, la plaga que recorre un barrio hacinado. En el Vertical slice no hay médico ni enfermería: el enfermo descansa en casa y los remedios se aplican solos. Enfermería, hospital y quirófano son extensiones posteriores (Alpha y Visión completa).

Sin este sistema, la única forma de morir antes de tiempo sería el hambre, la sed o el frío, y la higiene, el humo y la vivienda no pesarían en nada.

`[PREGUNTA: aplicada la recomendada (a): en el Vertical slice no hay médico y los remedios se aplican solos; alternativas: (b) un colono médico desde el Vertical slice; (c) el jugador reparte los remedios]`

## Fantasía del jugador
El jugador no cura a nadie: cuida las condiciones y lee el resultado en el valle. Su momento de juego (P):

**La letrina que se paga sola.** Pasado el primer verano, veinte colonos se apiñan en tres casas. Empiezan las toses, algunos iconos de enfermo aparecen sobre las viviendas y por la tarde la colonia rinde menos. El jugador no recibe ninguna alerta de lo que vendrá; mira el estado de la colonia y decide: levanta letrinas junto a las casas y reparte a la gente en más viviendas. Dos semanas después, los iconos se vacían y la tarde vuelve a rendir. No dio una sola orden de curar (pilar 2: condiciones, no órdenes).

Otros momentos que sirven de prueba:
- **El brote que recorre el barrio.** Un colono enferma de fiebre. En un barrio hacinado salta de casa en casa. El jugador no puede aislar a nadie con el ratón, pero marca la zona en cuarentena y ve cómo el contagio se detiene en sus bordes; los de dentro, aislados, rinden menos y se aburren. Contener un brote es una política con un coste, no una orden (pilares 2 y 3: nada desaparece, el aislamiento tiene un precio visible).

Referencias: Banished (las enfermedades como examen del hacinamiento y de la dieta) y Workers & Resources (las condiciones de la ciudad cambian su salud sin que nadie dé órdenes).

## Diseño detallado
### Reglas
1. **Afecciones activas.** Cada colono vivo tiene una lista de afecciones activas, con un tope `afecciones_max` (propuesta 3). Cada una guarda su tipo, su gravedad (leve, grave o crítica), los días que lleva en esa gravedad y si ha recibido remedio. Sin afecciones, el colono está sano. El estado visible es el de la afección más grave: herido si es una lesión, enfermo si es una enfermedad.
2. **Catálogo en datos.** Las afecciones viven en `data/` con ID de texto estable (los mods pueden añadir). El Vertical slice trae seis, una por vía: `wound` (accidente laboral), `burn` (accidente de fuego y forja), `fracture` (caída y obras), `gastrointestinal_infection` (higiene y comida), `infectious_fever` (contagiosa) y `respiratory_disease` (contagiosa; humo, polvo y aire viciado). Cada una declara su vía, si es contagiosa y, por gravedad: la duración, la probabilidad diaria de curar, de empeorar y de morir, el factor de rendimiento y el remedio que la trata.
3. **Aparición.** Cada día, en la fase 3 tras necesidades, se sortea por clave `(colono, día, afección)` si el colono contrae cada afección que aún no tiene y que su vía permite. La probabilidad es la base de la afección por un producto de factores de riesgo, acotado (regla 4). Un accidente además depende del trabajo del día anterior: las horas trabajadas por el riesgo del puesto.
4. **Factores de riesgo** (multiplicadores en `data/`, cada uno con tope): la Salud efectiva del colono (como en la fórmula de mortalidad de ciclo de vida); el hacinamiento de su vivienda (ocupación sobre plazas); la higiene local (letrinas cercanas, residuos acumulados); el humo y el polvo del lugar donde trabaja; el frío mantenido (calor sin cubrir); la dieta (comida sin cubrir hoy; la variedad llega con `colonos/nutricion`); y el ánimo (hoy 1: `colonos/animo` sin especificar).
5. **Evolución diaria.** Cada día, para cada afección activa y por clave, se sortea una de tres cosas: curar (baja una gravedad; desde leve desaparece), empeorar (sube una gravedad; la crítica no sube más) o persistir. Una afección que lleva `dias_max_sin_tratar` días en grave sin remedio pasa a crítica (la herida grave sin tratar se infecta). Con remedio sube la probabilidad de curar y baja la de empeorar, y en las infecciosas acorta la duración.
6. **Muerte.** Solo la gravedad crítica puede matar: cada día se sortea la muerte con la probabilidad de esa afección, y la causa de muerte es la de la afección (`cause` en datos). Salud emite el comando `lifecycle.die(colono, causa)` y no mata directamente (ADR-0003). Esta especificación **retira `riesgo_extra_anual`** de ciclo de vida: ninguna enfermedad ni accidente suma al riesgo base.
7. **Rendimiento.** La capacidad de trabajo del colono se multiplica por el factor de su afección más grave (en datos por gravedad: más bajo cuanto peor). En crítica no trabaja. Salud publica ese factor por colono; trabajo y atributos lo leen, no lo calculan.
8. **Remedio como servicio.** El remedio es un recurso genérico en el Vertical slice (`remedy`), que se prepara con plantas medicinales recolectadas (procesos). Un colono con una afección tratable lo busca solo, en su hueco del horario, y lo consume como un servicio de necesidades: una sola operación indivisible de recursos (TR-nec-005). Sin remedio, descansa en casa. No hay médico. `[PREGUNTA: aplicada la recomendada (a): un recurso genérico `remedy`, que `produccion/recursos-y-materiales` (aprobada) aún no tiene y exige propagación; alternativas: (b) reutilizar un recurso existente; (c) un remedio por afección]`
9. **Contagio.** Una afección contagiosa pasa a los convivientes: cada día, cada colono sano se sortea por clave según el número de contagiosos con los que comparte vivienda o puesto, las horas compartidas y la higiene del lugar. No hay contagio a distancia ni entre edificios distintos.
10. **Cuarentena.** El jugador marca un edificio o una zona urbana en cuarentena con un comando (`health.set_quarantine`). La cuarentena afecta a los colonos contagiosos que **residen** en el edificio o la zona: se quedan en su vivienda, no salen a trabajar ni a servicios fuera, y no contagian fuera. Si el edificio marcado es un puesto de trabajo, sus contagiosos asignados no van al puesto: se quedan en su casa. Los sanos del edificio siguen viviendo allí y pueden contagiarse dentro. El coste es el trabajo perdido y, cuando exista `colonos/animo`, su ánimo. Es una marca de la zona, no una orden a un colono (§9).
11. **Letrina e higiene.** La letrina es un edificio que baja el factor de higiene de los colonos cercanos, sin simular agua contaminada (D13). Su alcance y capacidad por colonos son datos.
12. **Sin avisos de predicción.** Salud solo informa del estado actual: iconos y paneles muestran quién está enfermo hoy y de qué, nunca lo que podría pasar.
13. **Orden y determinismo.** Todo avanza por día (fase 3, tras necesidades). El azar es por clave `(colono, día, propósito)`; los propósitos son `health.onset.<afección>`, `health.progress.<afección>` y `health.death.<afección>`. Se recorre a los colonos por identificador.
14. **Guardado.** Se guardan por colono sus afecciones activas, los días en cada gravedad y el remedio, y las marcas de cuarentena por edificio y zona.

`[PREGUNTA: contratos provisionales (a) humo y polvo con clima y procesos, hacinamiento con edificios y letrina con edificios, y el factor de rendimiento que lee trabajo; se fijan en Dependencias]`
### Estados y transiciones
**Afección activa** (por colono y tipo):

| Estado | Transición | Condición | Resultado |
|---|---|---|---|
| (sin afección) | Aparición | sorteo diario de la regla 3 | Leve |
| Leve | Curar | sorteo de la regla 5 | La afección desaparece |
| Leve | Empeorar | sorteo de la regla 5 | Grave |
| Grave | Curar | sorteo de la regla 5 | Leve |
| Grave | Empeorar | sorteo, o `dias_max_sin_tratar` días sin remedio | Crítica |
| Crítica | Curar | sorteo | Grave |
| Crítica | Morir | sorteo de la regla 6 | El colono muere (`lifecycle.die`, causa de la afección) |
| Cualquiera | Persistir | ni cura ni empeora | Igual, un día más |
| Cualquiera | El colono muere por otra causa | `lifecycle.die` de otro sistema | La lista se descarta con él |

**Colono** (derivado, no se guarda): *sano* sin afecciones; *herido* si la más grave es una lesión; *enfermo* si es una enfermedad. Con empate, manda la de mayor gravedad y, si sigue el empate, la de menor ID de texto.

**Edificio o zona en cuarentena:** *libre* → *en cuarentena* por `health.set_quarantine(destino, true)` del jugador; *en cuarentena* → *libre* por el mismo comando con `false`. Un edificio nuevo nace libre. Si se demuele, la marca desaparece con él.

**Transiciones no válidas:** una afección no salta de leve a crítica ni de crítica a leve en un solo día; un colono muerto no recibe afecciones ni remedios; no se aplica un remedio a quien no tiene una afección que lo trate.

`[PREGUNTA: aplicada la recomendada: se avanza un solo escalón por día, así que una afección tarda al menos dos días en pasar de leve a crítica; alternativa: permitir saltos con sorteo propio]`
### Interacción con otros sistemas
Todo cambio de estado ajeno va por comando; Salud solo escribe lo suyo (afecciones y marcas de cuarentena).

| Sistema | Entra a Salud | Sale de Salud | Dueño de la interfaz |
|---|---|---|---|
| `colonos/ciclo-de-vida` | Colono muerto o nacido (se descarta o se inicia la lista); si está vivo | Comando `lifecycle.die(colono, causa)` con la causa de la afección | Ciclo de vida (el comando y las causas). Retira `riesgo_extra_anual` |
| `colonos/atributos-y-habilidades` | Salud efectiva por colono (F1) | Nada | Atributos |
| `colonos/necesidades` | Comida, agua y calor sin cubrir hoy (factor de riesgo); el servicio de remedio usa su mecanismo | El servicio `remedy` (una operación indivisible de recursos) | Necesidades (el mecanismo de servicio) |
| `colonos/trabajo` | Horas trabajadas el día anterior y el puesto (riesgo del puesto) | Factor de rendimiento por colono (`health_work_factor`, 0 a 1) | Salud publica; trabajo lo multiplica |
| `construccion/edificios` | Ocupación y plazas de cada vivienda; tipo de edificio (letrina); si un edificio existe | Nada (la marca de cuarentena es de Salud, referida por ID de edificio) | Edificios publica; Salud lee |
| `produccion/zonas` | Zonas urbanas y sus edificios | Marca de cuarentena de una zona | Zonas |
| `mundo/clima` | El frío del día (ya recogido en el calor de necesidades) | Nada | Clima |
| Humo y polvo locales (D32) | Condición local del lugar de trabajo | Nada | **Sin dueño aún** (contrato provisional) |
| `produccion/procesos-y-subproductos`, `recoleccion` | Remedio preparado a partir de plantas | Nada | Procesos (la receta del remedio) |
| `produccion/recursos-y-materiales`, `logistica/almacenamiento` | Existencias de `remedy` | Consumo por el servicio | Recursos y almacenamiento |
| `colonos/transporte` | Dónde está el colono (para el contagio por convivencia) | Los contagiosos en cuarentena no salen | Transporte |
| `avisos` | El número de afectados simultáneos hoy | Un aviso informativo de brote al superar un umbral (estado actual, no predicción) | Avisos |
| `colonos/animo` (sin especificar) | Ánimo por colono (hoy 1) | La afección resta ánimo (hoy 0) | Ánimo |
| `interfaz` | Nada | Estado de cada colono, afecciones y marcas de cuarentena | Salud publica; interfaz lee |
| Mods (`ModApi`) | Afecciones nuevas en datos; comandos de mod | Ninguno directo: un mod emite comandos, no escribe estado | ModApi |

**Qué avanza cuándo:** todo por día (fase 3, tras necesidades). El comando de cuarentena del jugador se aplica en la fase 1. Nada avanza por tick.

`[PREGUNTA: aplicada la recomendada: el aviso de brote se mantiene (umbral en data/, propuesta 20 % de la colonia afectada a la vez) porque dice el estado de hoy; alternativa: sin aviso, solo iconos]`

## Fórmulas
**F1. Aparición de una afección (por colono y día).**

La fórmula `p_aparicion` se define como:

`p_aparicion = clamp(p_base_a × Π_f F_f ^ w_a,f , 0, p_max_a)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `p_base_a` | real | 0–0,05 | 1/día | data/ | Probabilidad diaria sin ningún factor de riesgo |
| `F_f` | real | ≥ 0,1 | — | calculado (F2) | Factor de riesgo f (Salud, hacinamiento, higiene, aire, dieta, frío, ánimo); 1 es neutro |
| `w_a,f` | entero | 0–2 | — | data/ | Cuánto pesa el factor f en la afección a (0 no la afecta). Entero para que el producto sea exacto (ADR-0004) |
| `p_max_a` | real | 0–0,2 | 1/día | data/ | Tope: ningún montón de factores supera esto |

**Rango de salida:** de 0 a `p_max_a`. Con todos los factores neutros vale `p_base_a`. No hay división por cero; un `F_f` no pasa de su tope.
**Ejemplo:** fiebre infecciosa, `p_base` 0,001, hacinamiento F = 2,25 con peso 1 y Salud F = 1: `p = 0,001 × 2,25 = 0,00225` (un caso cada 22 días en una colonia de 20).

**F2. Factores de riesgo.**

La fórmula `F_f` se define, para cada factor, como:

`F_salud = factor_salud` (el de ciclo de vida, F2: no se duplica)
`F_hacinamiento = 1 + k_hac × max(0, (m2_min − m2_colono) / m2_min)`
`F_higiene = 1 − r_letrina × cobertura`
`F_aire = 1 + k_aire × aire_local`
`F_dieta = 1 + k_dieta × (100 − nivel_comida) / 100`
`F_frio = 1 + k_frio × (100 − nivel_calor) / 100`
`F_animo = 1` (hasta que exista `colonos/animo`)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `m2_colono` | real | ≥ 0 | m² | calculado | Superficie de la vivienda dividida entre sus ocupantes (edificios) |
| `m2_min` | real | 2–20 | m² | data/ | Superficie por colono por debajo de la cual hay hacinamiento |
| `cobertura` | real | 0–1 | — | calculado | Plazas de letrina al alcance del colono entre los colonos de su zona, con tope 1 |
| `r_letrina` | real | 0–0,9 | — | data/ | Reducción máxima del riesgo con cobertura total |
| `aire_local` | real | 0–1 | — | provisional (sin dueño) | Humo y polvo del lugar de trabajo (D32) |
| `nivel_comida`, `nivel_calor` | real | 0–100 | — | necesidades | Nivel de hoy del colono |
| `k_hac`, `k_aire`, `k_dieta`, `k_frio` | real | 0–5 | — | data/ | Cuánto sube cada factor su riesgo en el peor caso |

**Rango de salida:** cada factor va de `1 − r_letrina` a `1 + k`; el producto de F1 se acota con `p_max_a`. **Ejemplo:** 3 m² por colono con `m2_min` 8 y `k_hac` 2: `F = 1 + 2 × 0,625 = 2,25`.

**F3. Accidente laboral.**

La fórmula `p_accidente` se define como:

`p_accidente = clamp(riesgo_puesto_h × horas_trabajadas, 0, p_max_a)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `riesgo_puesto_h` | real | 0–0,01 | 1/hora | data/ | Riesgo por hora del tipo de puesto (tala, minería, forja, campo…) |
| `horas_trabajadas` | real | 0–`jornada_max_h` | h | trabajo | Horas del colono el día anterior |

**Rango de salida:** de 0 a `p_max_a`. **Ejemplo:** tala 0,0002/h × 8 h = 0,0016 (un accidente cada ~625 días de un leñador). Los accidentes no llevan factores de dieta ni de higiene: dependen del trabajo. `[PREGUNTA: aplicada la recomendada: cada tipo de puesto declara su `riesgo_puesto_h` y su dueño es `construccion/edificios`; alternativa: `colonos/trabajo`]`

**F4. Evolución diaria.**

La fórmula `p_evolucion` se define como:

`p_curar = min(1, p_curar_a,g × m_curar)`; `p_empeorar = min(1 − p_curar, p_empeorar_a,g × m_empeorar)`; `p_persistir = 1 − p_curar − p_empeorar`
`p_morir = p_morir_a × m_morir` (solo en gravedad crítica)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `p_curar_a,g`, `p_empeorar_a,g` | real | 0–1 | 1/día | data/ | Por afección y gravedad |
| `p_morir_a` | real | 0–0,5 | 1/día | data/ | Solo en gravedad crítica |
| `m_curar` | real | 1–5 | — | data/ | Multiplicador del remedio sobre curar (1 sin remedio) |
| `m_empeorar`, `m_morir` | real | 0–1 | — | data/ | Multiplicadores del remedio sobre empeorar y morir (1 sin remedio) |

**Rango de salida:** las tres probabilidades suman 1. **Ejemplo:** grave, `p_curar` 0,10, `p_empeorar` 0,10; con remedio `m_curar` 2 y `m_empeorar` 0,5: curar 0,20, empeorar 0,05, persistir 0,75.

**F5. Contagio.**

La fórmula `p_contagio` se define como:

`p_contagio = clamp(β_a × F_higiene × F_salud × Σ_c (horas_compartidas_c / 24), 0, p_cont_max_a)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `β_a` | real | 0–0,5 | 1/día | data/ | Contagiosidad de la afección por contagioso y día completo en el mismo sitio |
| `horas_compartidas_c` | real | 0–24 | h | calculado | Horas del día que el sano y el contagioso c estuvieron en el mismo edificio (vivienda o puesto) |
| `p_cont_max_a` | real | 0–1 | 1/día | data/ | Tope |

**Rango de salida:** de 0 a `p_cont_max_a`; sin contagiosos vale 0. **Ejemplo:** `β` 0,05, dos contagiosos en casa 14 h cada uno, F = 1: `p = 0,05 × (14/24 + 14/24) = 0,058`. En cuarentena, la suma solo cuenta a los de su edificio.

**F6. Rendimiento.**

La fórmula `health_work_factor` se define como:

`health_work_factor = min_a ( factor_trabajo_a,g )` (1 sin afecciones)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `factor_trabajo_a,g` | real | 0–1 | — | data/ | Factor de rendimiento de la afección a en la gravedad g (0 en crítica) |

**Rango de salida:** 0 a 1; el mínimo, no el producto, para que acumular afecciones no hunda a un colono más que su peor afección. **Ejemplo:** fiebre grave (0,4) y herida leve (0,8): 0,4.

`[PREGUNTA: aplicada la recomendada: pesos enteros 0–2 por afección y factor, producto de factores; alternativa: sumar los excesos en vez de multiplicar]`
`[PREGUNTA: aplicada la recomendada: F6 toma el mínimo; alternativa: el producto]`

## Casos límite
- **Si el colono ya tiene `afecciones_max` afecciones:** no se sortean apariciones ni contagios para él ese día. No se sustituye ninguna.
- **Si el colono ya tiene esa afección:** no puede contraerla otra vez; una instancia por tipo.
- **Si dos colonos se contagian el mismo día entre sí:** todos los sorteos del día usan el estado del inicio del día (contagiosos, convivientes, remedios); los cambios se aplican después, así que el orden de recorrido no influye en el resultado. Un colono que se contagia hoy contagia desde mañana.
- **Si un colono muere el mismo día que enferma o empeora:** la muerte (comando de la fase 1 del paso siguiente) descarta su lista; lo sorteado ese día no se aplica. Si muere de una causa de otro sistema, no se cuenta como muerte por afección.
- **Si dos afecciones empatan en gravedad:** manda la de menor ID de texto para el estado visible; el rendimiento usa el mínimo de todas.
- **Si no hay remedio en las existencias o el colono no llega a tiempo:** no hay efecto (`m = 1`) y no se consume nada. El colono lo reintenta el día siguiente.
- **Si el colono pide remedio sin una afección tratable:** no lo pide; el servicio solo se solicita con una afección tratable.
- **Si se marca en cuarentena un edificio sin contagiosos:** queda marcado y sin efecto hasta que lo haya.
- **Si un edificio está marcado por sí mismo y por su zona:** basta una marca (O). Quitar una no libera mientras quede la otra.
- **Si el colono no tiene vivienda (campamento):** `m2_colono` toma `m2_colono_campamento` de datos (propuesta 1,5 m²: duermen al raso, es el peor hacinamiento posible al principio). `[PREGUNTA: aplicada la recomendada: valor propio en data/; alternativa: sin hacinamiento en el campamento]`
- **Si no hay letrinas en la zona:** `cobertura` 0 y `F_higiene` 1: la ausencia no penaliza, la presencia reduce. `p_base` ya cuenta la falta de letrina.
- **Si `Salud efectiva` está en el extremo:** `F_salud` se acota por sus topes (los de ciclo de vida).
- **Si el colono no ha trabajado:** `horas_trabajadas` 0, sin accidente. Los niños y ancianos con capacidad laboral 0 no sufren accidentes de puesto.
- **Si la población viva es menor que `brote_min_colonos`:** no hay aviso de brote (con 3 colonos, un enfermo ya es el 33 %).
- **Si un mod declara una afección con pesos fuera de 0–2, probabilidades fuera de rango o un ID repetido:** se rechaza al cargar y se avisa con el motivo (validación al arrancar, ADR-0007).
- **Si todos los colonos mueren por afecciones:** la colonia se extingue (C17 de ciclo de vida); no hay nada especial.
- **Si nace un hijo:** sin afecciones. Una gestante enferma no cambia la gestación en el Vertical slice (sin interacción). `[PREGUNTA: aplicada la recomendada: sin interacción; alternativa: afecciones que afectan al parto]`

## Dependencias
| Sistema | Tipo | Interfaz de datos | ¿Lo lista ya su especificación? |
|---|---|---|---|
| `colonos/ciclo-de-vida` | Fuerte | Salud emite `lifecycle.die` con causa; ciclo de vida avisa de muerte y nacimiento | Sí (retirada de `riesgo_extra_anual`: propagar) |
| `colonos/atributos-y-habilidades` | Fuerte | Salud efectiva por colono | Sí |
| `colonos/necesidades` | Fuerte | Niveles de comida, agua y calor; mecanismo de servicio de remedio | Sí (falta el servicio `remedy`: propagar) |
| `colonos/trabajo` | Fuerte | Horas y puesto; `health_work_factor` | Sí (una mención; falta el factor: propagar) |
| `construccion/edificios` | Débil | Ocupación, superficie, plazas, letrina | Sí |
| `produccion/zonas` | Débil | Zonas urbanas y sus edificios (marca de cuarentena) | No: propagar |
| `mundo/clima` | Débil | El frío (a través de necesidades); humo y polvo locales | Sí |
| `produccion/procesos-y-subproductos`, `recoleccion` | Débil | Remedio a partir de plantas | No: propagar |
| `produccion/recursos-y-materiales`, `logistica/almacenamiento` | Débil | Recurso `remedy` y sus existencias | No: propagar |
| `colonos/transporte` | Débil | Posición y convivencia; los contagiosos en cuarentena no salen | No: propagar |
| `interfaz/avisos` | Débil | Aviso de brote (estado actual) | Sí |
| `colonos/ocio` | Débil | Un enfermo no sale de ocio (contratos de tiempo libre) | Sí |
| `ecologia/vegetacion` | Débil | Plantas medicinales como especies recolectables | Sí |
| `produccion/mineria` | Débil | Riesgo de puesto y polvo (accidente, aire) | Sí |
| `colonos/animo` | Débil, sin especificar | Ánimo por colono; la afección lo resta | No existe |
| `colonos/nutricion` | Débil, sin especificar | Variedad de la dieta como factor | No existe |

**Fuera de esta especificación (futuras):** enfermería, hospital, quirófano y médico (Alpha y Visión completa); enfermedades crónicas y por carencia; herbario escrito; expediciones y plantas traídas de fuera (D22).

## Parámetros (van a data/)
**Generales** (`data/settlers/health/`, claves en inglés):

| Parámetro | Inicial | Rango seguro | Si es muy alto | Si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `max_active_conditions` | 3 | 1–6 | Un colono se acumula de males y rinde siempre mal | Una herida impide caer enfermo | F1 |
| `crowding_min_area_per_settler_m2` | 8 | 2–20 | Casi todos hacinados | Nunca hay hacinamiento | F2 |
| `camp_area_per_settler_m2` | 1,5 | 0,5–8 | El campamento no pesa | El campamento enferma a todos | F2 |
| `crowding_risk_gain` (`k_hac`) | 2 | 0–5 | El hacinamiento domina | Irrelevante | F2 |
| `latrine_risk_reduction` (`r_letrina`) | 0,3 | 0–0,9 | La letrina lo cura todo | La letrina no importa | F2, F5 |
| `latrine_reach_m` | 80 | 20–300 | Una letrina cubre media colonia | Hay que ponerlas en cada casa | F2 |
| `air_risk_gain` (`k_aire`) | 2 | 0–5 | El humo domina | La industria sale gratis | F2 |
| `diet_risk_gain` (`k_dieta`) | 1 | 0–5 | La dieta decide quién enferma | Irrelevante | F2, necesidades |
| `cold_risk_gain` (`k_frio`) | 1 | 0–5 | El invierno enferma a todos | Irrelevante | F2, clima |
| `days_untreated_to_critical` | 5 | 2–30 | Nunca se complica | Todo grave pasa a crítico | Regla 5 |
| `outbreak_alert_fraction` | 0,2 | 0,05–0,5 | El aviso llega tarde | Avisa con cualquier caso | Avisos |
| `outbreak_min_settlers` | 5 | 2–20 | Casi nunca avisa | Avisa con 2 enfermos | Avisos |

**Por afección** (`conditions.jsonc`, IDs de texto estables; probabilidades por día; «curar / empeorar» por gravedad leve, grave y crítica):

| ID | Vía | Base o riesgo | Pesos (sal, hac, hig, aire, dieta, frío) | β | Curar / empeorar | Morir (crítica) | Factor de trabajo (L, G, C) |
|---|---|---|---|---|---|---|---|
| `wound` | accidente | 0,0001–0,0003/h según el puesto | — | — | 0,25 / 0,02 · 0,10 / 0,10 · 0,05 / — | 0,05 | 0,8 · 0,5 · 0 |
| `burn` | accidente | 0,0003/h en forja y horno | — | — | 0,20 / 0,03 · 0,08 / 0,10 · 0,04 / — | 0,06 | 0,8 · 0,4 · 0 |
| `fracture` | accidente | 0,00015/h en obras y minería | — | — | 0,10 / 0,05 · 0,07 / 0,05 · 0,03 / — | 0,03 | 0,6 · 0,3 · 0 |
| `gastrointestinal_infection` | higiene y comida | 0,002 | 1, 1, 2, 0, 1, 0 | no | 0,30 / 0,05 · 0,15 / 0,15 · 0,06 / — | 0,06 | 0,7 · 0,4 · 0 |
| `infectious_fever` | contagiosa | 0,001 | 1, 1, 1, 0, 1, 1 | 0,05 | 0,25 / 0,05 · 0,12 / 0,12 · 0,05 / — | 0,07 | 0,6 · 0,4 · 0 |
| `respiratory_disease` | contagiosa, ambiental | 0,001 | 1, 1, 0, 2, 0, 1 | 0,04 | 0,30 / 0,04 · 0,15 / 0,10 · 0,06 / — | 0,04 | 0,7 · 0,5 · 0 |

**Multiplicadores del remedio por afección:** curar ×2, empeorar ×0,5, morir ×0,5 (iguales para las seis en el Vertical slice, salvo calibración).

**De otros dueños, enlazados y no duplicados:** `factor_salud` (ciclo de vida: `health_reference_points`, `health_risk_slope`, `health_factor_min` y `health_factor_max`), `jornada_max_h` (trabajo y necesidades) y la cantidad por dosis del remedio (recursos y necesidades).

`[PREGUNTA: aplicada la recomendada: todas las probabilidades son propuestas sin calibrar; se miden en el soak antes de fijar. Cuando haya SimCli, la distancia entre vivir bien y enfermar se fija con el soak (como la P2 de mortalidad)]`

## Requisitos visuales y sonoros
Mientras se use greybox y Kenney, esto describe qué debe leerse, no el arte final.
- Un **icono sobre el colono** (y sobre su vivienda, para leerlo a distancia) cuando tiene una afección: forma distinta para herido y para enfermo, y la gravedad por tamaño o relleno; nunca solo por color. Sin destellos por encima del límite de accesibilidad (WCAG, el del ciclo de luz).
- **Animación del colono:** cojera o tos en leve y grave; en crítica descansa tumbado en su vivienda.
- **Cuarentena:** el edificio o la zona marcados llevan un borde o una cinta visible y se distinguen del resto en la capa de información de salud.
- **Letrina:** edificio legible a distancia; su alcance se muestra en la capa de higiene mientras se coloca o se selecciona.
- **Remedio:** las existencias se ven como un montón en su almacén (cualquier cantidad suelta forma montón).
- **Sonido:** tos y quejido bajos, cerca del colono; el aviso de brote suena como un aviso informativo, sin urgencia falsa. Nada suena por una predicción.
- **Datos que necesita la vista:** por colono, el estado derivado (sano, herido, enfermo) y su peor gravedad; por edificio y zona, si está en cuarentena; los contagiosos para la capa; el número de afectados.
- **Render:** solo los colonos con afección dibujan icono, como instancias agrupadas; a 500 colonos con un 20 % de afectados son 100 iconos. Coste sin medir (→ ADR).

## Requisitos de interfaz
- **Panel del colono, sección Salud:** sus afecciones activas con gravedad y días, el remedio recibido y, si murió, la causa.
- **Capa de información «Salud»:** iconos de afectados, la cuarentena y la cobertura de letrinas.
- **Panel de la colonia:** enfermos hoy, porcentaje de afectados y muertes por causa (dato pasado). Nunca una esperanza de vida proyectada (regla 25 de ciclo de vida).
- **Acciones del jugador:** marcar o desmarcar cuarentena sobre un edificio o una zona, con ratón y con teclado. No hay acciones sobre colonos individuales.
- **Aviso de brote** (informativo, estado actual) al superar `outbreak_alert_fraction`.
- 📌 Interfaz: el ux-designer debe especificar las pantallas en `docs/10-sistemas/interfaz/` antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| `colonos/ciclo-de-vida` | Reglas 8, 9 y 17; F2 (`factor_salud`); comando `lifecycle.die` con causa | Reglas, Fórmulas |
| `colonos/atributos-y-habilidades` | Salud efectiva (F1) | Fórmulas |
| `colonos/necesidades` | Niveles de comida, agua y calor; mecanismo de servicio (TR-nec-005) | Reglas, Fórmulas |
| `colonos/trabajo` | Horas trabajadas, puesto y `jornada_max_h` | Reglas, Parámetros |
| `construccion/edificios` | Superficie, plazas y ocupación (regla 9) | Reglas |
| `interfaz/avisos` | Aviso informativo de brote | Reglas |
| `partida/tiempo` | Fase 3 y día | Reglas |

## Pendiente de arquitectura (→ ADR)
1. Coste por día: N colonos × afecciones y el contagio por edificio; hace falta un índice de convivientes por edificio, a 500 colonos.
2. Orden en la fase 3: salud tras necesidades; añadirlo al orden declarado en ADR-0002.
3. Estado del inicio del día: sortear con una foto del estado y aplicar después (determinismo del recorrido).
4. Propósitos de azar `health.*` en el registro de ADR-0005.
5. Guardado (ADR-0012): afecciones activas, remedio y cuarentenas; afecciones de mods.
6. Esquema de `conditions.jsonc`: pesos enteros 0–2 y validación al arrancar; los mods añaden afecciones.
7. Aritmética exacta de probabilidades pequeñas y del producto con exponente entero (ADR-0004).
8. Comando `health.set_quarantine`: origen jugador, orden y registro (ADR-0003).
9. Render de iconos por instancias y coste con 500 colonos.

## Preguntas abiertas
Todas con la opción recomendada ya aplicada en el texto.
1. **Visión general:** en el Vertical slice no hay médico y los remedios se aplican solos. Alternativas: (b) un colono médico desde el Vertical slice; (c) el jugador reparte los remedios.
2. **Reglas, regla 8:** un recurso genérico `remedy`, que `produccion/recursos-y-materiales` (aprobada) aún no tiene y exige propagación. Alternativas: (b) reutilizar un recurso existente; (c) un remedio por afección.
3. **Reglas (final):** contratos provisionales con humo y polvo (sin dueño), hacinamiento y letrina (edificios) y el factor de rendimiento que lee trabajo; se confirman al propagar.
4. **Estados y transiciones:** un solo escalón de gravedad por día. Alternativa: permitir saltos con sorteo propio.
5. **Interacción:** aviso de brote informativo con umbral en datos (20 %). Alternativa: sin aviso, solo iconos.
6. **Fórmulas, F1:** pesos enteros 0–2 por afección y factor, y producto de factores. Alternativa: sumar los excesos.
7. **Fórmulas, F6:** el rendimiento toma el mínimo de las afecciones. Alternativa: el producto.
8. **Casos límite:** superficie propia para el campamento (`camp_area_per_settler_m2`). Alternativa: sin hacinamiento en el campamento.
9. **Casos límite:** una gestante enferma no cambia la gestación. Alternativa: afecciones que afectan al parto.
10. **Parámetros:** todas las probabilidades son propuestas sin calibrar; se miden en el soak antes de fijar.
11. **Fórmulas, F3 y Parámetros:** `riesgo_puesto_h` lo declara cada tipo de puesto. Dueño recomendado: edificios (alternativa: trabajo).
