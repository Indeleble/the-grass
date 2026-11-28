---
titulo: Propuesta del modelo de zonas urbanas, zonas de explotación y trabajadores
sistema: produccion/zonas
estado: borrador
fecha: 2026-11-27
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/produccion/zonas/especificacion.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/10-sistemas/construccion/obras/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/logistica/almacenamiento/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/colonos/trabajo/especificacion.md
  - docs/10-sistemas/construccion/edificios/especificacion.md
  - docs/10-sistemas/produccion/recoleccion/especificacion.md
  - docs/10-sistemas/produccion/mineria/especificacion.md
  - docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md
  - docs/10-sistemas/partida/inicio-y-fin/README.md
  - docs/10-sistemas/mapa-de-sistemas.md
---

# Propuesta: zonas urbanas, zonas de explotación y trabajadores

## Decisiones del usuario (2026-11-27)
Mandan sobre el resto del documento donde lo contradigan.
- **Pilares:** el pilar 2 y el anti-pilar pasan a «sin microgestión **obligatoria**» (§4.7 y §4.8). La descripción del juego no se toca.
- **Preguntas 1–19:** las recomendadas, salvo:
  - **7.** Un genérico sin zona de explotación, o con la explotación agotada, entra en estado de **ocio**: no tiene nada que hacer, pero **no se desasigna** de su puesto. El juego **avisa** de que un edificio no tiene zona de explotación o de que se ha acabado (aviso de estado, nunca predicción; propuesta a `interfaz/avisos`).
  - **10.** Las zonas de explotación **no se solapan nunca**.
  - **12.** Una zona de explotación se asigna **siempre a mano**, a **edificios de trabajadores** (no a la zona urbana entera). Excepción: el botón «crear zona» del edificio de trabajadores crea una zona de explotación ya asignada a ese edificio; aun así se pueden quitar o añadir otros edificios a esa zona.
  - **13.** Si el aforo no alcanza: por prioridad y, en empate, el proceso; pero **siempre queda como mínimo 1 genérico**.
  - **14.** El Bosque de difuntos es un **tercer tipo de zona** (ni urbana ni de explotación).
- **Minería:** las 25 preguntas, las recomendadas (M5: edificio de trabajadores en zona urbana de dominio minería).

### Segunda ronda (usuario, 2026-11-28)
Las recomendadas en las 16 preguntas que dejaron la aplicación al modelo, salvo:
- **Q1. Los genéricos solo hacen la tarea genérica de su dominio**; no se reparten entre edificios ni los llenan. Ejemplo: en una zona de madera el genérico es leñador y va a las zonas de tala. Los demás edificios (aserradero, cabaña de transporte…) solo tienen a sus trabajadores específicos.
- **Q3.** El Bosque de difuntos **no solapa ninguna zona**.
- **Q5. El ocio es un sistema propio y completo** (`colonos/ocio`), con **ocio general** y **ocio laboral**: se tiene que ver a los colonos hacer cosas (plantar, esculpir, pasear, ir a zonas de ocio…). **En el MVP solo pasean:** un algoritmo los hace pasear hasta que tienen que cubrir una necesidad o cumplir su trabajo.
- **Q6.** Un genérico en ocio **no** cambia de puesto.
- Resto, las recomendadas: Q2 el campamento cuenta como edificio de trabajadores con asignación manual y botón «crear zona»; Q4 un aviso con dos motivos (sin zona de explotación, agotada), informativo, sin pausa, agrupado por día; Q7 hay aprendices entre los genéricos; Q8 el mínimo de 1 genérico se respeta también con lo manual; Q9 «crear zona» abre la herramienta con tipo y edificio fijados y el jugador dibuja; Q10 el viaje al comedor no cuenta como horas del puesto (franja de comida); Q11 un tipo de explotación `extraccion` con casillas por material; Q12 el contenido de la zona de extracción se recuenta al empezar cada franja y al cambiar la zona; Q13 sin sitio en el Bosque, el árbol queda pendiente; Q14 con varios Bosques, la mejor celda de todos; Q15 la puerta no deja pasar el agua; Q16 la descripción del juego cambia al texto de §4.8.
- **Aplicado a los aprobados el 2026-11-27** (commits 6c61bd4 zonas, 667ba88 necesidades, 06883a0 obras, b08bf03 almacenamiento y recursos, ea3889d avisos, a67630c pilares, 83c835f atributos). Informe: `production/informes/cambios-de-diseno/impacto-2026-11-27-modelo-de-trabajo.md`. Preguntas que ha abierto la aplicación: P-A, P-B y P-C en la especificación de zonas, «Por confirmar».

## Resumen

Esta propuesta formaliza el modelo de trabajo que decidió el usuario el 2026-11-27 y no lo reabre. **No edita ninguna especificación**: dice qué habría que cambiar en las aprobadas (sección 4, por `/propagate-design-change` en la sesión principal) y en los borradores (sección 5).

En una frase: el jugador dibuja **zonas urbanas** (donde están los edificios, las subzonas y las pilas) y **zonas de explotación** (donde se tala, se recolecta, se cultiva o se pica), que son otra capa sobre el mapa. El **edificio de trabajadores** de una zona urbana da su **aforo**, y los **edificios de proceso** se llevan parte de ese aforo con sus propios puestos. El resto son **genéricos del dominio** de la zona urbana (leñadores en una zona de madera, mineros en una de minería), que trabajan en las zonas de explotación asignadas a ella. Al principio, el **campamento** da genéricos que hacen de todo. La asignación es **automática**, pero el jugador puede fijar cupos y colonos a mano si quiere.

**Marcas.** `(U)`: decidido por el usuario el 2026-11-27; aquí no se reabre. `(P)`: propuesta de este documento, para revisar con atención. `[PREGUNTA n]`: hueco que el modelo no cierra; todas están en la sección 3 con sus opciones y la recomendada, y se repiten en «Preguntas abiertas».

## Origen

- **Decisión del usuario (2026-11-27)**, modelo B (memoria de la principal, «Modelo de zonas y trabajadores»): dos clases de zona; el edificio de trabajadores da el aforo y sirve de comedor en la jornada; los edificios de proceso descuentan sus puestos del aforo; los genéricos son del dominio de la zona urbana; el campamento da genéricos para todo; asignación automática con asignación manual opcional.
- Descripción §4 («Zonas y producción»; «El tamaño condiciona la capacidad de trabajo»), §3 («los colonos se asignan a los puestos»), §6 («trabaja en los puestos que generan las zonas. Se asigna automáticamente al puesto que mejor encaja»), §7 (progreso por dominios).
- Pilares 2, 3 y 5 y el principio transversal (estado, no predicción).
- `produccion/zonas` (aprobada), reglas 1, 2, 6 a 10, 12 y 13 y F1; `colonos/trabajo` (borrador), reglas 3, 4, 10 a 14 y F5; `produccion/recoleccion` y `produccion/mineria` (borradores), áreas como subzonas; `colonos/ciclo-de-vida` (borrador), regla 19 y requisito 20 (zona Bosque de difuntos).

**Tensión con lo aprobado que esta propuesta hace explícita.** La asignación manual opcional choca con el texto de tres documentos aprobados o del usuario: la descripción §6 y §9 («El jugador no microgestiona colonos individuales»), el pilar 2 («No cumple: […] reasignarlo a mano a su tarea preferida»; «(P) Una orden sobre un colono concreto es excepcional») y la regla 13 de zonas. El usuario ya la ha decidido. Aquí se propone el texto nuevo («sin microgestión **obligatoria**»); la descripción solo la edita la principal, y solo si el usuario lo pide (sección 4.8).

---

## 1. El modelo, como reglas

### A. Dos clases de zona

**M1. Zona urbana** (U). Es la zona de la especificación aprobada de `produccion/zonas`, que sigue siendo un **contenedor**: celdas contiguas de 4 vecinos al delimitar, nombre, panel y etiqueta. En ella van los **edificios**, las **subzonas** (pilas y las demás superficies exteriores con función) y los **almacenamientos locales**. Una celda pertenece como mucho a **una** zona urbana (zonas, regla 1, sin cambios).

**M2. Dominio de una zona urbana** (U; cambia zonas, regla 2). La etiqueta de tipo de una zona urbana pasa a ser su **dominio** cuando es un dominio productivo de `data/` (MVP, P: `madera`, `recoleccion`, `mineria`, `construccion`, `logistica`; con sus sistemas, `agricultura` y los demás dominios tecnológicos). Las etiquetas actuales que no son dominios (`vivienda`, `almacenamiento`, `social`, `generica`) se conservan como zonas urbanas **sin dominio**. El dominio **sí tiene efecto en la simulación**: fija qué hacen sus genéricos (M8) y qué zonas de explotación se le pueden asignar (M12). Un mod puede añadir dominios.

**M3. Zona de explotación** (U). Marca **dónde se trabaja** el mundo: tala, recolección, extracción (cantera), cultivo… Es **otra capa**:
- Una celda puede estar a la vez en una zona urbana y en una zona de explotación.
- No lleva edificios, subzonas ni pilas, y **no cubre** las celdas de edificios ni de pilas: esas celdas no cuentan para ella mientras haya allí un edificio o una pila (cómo exactamente: `[PREGUNTA 11]`).
- Tiene un **tipo de explotación** de `data/` (MVP, P: `tala`, `recoleccion`, `extraccion`; con agricultura, `cultivo`), que declara su dominio, sus procesos (talar; recoger frutos; picar roca y cavar arcilla, grava y arena…), sus casillas activables (como hoy las áreas de recolección y de extracción), su `m2_por_trabajador` y cómo se cuenta su contenido (M11).
- Se delimita, amplía, reduce y borra con comandos, como una zona (contigüidad de 4 vecinos al delimitar o ampliar; reducirla puede dejarla en trozos). No tiene obra de preparación ni coste: es una condición (pilar 2).
- **Solape entre zonas de explotación:** `[PREGUNTA 10]`.
- **Sin restricción física propia** (principio transversal): puede tener agua, pendiente, cauce o caminos. Lo que no se pueda hacer allí lo decide la física de cada proceso (planta bajo agua profunda, celda Bajo agua…).

**M4. Las áreas pasan a ser zonas de explotación** (P; consecuencia del modelo). El `area_recoleccion` de recolección y el `area_extraccion` de minería dejan de ser subzonas de una zona urbana y pasan a ser zonas de explotación de tipo `tala`/`recoleccion` y `extraccion`. Ya no tienen que estar dentro de la zona urbana: pueden estar lejos, y lo que cuesta la distancia es el viaje (transporte), no una regla.

### B. Edificios: aforo y descuento

**M5. Edificio de trabajadores** (U). Es el `edificio_de_trabajadores` de `construccion/edificios`. Cuando es **funcional** (terminado y no Anegado), da a su zona urbana un **aforo**: el número total de trabajadores, genéricos y no genéricos, que la zona puede emplear (FM1, que es la F1 actual de zonas con otro nombre). Varios edificios de trabajadores suman. El aforo se sube **construyendo otro** o ampliándolo (ampliar: `[PREGUNTA 18]`).

**M6. Edificio de trabajadores como comedor** (U). Es donde comen sus trabajadores **durante la jornada**: la comida de la franja de servicio que cae entre dos franjas de trabajo (con el horario de necesidades, `mediodia`, 12:00–13:30). El resto de las comidas (`manana`, `cena`) siguen en el hogar o en la fuente más cercana, como hoy. De dónde sale la comida que se come allí: `[PREGUNTA 9]`. Un colono come en el edificio de trabajadores **de la zona urbana de su puesto**; si hay varios, en el más cercano a su sitio de trabajo (empate: menor identificador).

**M7. Edificio de proceso** (U). Un edificio con un proceso propio (serrería, horno, taller…; los define `produccion/procesos-y-subproductos`) declara en `data/` sus **puestos de proceso** (FM2). Esos puestos **se descuentan del aforo** de su zona urbana: no lo suben. Sin edificio de trabajadores no hay aforo, así que un edificio de proceso solo no emplea a nadie (estado *Sin aforo*). Lo mismo vale para una subzona de proceso exterior (una mesa de corte), si su dueño le da puestos (requisito a procesos, sección 5).

**M8. Genéricos** (U). En una zona urbana con dominio, **genéricos = aforo − puestos de proceso ocupados** (FM3). Ejemplo del usuario: zona de madera con una caseta de 10 → 10 leñadores; con una serrería de 2 puestos ocupados → 8 leñadores y 2 serradores.
- Un genérico **no** es un comodín: hace el trabajo del **dominio** de su zona urbana (U). Caseta en zona de madera → leñadores; en zona de minería → mineros; en zona de construcción → constructores (`[PREGUNTA 1]`); en zona de logística → porteadores (`[PREGUNTA 2]`).
- Los genéricos **trabajan en las zonas de explotación asignadas** a su zona urbana (U). Sin zona de explotación asignada, `[PREGUNTA 7]`.
- Cada puesto genérico conserva la **categoría de habilidad y los atributos de su proceso** (talar: Madera; picar roca: Minería…). El dominio agrupa procesos; la categoría es del puesto. Relación entre dominio y categoría: `[PREGUNTA 19]`.
- En una zona urbana **sin dominio**, un edificio de trabajadores da aforo solo a los puestos de proceso: `[PREGUNTA 15]`.

**M9. Cuando el aforo no alcanza** (P). Los puestos de proceso ocupados nunca suman más que el aforo: si una zona con aforo 10 tiene tres talleres de 4 puestos, solo 10 de los 12 pueden ocuparse. Quién se queda el aforo cuando no hay para todos, proceso o genérico: `[PREGUNTA 13]`. Un edificio de proceso de **otro dominio** dentro de la zona: `[PREGUNTA 4]`.

### C. Zonas de explotación: capacidad y reparto

**M10. Capacidad de una zona de explotación** (U). Es el número máximo de trabajadores que admite a la vez (FM4): el **menor** de dos límites,
- el de **tamaño**: `floor(superficie útil / m2_por_trabajador del tipo)`, con la superficie útil sin las celdas de edificios y pilas (M3), y
- el de **contenido**: lo que hay en ella para trabajar (M11).

**M11. Contenido** (P). Cada tipo de explotación declara cómo se cuenta:
- `tala`: plantas elegibles para talar (recolección, regla 4): un leñador por planta.
- `recoleccion`: plantas con fruta disponible (recolección, F1) × `recolectores_por_planta` (P: 1).
- `extraccion`: celdas elegibles (minería, regla 4) de los tipos activos, contando las reservadas por sus propios trabajadores (es la «demanda» de minería, regla 11).
- `cultivo`: lo declara agricultura (bancales y tareas de temporada).
- **Cuándo se cuenta** (P): al empezar cada franja de trabajo (dos veces al día con el horario de necesidades) y cuando cambia la zona (comando). Así la capacidad no sube y baja con cada árbol talado a media mañana (riesgo R4). Lo que se agota durante la franja deja al trabajador sin objetivo, y el proceso queda *Detenido por el productor* («nada que recoger/extraer»), como hoy.

**M12. Asignación de una zona de explotación a zonas urbanas** (U). Una zona de explotación se asigna a **una o varias** zonas urbanas **cuyo dominio la explota** (una de `tala` a zonas de `madera`; una de `extraccion` a zonas de `mineria`), o al campamento (M17). La explotan **todas las asignadas, sumando trabajadores**, hasta su capacidad. El reparto entre ellas es FM5. La asignación por defecto (automática) y su cambio manual: `[PREGUNTA 12]`.

**M13. Prioridad de una zona de explotación** (P). Cada zona de explotación tiene un nivel de prioridad (baja, normal, alta; normal por defecto), como una obra o un proceso. Es una condición (pilar 2) y ordena el reparto (FM5). Dentro de una zona de explotación con varios procesos (picar roca y cavar arcilla), el reparto entre procesos sigue siendo el de trabajo (su regla 4 y F5) con las prioridades por proceso.

**M14. Adónde va lo producido** (P; recoge la propuesta de recolección, regla 8, y minería, regla 9). Lo que produce un genérico nace donde se produce (montón o carga: recursos, regla 9) y su destino son los **almacenamientos locales de la zona urbana del trabajador**, no de la zona de explotación (que no tiene pilas). Si dos zonas urbanas explotan la misma zona de explotación, cada trabajador lleva lo suyo a su zona. La **parada por falta de hueco** (recolección, regla 9; minería, regla 10) se evalúa por zona urbana: los genéricos de una zona sin hueco paran y los de otra con hueco siguen. Quién acarrea: `[PREGUNTA 2]`.

### D. Asignación automática y manual

**M15. Asignación automática** (U). Por defecto, todo es automático: trabajo reparte el aforo, cubre los puestos de proceso y los genéricos con los colonos que mejor encajan (trabajo, reglas 8 a 13: idoneidad, prioridad, estabilidad, aprendices) y reparte los genéricos entre las zonas de explotación (FM5). El jugador no tiene que tocar nada para que la colonia trabaje (sin microgestión obligatoria).

**M16. Asignación manual** (U; cambia zonas, regla 13, y trabajo, regla 23). El jugador **puede**, si quiere, en el panel de una zona urbana, de un edificio o de una zona de explotación:
- **Cupos.** Fijar cuántos trabajadores van a un **edificio de proceso** (de 0 a sus puestos) o cuántos genéricos de una zona urbana van a cada **zona de explotación** asignada (de 0 a su capacidad). Un cupo no se cambia solo: se **recorta** a lo posible en cada momento (aforo, capacidad, colonos) **sin borrar** el valor, y vuelve a aplicarse entero cuando es posible. Lo que el cupo no cubre lo reparte la asignación automática.
- **Colonos concretos.** **Asignar** un colono a un destino (un edificio de proceso o una zona de explotación desde una zona urbana; un genérico de una zona urbana), **reasignarlo** a otro o **quitarlo**. Un colono asignado a mano queda **fijado**: la asignación automática no lo mueve (ni por cambio voluntario ni por graduación de aprendiz: `[PREGUNTA 6]`). Qué significa «quitar»: `[PREGUNTA 17]`.
- **Deshacer.** Cada cupo y cada fijación se pueden quitar; entonces vuelve la asignación automática en ese destino.

**M17. Prioridad de lo manual sobre lo automático** (U; orden P). En cada paso, trabajo aplica en este orden: (1) los **colonos fijados** (en el orden en que se fijaron, y después por identificador), (2) los **cupos** (por identificador de destino), (3) el **reparto automático** de lo que queda (FM5 y trabajo, regla 10). Lo manual nunca rompe un límite físico o de aforo: un colono fijado ocupa una plaza del aforo y de la capacidad, y si no cabe, `[PREGUNTA 5]`. Un colono fijado debe ser **asignable** (vivo y con edad de trabajar: ciclo de vida); la idoneidad mínima (trabajo, regla 9) **no** se le exige (P): es la decisión del jugador, y su eficiencia baja lo refleja.

**M18. Cambios forzados** (P; trabajo, regla 12). Si el destino de un colono fijado desaparece (se demuele el edificio, se borra la zona de explotación, se desasigna de su zona urbana), la fijación **se borra** y el colono vuelve a la asignación automática en ese mismo paso. Si el colono deja de ser asignable un tiempo (por ejemplo, enfermo), la fijación **se conserva** y vuelve a valer cuando pueda trabajar.

### E. Campamento

**M19. Campamento inicial** (U). El campamento de `partida/inicio-y-fin` (el punto del valle donde duermen los colonos al empezar: necesidades, regla 16) funciona como una **zona urbana implícita sin edificios** con:
- un **aforo** propio (FM6), sin edificio de trabajadores;
- **genéricos que hacen de todo**: los procesos de cualquier zona de explotación asignada al campamento, los puestos de obra y el acarreo (`[PREGUNTA 1]` y `[PREGUNTA 2]`); no ocupan puestos de edificios de proceso;
- el campamento como **comedor** de sus genéricos durante la jornada (M6) y la pila inicial de comida y leña como su almacenamiento local;
- se le pueden asignar zonas de explotación de cualquier tipo.
Cómo se pasa del campamento a zonas con dominio: `[PREGUNTA 3]`.

### F. Ritmo, determinismo y orden

**M20. Comandos.** Delimitar, ampliar, reducir o borrar una zona de explotación; asignarla o desasignarla; cambiar el dominio de una zona urbana (`[PREGUNTA 16]`); fijar o quitar un cupo, una fijación o una exclusión: todo es un **comando** emitido en el paso *k* y aplicado en la fase 1 del paso *k* + 1, en el orden total de `partida/tiempo`. Un comando que ya no es posible al aplicarse se rechaza sin cambios.

**M21. Estado derivado.** Aforo, puestos de proceso, genéricos y capacidad **se calculan al leerse y no se guardan** (como zonas, D10), salvo el contenido (M11), que se fija al empezar cada franja de trabajo y sí se guarda hasta la siguiente. Se guardan: las zonas de explotación con su tipo, casillas y prioridad; las asignaciones a zonas urbanas (y si son manuales o automáticas); los cupos; las fijaciones y exclusiones; el dominio de cada zona urbana.

**M22. Orden en la fase 2** (P; trabajo, regla 21). Dentro del paso de trabajo: (1) leer puestos de obra, aforo, puestos de proceso y capacidades; retirar lo que desaparece; (2) cambios forzados (M18 y trabajo, regla 12); (3) si es el primer paso del día, cambios voluntarios (trabajo, regla 11), **sin mover a los fijados**; (4) fijados, cupos y reparto automático (M17 y FM5); (5) cubrir vacantes (trabajo, regla 10); (6) horas y eficiencia; (7) intenciones de ir.

**M23. Determinismo y velocidad.** Sin azar. Todas las listas y empates van por identificador: zonas urbanas, zonas de explotación, edificios, colonos, puestos. La distancia es en línea recta entre centros de celda. El resultado depende solo de los pasos, no de la velocidad ni de las pausas (`partida/tiempo`, regla 10).

**M24. Avisos.** Ninguno nuevo. *Sin aforo*, *Sin zona de explotación asignada*, *Capacidad agotada*, «fijado, sin plaza» o los genéricos sin trabajo son **estados** que se leen en el mundo (colonos en casa a media mañana, el soto sin leñadores) y en los paneles; ninguno es crítico y ninguno es una predicción (principio transversal).

**M25. Balance en `data/`.** Dominios, tipos de explotación, `m2_por_trabajador`, `recolectores_por_planta`, puestos de proceso por tipo de edificio, `aforo_inicial_campamento` y la compatibilidad de solape (si se elige) son datos con esquema validado. El código no tiene ningún número de diseño.

---

## 2. Fórmulas con ejemplos

Superficies en m²; el área de la celda la fija el ADR del spike de terreno. Aritmética entera exacta (ADR), como zonas F1.

### FM1. Aforo de una zona urbana
`aforo(u) = Σ floor( A(e) / m2_por_plaza[t(e)] )` para cada edificio de trabajadores *e* de *u* que es **funcional**. Es la F1 aprobada de zonas (`plazas_zona`), con otro nombre y solo para edificios de trabajadores.

| Edificios de trabajadores en *u* (`m2_por_plaza` = 4) | Aforo |
|---|---|
| Uno de 4 × 10 m (40 m²) | 10 |
| Uno de 4 × 4 m (16 m²) y uno de 4 × 6 m (24 m²) | 4 + 6 = 10 |
| Uno de 5 × 5 m (25 m²) | 6 (floor 6,25) |
| Uno de 4 × 10 m Anegado | 0 (no es funcional) |

### FM2. Puestos de proceso
`puestos_proceso(e)` lo declara el tipo de edificio (o de subzona) de proceso en `data/` (P: un número fijo por tipo en el MVP; por superficie, si procesos lo pide). Los puestos que se ofrecen son `ofrecidos(e) = min(puestos_proceso(e), cupo(e))` si hay cupo manual, y `puestos_proceso(e)` si no. En la zona, `proceso_ocupados(u) = Σ ocupados(e) ≤ aforo(u)` (M9).

### FM3. Genéricos de una zona urbana
`G(u) = aforo(u) − proceso_ocupados(u)` si *u* tiene dominio; `G(u) = 0` si no lo tiene (`[PREGUNTA 15]`, opción recomendada).

| Zona de madera | Aforo | Puestos de proceso ocupados | Genéricos (leñadores) |
|---|---|---|---|
| Caseta de 10, nada más | 10 | 0 | **10** |
| Caseta de 10 y serrería de 2 puestos, los 2 ocupados | 10 | 2 | **8** (+ 2 serradores) |
| Ídem, con un solo serrador apto (el otro puesto vacante) | 10 | 1 | **9** |
| Ídem, con cupo manual de serrería = 0 | 10 | 0 | **10** |
| Caseta de 10 y tres talleres de 4 puestos | 10 | 10 (tope: M9) | **0** |
| Serrería sin caseta | 0 | 0 | **0** (la serrería, *Sin aforo*) |

Los genéricos son plazas; cuántos **trabajan** depende de que haya zonas de explotación con capacidad (FM5).

### FM4. Capacidad de una zona de explotación
`A_util(x) = (celdas de x sin edificio ni pila) × área de celda`
`cap_tamano(x) = floor( A_util(x) / m2_por_trabajador[tipo(x)] )`
`cap(x) = min( cap_tamano(x), contenido(x) )` (contenido: M11)

| Variable | Valor inicial (P) | Rango seguro | Por qué |
|---|---|---|---|
| `m2_por_trabajador[tala]` | 300 | 150–600 | Distancia de seguridad entre dos talas: unos 17 × 17 m por leñador |
| `m2_por_trabajador[recoleccion]` | 100 | 50–300 | Recogida a mano entre plantas dispersas |
| `m2_por_trabajador[extraccion]` | 25 | 9–50 | Un frente de unos 5 × 5 m por minero (tajos de minería, F1) |
| `m2_por_trabajador[cultivo]` | lo fija agricultura | — | Depende de la tarea y la temporada |
| `recolectores_por_planta` | 1 | 1–3 | Un nopal con fruta no admite más gente útil |

**Ejemplos:**
- Zona de tala de 3.000 m² sobre un soto con 14 chopos elegibles: `cap_tamano` = 10, contenido = 14 → **cap 10**. Con 6 elegibles (el resto en rebrote) → **cap 6**.
- La misma zona con una pila de 100 m² dentro de su contorno (de la zona urbana que la solapa): `A_util` = 2.900 → `cap_tamano` = 9.
- Zona de extracción de 400 m² sobre el afloramiento, con 9 celdas elegibles: `cap_tamano` = 16 → **cap 9**.
- Zona de recolección de 2.000 m² con 160 nopales, fuera de la ventana de fruta: contenido 0 → **cap 0** (proceso *Detenido por el productor*, «nada que recoger»).

### FM5. Reparto de genéricos entre zonas de explotación
Entradas: para cada zona urbana *u*, `G_rest(u)` = sus genéricos menos los ya colocados por fijaciones y cupos; para cada zona de explotación *x*, `cap_rest(x)` = su capacidad menos lo ya ocupado por fijaciones y cupos, su nivel de prioridad y sus zonas urbanas asignadas.
1. Para cada nivel de prioridad de las zonas de explotación, de alta a baja:
2. **Ronda**: para cada *x* del nivel por identificador, y para cada *u* asignada a *x* por identificador: si `G_rest(u) > 0` y `cap_rest(x) > 0`, se crea un puesto genérico (*u*, *x*) y se resta uno a cada lado.
3. Se repiten rondas hasta que una no cree ningún puesto; entonces se pasa al nivel siguiente.
4. Lo que queda de `G_rest(u)` son **plazas genéricas sin trabajo** (`[PREGUNTA 7]`).

Después, dentro de cada *x*, los puestos se reparten entre sus procesos con la F5 de trabajo (prioridad y demanda del proceso). Es la misma lógica de rondas que trabajo, F5, un nivel más arriba.

**Rango de salida:** `Σ_x puestos(u, x) ≤ G(u)`; `Σ_u puestos(u, x) ≤ cap(x)`.

**Ejemplo 1: dos zonas urbanas sobre un soto.** Zona de madera A (G = 8), zona de madera B (G = 6, caseta de 4 × 6). Las dos explotan la zona de tala *x1* (cap 10), normal.
Rondas: A, B, A, B… → tras 5 rondas, A 5 y B 5, *x1* llena. Quedan 3 genéricos de A y 1 de B sin trabajo.

**Ejemplo 2: una zona urbana con dos explotaciones.** A (G = 8) explota *x1* (cap 10) y *x2* (cap 4), las dos normales; B (G = 6) explota solo *x1*.
| Ronda | x1 ← A | x1 ← B | x2 ← A | A rest. | B rest. | x1 | x2 |
|---|---|---|---|---|---|---|---|
| 1 | 1 | 1 | 1 | 6 | 5 | 2 | 1 |
| 2 | 1 | 1 | 1 | 4 | 4 | 4 | 2 |
| 3 | 1 | 1 | 1 | 2 | 3 | 6 | 3 |
| 4 | 1 | 1 | 1 | 0 | 2 | 8 | 4 (llena) |
| 5 | — | 1 | — | 0 | 1 | 9 | 4 |
| 6 | — | 1 | — | 0 | 0 | 10 | 4 |
Resultado: *x1* = A 4 + B 6; *x2* = A 4. Nadie sin trabajo.

**Ejemplo 3: cupo manual.** Como el ejemplo 2, con cupo (A → *x2*) = 1. Primero el cupo: *x2* recibe 1 de A (`G_rest(A)` = 7; *x2* ya no entra en las rondas porque su cupo es para A y B no la explota). Rondas sobre *x1*: A, B… → tras 5 rondas, A 5 y B 5, *x1* llena. Resultado: *x1* = A 5 + B 5; *x2* = A 1; quedan 2 genéricos de A y 1 de B sin trabajo. El cupo ha bajado *x2* de 4 a 1: es lo que pidió el jugador.

**Ejemplo 4: prioridad.** A (G = 8) explota *x1* (cap 10, normal) y *x2* (cap 4, alta): primero el nivel alto, *x2* ← 4; después *x1* ← 4.

### FM6. Aforo del campamento
Con la opción recomendada de `[PREGUNTA 3]`:
`aforo_campamento = max( 0, aforo_inicial_campamento − Σ_u con dominio aforo(u) )`

| Momento | Σ aforo de zonas con dominio | Aforo del campamento (`aforo_inicial_campamento` = 12, P: los 12 colonos iniciales) |
|---|---|---|
| Día 1 | 0 | 12 |
| Caseta de madera de 4 × 4 terminada | 4 | 8 |
| + caseta de construcción de 4 × 6 | 10 | 2 |
| + caseta de minería de 4 × 4 | 14 | 0 (el campamento deja de emplear) |
| Se anega la caseta de minería | 10 | 2 (vuelve a emplear mientras dure) |

---

## 3. Huecos que el modelo no cierra

Cada uno con sus opciones y la recomendada; se repiten en «Preguntas abiertas».

**[PREGUNTA 1] ¿Quién construye las obras?** Hoy obras publica puestos y trabajo los cubre con cualquier colono libre (obras, regla 4).
- **(a, recomendada)** Un **dominio `construccion`**: una zona urbana de construcción con su edificio de trabajadores da **constructores**, cuyos puestos son los **puestos de obra** de todo el mapa, por el orden y la prioridad de obras (sin asignar obras a zonas: no hay microgestión). Los genéricos del campamento también construyen mientras tenga aforo. Cada tramo conserva su categoría (Madera, Piedra, Construcción: obras, regla 6). Es coherente con el modelo («los genéricos son del dominio») y da al jugador una palanca clara: más casetas de construcción, más obras a la vez.
- (b) Cada zona urbana aporta sus genéricos a las obras **dentro de su propia zona**; las obras fuera de cualquier zona (caminos, terrazas) las hace el campamento o un dominio de construcción. Más realista para «cada barrio construye lo suyo», pero deja dos caminos.
- (c) Obras sigue fuera del modelo: la cubre cualquier colono sin puesto, como hoy. Simple, pero los colonos que el modelo deja sin trabajo pasan a ser «constructores» y el aforo deja de ser el límite de quién trabaja.

**[PREGUNTA 2] ¿Quién acarrea?** (transporte está sin especificar.)
- (a) Un dominio `logistica` hace **todo** el acarreo: porteadores que llevan los montones de tala y de cantera a las pilas, el material a las obras y lo que va de pila a pila.
- **(b, recomendada)** **Mixto**: los genéricos de cada dominio llevan **lo suyo** desde su zona de explotación a la pila local de su zona urbana (el leñador lleva sus troncos; el recolector ya lleva su carga: recolección, regla 8); los porteadores de `logistica` mueven entre almacenamientos, a las obras y los montones sin zona; el campamento acarrea de todo mientras tenga aforo. Es lo más físico (quien tala ve la pila) y no obliga a una zona de logística para que funcione la primera tala.
- (c) Solo los genéricos de cada zona, sin dominio de logística: las obras se abastecen con sus propios constructores. Menos piezas, pero los traslados largos se comen las horas de construcción.

**[PREGUNTA 3] ¿Cómo se pasa del campamento a zonas con dominio?**
- (a) El campamento tiene un aforo **fijo** y permanente; sus genéricos siguen haciendo de todo toda la partida. Simple, pero el campamento nunca deja de ser la mejor «zona».
- **(b, recomendada)** El aforo del campamento **se descuenta** con el aforo de las zonas con dominio (FM6): cada caseta que se termina le quita plazas, y si una se anega o se demuele las devuelve. La transición es gradual, sin comando y sin microgestión, y el campamento vuelve a dar trabajo si la colonia pierde sus casetas.
- (c) **Por dominio**: los genéricos del campamento dejan de hacer el trabajo de un dominio cuando existe una zona urbana de ese dominio con aforo. Más fino, pero el campamento puede quedarse con aforo y nada que hacer.
- (d) El jugador **levanta el campamento** con un comando. Control total, pero es una acción obligatoria.

**[PREGUNTA 4] ¿Y si en la zona hay un edificio de proceso de otro dominio** (una serrería en una zona de minería)?
- (a) Se **rechaza** al colocarlo: cada edificio de proceso solo en zonas de su dominio. Claro, pero rígido (una fragua junto a la cantera es razonable).
- **(b, recomendada)** Se **permite**: descuenta sus puestos del aforo como cualquier edificio de proceso, y sus puestos son de su propio proceso y categoría. El dominio solo decide qué hacen los genéricos. La física es el único límite; el panel muestra qué edificios hay y de qué dominio son.
- (c) Se permite, pero **sin puestos** (inerte) mientras la zona no sea de su dominio.

**[PREGUNTA 5] Un colono fijado a mano, ¿se respeta aunque cambie el aforo o la capacidad?**
- **(a, recomendada)** Se respeta **mientras haya plaza**. Si el aforo o la capacidad bajan por debajo de los fijados, los que no caben quedan «fijados, sin plaza» (conservan la fijación y vuelven solos cuando hay sitio), empezando por el **último fijado**; mientras tanto quedan libres para la asignación automática en otro sitio. Ningún límite físico se rompe.
- (b) Se respeta **siempre**, aunque supere el aforo (el aforo deja de ser un límite para lo manual).
- (c) La fijación **se borra** cuando ya no cabe.

**[PREGUNTA 6] Aprendices y puestos manuales** (trabajo, regla 13).
- **(a, recomendada)** Los puestos ocupados a mano **no cuentan** para los aprendices: `plazas_aprendiz` se calcula sobre los puestos automáticos del proceso, y un colono fijado nunca «se gradúa» ni sale por graduación. El jugador que fija a un joven a mano decide él.
- (b) Un colono fijado puede ocupar un puesto de aprendiz, y la graduación lo libera aunque esté fijado.
- (c) En un destino con alguna asignación manual no hay aprendices.

**[PREGUNTA 7] ¿Qué hace un genérico sin zona de explotación asignada** (o con todas llenas)?
- **(a, recomendada)** Nada en esa zona: la **plaza genérica queda vacía** (no hay puesto donde no hay trabajo) y el colono queda **libre** para cualquier otro puesto (otra zona, otro dominio) por la asignación automática; si no hay ninguno, en su hogar (trabajo, regla 14). El panel de la zona dice «sin zona de explotación asignada» o «capacidad agotada». Es estado, sin aviso.
- (b) Los genéricos sin explotación **acarrean** o **ayudan en obras**. Nadie queda parado, pero el dominio deja de significar algo.
- (c) Se les **asigna sola** la zona de explotación compatible más cercana aunque esté asignada a otra zona (choca con FM5: puede dejar sin capacidad a otra zona).

**[PREGUNTA 8] El panel.**
- **(a, recomendada)** Dos paneles, de consulta y de comandos de zona: el de la **zona urbana** (dominio, aforo y su desglose —puestos de proceso ocupados, genéricos trabajando, genéricos sin trabajo—, sus zonas de explotación asignadas con lo que aporta a cada una, quién ocupa cada puesto con su habilidad) y el de la **zona de explotación** (tipo, casillas, prioridad, capacidad con sus dos límites —tamaño y contenido—, zonas urbanas asignadas y trabajadores de cada una). La **asignación manual** va en una sección plegada de cada panel (cupos y colonos fijados), y la ficha del colono ofrece «fijar aquí» y «quitar». Sin sugerencias ni predicciones.
- (b) Lo anterior más una **pantalla global de trabajo** (tabla de destinos con aforo, capacidad, cupos y fijados) para quien quiera gestionar a mano. Útil con muchas zonas; más interfaz.
- (c) Solo la pantalla global.

**[PREGUNTA 9] ¿Qué comen en el edificio de trabajadores, y de dónde sale?**
- **(a, recomendada)** En la franja de la jornada (M6), el colono va al edificio de trabajadores de su zona y come allí la comida de la **fuente de comida más cercana al edificio** (normalmente, la pila local de la zona); la reserva y el servicio son los de necesidades (reglas 12 y 29). Sin piezas nuevas en el MVP.
- (b) Una **despensa** del edificio de trabajadores (almacenamiento interior, con límite de comida) que transporte abastece; vacía, la fuente más cercana. Más físico (la comida está donde se come) y da al jugador una palanca; es un tipo de almacenamiento nuevo.
- (c) El colono se lleva la **ración desde casa** en la franja `manana` y come en el edificio. Cero acarreo, pero mueve comida por cada colono cada día.

**[PREGUNTA 10] ¿Se solapan las zonas de explotación?**
- (a) No: una celda está como mucho en una zona de explotación (como «una celda, un uso» de minería, regla 3).
- **(b, recomendada)** Sí entre **tipos compatibles** declarados en `data/` (P: `tala` con `recoleccion`, porque se trabajan plantas distintas sin estorbarse); no entre `extraccion` o `cultivo` y cualquier otro (el tajo retira las plantas; el cultivo ocupa el suelo). La física manda: lo que se pisa no se solapa.
- (c) Sí, sin restricción: cada proceso resuelve sus conflictos (un tajo retira la planta que otro iba a talar).

**[PREGUNTA 11] Celdas de explotación bajo edificios y pilas** (M3).
- **(a, recomendada)** **Exclusión derivada**: la zona conserva sus celdas, pero las que tienen un edificio o una pila no cuentan (ni para su superficie útil ni para su trabajo) mientras estén ocupadas. Si se demuele el edificio, vuelven a contar. Colocar un edificio o una pila nunca se rechaza por una zona de explotación.
- (b) **Rechazo**: no se coloca un edificio ni una pila sobre una zona de explotación; hay que reducirla antes.
- (c) **Recorte**: al colocar el edificio o la pila, la zona de explotación pierde esas celdas para siempre.

**[PREGUNTA 12] ¿A qué zona urbana se asigna una zona de explotación por defecto?**
- **(a, recomendada)** **Automática y dinámica**: una zona de explotación sin asignación manual se asigna a la **zona urbana compatible más cercana con aforo** (mismo dominio; distancia en línea recta entre centros; empate por identificador) y, si no hay ninguna, al **campamento** si tiene aforo. Se recalcula cuando cambian las zonas o el aforo, así que al terminar la primera caseta de madera la zona de tala pasa sola del campamento a ella. Si el jugador la asigna a mano (a una o varias), queda fija.
- (b) Siempre **manual**: sin asignar, la zona de explotación no se trabaja (estado *Sin zona urbana asignada*). Obliga a una acción por zona.
- (c) Automática a **todas** las zonas compatibles. Nadie queda sin trabajo, pero una zona de tala pequeña reparte entre zonas lejanas.

**[PREGUNTA 13] Cuando el aforo no alcanza, ¿quién se lo queda: puestos de proceso o genéricos?**
- **(a, recomendada)** Por **nivel de prioridad** (trabajo, regla 5: la del proceso del edificio y la de la zona de explotación); en empate, **los puestos de proceso primero** (son los que más dependen de una persona concreta). El jugador cambia el equilibrio con prioridades o cupos.
- (b) Siempre los puestos de proceso primero.
- (c) Siempre los genéricos primero.

**[PREGUNTA 14] El Bosque de difuntos** (ciclo de vida, regla 19 y requisito 20), ¿qué clase de zona es?
- **(a, recomendada)** Una **zona de explotación sin trabajo**: tipo `bosque_de_difuntos` sin `m2_por_trabajador`, sin procesos ni asignación a zonas urbanas (el plantado lo hace el sistema, sin colono: decisión del usuario, 2026-11-27). Como capa de explotación puede solapar zonas urbanas (un bosquete dentro del pueblo) y no cubre edificios ni pilas, que es justo lo que pide. Si un día lo cuida un dominio (reforestación), ya tiene la forma.
- (b) Una **zona urbana** con un dominio funerario. No encaja: una zona urbana es para edificios y pilas, y no podría solapar un barrio.
- (c) Una **tercera clase** de zona («de uso»). Más clases, más interfaz, sin ganancia.

**[PREGUNTA 15] Edificio de trabajadores en una zona urbana sin dominio** (vivienda, almacenamiento, social, genérica).
- **(a, recomendada)** Da aforo **solo** para los puestos de proceso (un taller en una zona social); no hay genéricos.
- (b) Se **rechaza** colocarlo: un edificio de trabajadores exige dominio.
- (c) Da genéricos de «todo», como el campamento. Rompe el sentido del dominio.

**[PREGUNTA 16] Cambiar el dominio de una zona urbana que ya tiene trabajadores.**
- **(a, recomendada)** Se permite: sus genéricos pierden el puesto en ese paso (cambio forzado: trabajo, regla 12) y las zonas de explotación incompatibles se **desasignan** (las automáticas buscan otra zona; las manuales quedan sin asignar). Los puestos de proceso no cambian.
- (b) Se rechaza mientras tenga genéricos trabajando.
- (c) Se permite, y las asignaciones incompatibles se **conservan inactivas** por si vuelve al dominio anterior.

**[PREGUNTA 17] ¿Qué significa «quitar» un colono a mano?**
- **(a, recomendada)** Crea una **exclusión** (colono, destino) que dura hasta que el jugador la quite: la asignación automática no lo vuelve a poner ahí (si no, lo devolvería en el paso siguiente). Se ve en el panel del destino y en la ficha del colono.
- (b) Lo libera **una vez**: la automática puede devolverlo enseguida si es el que mejor encaja.
- (c) Lo excluye un **tiempo** (`dias_minimos_en_puesto` de trabajo) y después vuelve a ser candidato.

**[PREGUNTA 18] ¿Se puede ampliar el edificio de trabajadores en el MVP?** El modelo dice «se amplía o se construyen más»; edificios (borrador, regla 13; su decisión 8) dejó «ampliar» fuera del MVP.
- (a) Sí: una obra de **ampliación** que extiende la huella rectangular y conserva lo construido.
- **(b, recomendada)** En el MVP se sube el aforo **construyendo más** casetas (el redondeo pierde a lo sumo una plaza por edificio: FM1); ampliar llega con la planta libre (D8), que ya cambia la huella.

**[PREGUNTA 19] Dominio y categoría de habilidad.**
- **(a, recomendada)** **Separados**: el dominio (en `data/`) agrupa tipos de explotación y procesos; cada puesto conserva su categoría (talar: Madera; recoger frutos: Recolección; picar roca: Minería; tramo de muro: Construcción). Atributos no cambia.
- (b) **Uno a uno**: cada dominio es una categoría y todos sus puestos practican la misma (los constructores practicarían Construcción también al retirar plantas). Cambia la regla 8 de atributos y la tabla de tramos de obras.

---

## 4. Cambios propuestos a documentos aprobados

Texto antiguo → texto nuevo. Se aplican con `/propagate-design-change` en la sesión principal (modo admin), con las opciones recomendadas; si el usuario elige otra, cambia el texto marcado con su pregunta.

### 4.1 `produccion/zonas/especificacion.md`

**Resumen, primera frase.**
- Antes: «Una **zona** es un trozo de mapa que el jugador delimita para decir «aquí se trabaja»; no hace nada por sí sola.»
- Después: «Hay dos clases de zona. Una **zona urbana** es un trozo de mapa que el jugador delimita para poner edificios, subzonas y pilas; su función emerge de lo que contiene y su **dominio** dice qué hacen sus trabajadores genéricos. Una **zona de explotación** es otra capa que marca dónde se trabaja el mundo (tala, recolección, extracción, cultivo) y que explotan las zonas urbanas a las que se asigna.» (El resto del resumen, «zona» → «zona urbana» donde hable de contenido; «plazas de trabajo» → «aforo».)

**Regla 1, tercer punto.**
- Antes: «**Una celda pertenece como mucho a una zona** (decisión del usuario, 2026-11-27). Una zona nueva o una ampliación que incluye celdas de otra zona se rechaza con un error que las nombra.»
- Después: «**Una celda pertenece como mucho a una zona urbana** (decisión del usuario, 2026-11-27) **y, además, a zonas de explotación** según la regla 14. Una zona urbana nueva o una ampliación que incluye celdas de otra zona urbana se rechaza con un error que las nombra.»

**Regla 2.**
- Antes: «**Tipo de zona** (decisión del usuario, 2026-11-27). Cada zona lleva una etiqueta de tipo de una lista en `data/`: producción, vivienda, almacenamiento, social, genérica (borrador, §Zona). Es **orientativa**: da color y nombre a la zona en la capa de zonas y ordena la paleta de subzonas y edificios que le ofrece la herramienta; **no tiene ningún efecto en la simulación** (ni en capacidades, plazas ni en local o general). Cambiarla es un comando sin consecuencias. Un mod puede añadir etiquetas.»
- Después: «**Tipo y dominio de una zona urbana** (decisión del usuario, 2026-11-27, modelo de trabajo). Cada zona urbana lleva un tipo de una lista en `data/`. Los tipos que son **dominios** (MVP: madera, recolección, minería, construcción, logística; los demás con sus sistemas) **tienen efecto en la simulación**: fijan qué trabajo hacen los genéricos de la zona (regla 8) y qué zonas de explotación se le pueden asignar (regla 15). Los tipos sin dominio (vivienda, almacenamiento, social, genérica) solo dan color, nombre y orden de paleta; su edificio de trabajadores da aforo solo a puestos de proceso ([PREGUNTA 15]). Cambiar el dominio es un comando con consecuencias ([PREGUNTA 16]). Local o general sigue sin depender del tipo (regla 9). Un mod puede añadir tipos y dominios.»

**Regla 3, «MVP».**
- Antes: «Los tipos de recolección y de procesos los declarará cada sistema cuando se especifique (requisitos más abajo); las pruebas usan tipos de prueba.»
- Después: «Las áreas de recolección y de extracción **no son subzonas**: son zonas de explotación (regla 14). Los tipos de subzona de procesos (mesa de corte, secadero) los declarará procesos; las pruebas usan tipos de prueba.»

**Regla 6, primer punto (añadido al final).**
- Añadir: «Un edificio está siempre en una **zona urbana**; una zona de explotación nunca contiene edificios, y sus celdas bajo un edificio no cuentan mientras esté ([PREGUNTA 11]).»

**Regla 7, estados de un proceso.**
- Antes: «*Sin plazas* (`plazas_zona(z) = 0`: ningún edificio de trabajo terminado da al menos una plaza, también un edificio terminado menor que `m2_por_plaza`)»; orden: «*Falta el elemento ancla* → *Falta una capacidad* → *Sin plazas* → *Detenido por el productor*.»
- Después: «*Sin aforo* (`aforo(z) = 0`: ningún edificio de trabajadores funcional da al menos una plaza)»; y, para los **procesos de explotación** (los de una zona de explotación), sin elemento ancla: «*Sin zona urbana asignada* → *Sin aforo* (en ninguna zona urbana asignada) → *Capacidad 0* (`cap(x) = 0`) → *Detenido por el productor*». Orden fijo de los procesos de edificio o subzona: «*Falta el elemento ancla* → *Falta una capacidad* → *Sin aforo* → *Detenido por el productor*».
- Y en «Cada proceso declara sus requisitos»: añadir «Un proceso de explotación no tiene ancla: su sitio es su zona de explotación y está operativo para una zona urbana *u* cuando *u* tiene aforo, una zona de explotación de su tipo asignada con capacidad ≥ 1 y su productor no lo detiene.»

**Regla 8 (sustituida).**
- Antes (título y puntos 1 a 3): «**Plazas de trabajo** […] Cada edificio de trabajo **terminado** da `floor(A / m2_por_plaza)` plazas a su zona (F1) […] Una **plaza** es capacidad de empleo de la zona, **no** un puesto concreto […] **Asignación.** Los colonos libres ocupan las plazas **solos** (Desc §6), por `colonos/trabajo` […]»
- Después: «**Aforo, puestos de proceso y genéricos** (decisión del usuario, 2026-11-27).
  - Cada **edificio de trabajadores funcional** da `floor(A / m2_por_plaza)` de **aforo** a su zona urbana (F1); la zona suma. Es el número total de trabajadores de la zona, genéricos y no genéricos, y su comedor durante la jornada (`colonos/necesidades`).
  - Cada **edificio de proceso** (y cada subzona de proceso que lo declare) trae sus **puestos de proceso** (`data/`), que **se descuentan del aforo**: los puestos de proceso ocupados nunca suman más que el aforo.
  - **Genéricos** = aforo − puestos de proceso ocupados (F3), en las zonas con dominio. Hacen el trabajo del dominio en las zonas de explotación asignadas a la zona (regla 15).
  - El aforo es capacidad, no un puesto concreto: los puestos los crea y los cubre `colonos/trabajo`, automáticamente y, si el jugador quiere, con cupos y colonos fijados a mano (regla 13).»
- Último punto («Cuántas plazas da un tipo de subzona por sí misma»): sustituir «plazas» por «aforo» y añadir «las subzonas de proceso pueden declarar puestos de proceso».

**Regla 9, segundo punto (añadido).**
- Añadir: «Las zonas de explotación **no** cuentan como contenido de ninguna zona urbana: una zona de tala que solapa una zona de pilas no la hace local.»

**Regla 10.**
- Antes: «Un productor (recolección, procesos) declara su **zona** al producir.»
- Después: «Un productor declara la **zona urbana** a la que pertenece el trabajador que produce (en un proceso de explotación, la zona urbana del genérico, no la zona de explotación). Lo producido nace donde se produce (recursos, regla 9) y esa zona urbana solo elige su destino entre sus locales (propuesta de recolección, regla 8).»

**Regla 12, panel (sustituye los puntos de plazas).**
- Antes: «sus **plazas** (totales y ocupadas) y quién las ocupa con su habilidad en la categoría del puesto (el dato lo da `colonos/atributos-y-habilidades`; el panel nunca asigna)»
- Después: «su **dominio**; su **aforo** y su desglose (puestos de proceso ocupados, genéricos trabajando por zona de explotación, genéricos sin trabajo); quién ocupa cada puesto con su habilidad; sus zonas de explotación asignadas; y, en una sección plegada, la **asignación manual** (cupos y colonos fijados, regla 13). Las zonas de explotación tienen su propio panel (regla 14). Sin sugerencias ni predicciones ([PREGUNTA 8]).»

**Regla 13 (sustituida).**
- Antes: «**Lo que el jugador no puede hacer:** asignar un colono a una zona o a un puesto, repartir colonos entre procesos, mover o crear recursos, ni forzar que una zona «sea» de un tipo de función (Desc §3, §6, §9; pilar 2). Actúa con zonas, subzonas, edificios y prioridades.»
- Después: «**Asignación automática y manual** (decisión del usuario, 2026-11-27). Por defecto todo es automático y el jugador no necesita tocar nada (sin microgestión obligatoria). **Si quiere**, puede fijar **cupos** (cuántos trabajadores a cada edificio de proceso o a cada zona de explotación desde una zona urbana) y **colonos concretos** (asignar, reasignar o quitar), que tienen prioridad sobre la asignación automática sin romper el aforo ni la capacidad (reglas de trabajo). Lo que **no** puede: mover o crear recursos, ni hacer trabajar a nadie fuera de las franjas de trabajo.»

**Reglas nuevas.**
- «**14. Zonas de explotación.**» El contenido de M3, M10, M11 y M13 de esta propuesta.
- «**15. Asignación de zonas de explotación a zonas urbanas.**» M12 con [PREGUNTA 12].
- «**16. Campamento.**» M19 con FM6 ([PREGUNTA 3]).

**F1.** Título «Plazas de un edificio de trabajo» → «Aforo de un edificio de trabajadores»; `plazas(e)`/`plazas_zona(z)` → `aforo(e)`/`aforo(z)`; «si *e* está terminado y es de trabajo» → «si *e* es un edificio de trabajadores funcional». **Fórmulas nuevas:** F3 = FM3 (genéricos), F4 = FM4 (capacidad de una zona de explotación); FM5 es de trabajo y FM6 del campamento.

**F2.** `operativo(p, z)`: «`plazas_zona(z) ≥ 1`» → «`aforo(z) ≥ 1`»; añadir `operativo_explotacion(p, u)` según la regla 7 nueva.

**Estados y transiciones,** fila «Plaza» → «Aforo: mientras el edificio de trabajadores es funcional»; filas nuevas «Zona de explotación» (existe desde que se delimita; deja de existir al borrarla; sin contenido que la retenga) y «Asignación» (automática o manual).

**Parámetros.** Añadir `m2_por_trabajador` por tipo de explotación (FM4), `recolectores_por_planta`, la lista de dominios y de tipos de explotación (con su dominio, procesos, casillas y compatibilidad de solape si se elige la [PREGUNTA 10] b), y, enlazados, `puestos_proceso` (procesos y edificios) y `aforo_inicial_campamento` (inicio y fin). Validación: un tipo de explotación sin dominio o con un dominio que no existe; `m2_por_trabajador` ≤ 0; un dominio sin ningún tipo de explotación ni puestos de obra (aviso).

**Requisitos de interfaz.** Añadir la **herramienta de zonas de explotación** (delimitar, ampliar, reducir, borrar, casillas, prioridad, asignar a zonas urbanas) y su modo en la **capa de zonas** (contorno con patrón distinto al de las zonas urbanas, para leer las dos capas a la vez; nunca solo color). Sin contorno fuera de la herramienta o la capa (principio transversal).

**Requisitos que deja a otros sistemas.** La fila de `produccion/recoleccion` («Declarar un tipo de subzona de **área de recolección**…») → «Declarar los tipos de explotación `tala` y `recoleccion` (regla 14), sus procesos y el recuento de su contenido». La de `colonos/trabajo` → «Repartir el aforo (puestos de proceso, genéricos y FM5) y aplicar la asignación manual».

### 4.2 `colonos/necesidades/especificacion.md`

**Regla 12, añadido al final.**
- Antes: «**Fuente más cercana.** La elige el colono entre las fuentes alcanzables de la necesidad, por el menor coste de camino […]»
- Añadir: «**Excepción: la comida de la jornada** (decisión del usuario, 2026-11-27, modelo de trabajo). En una franja de servicio que cubre la comida y cae entre dos franjas `trabajo` (con el horario propuesto, `mediodia`), un colono **con puesto** come en el **edificio de trabajadores de la zona urbana de su puesto** (el más cercano a su sitio si hay varios; empate por identificador), o en el campamento si su puesto es del campamento. La comida sale de la fuente más cercana a ese edificio ([PREGUNTA 9]). Un colono sin puesto, o con puesto en una zona sin edificio de trabajadores, sigue esta regla sin excepción.»

**Regla 28, tabla de dónde está el colono, fila «Servicio».**
- Antes: «En la fuente de la necesidad que atiende; sin nada que atender, en su hogar, como en `libre`»
- Después: «En la fuente de la necesidad que atiende (la comida de la jornada, en el edificio de trabajadores: regla 12); sin nada que atender, en su hogar, como en `libre`».

**Requisitos a `colonos/trabajo`** (añadido): «Trabajo publica, por colono con puesto, la zona urbana de su puesto y su sitio, para elegir el comedor de la jornada.»

**Requisitos visuales** (añadido): «A mediodía, los trabajadores se ven entrar en su edificio de trabajadores y salir de él.»

### 4.3 `construccion/obras/especificacion.md`

Con la [PREGUNTA 1] (a) y la [PREGUNTA 2] (b):

**Regla 4, segundo punto.**
- Antes: «Trabajo asigna colonos, como a cualquier puesto, al que mejor encaja; obras no elige colonos ni los reasigna.»
- Después: «Trabajo los cubre con **constructores**: los genéricos de las zonas urbanas de dominio construcción y, mientras tenga aforo, los del campamento (`produccion/zonas`, reglas 8 y 16), al que mejor encaja; obras no elige colonos ni los reasigna.»

**Regla 4, «Qué no hay».**
- Antes: «el jugador no asigna colonos a una obra, no los manda ni los saca (pilar 2; §9, sin microgestión). Si el jugador quiere más manos en una obra, crea condiciones: prioridad (regla 9), menos obras a la vez, más colonos en la colonia.»
- Después: «el jugador no asigna colonos a un tramo. Si quiere más manos, crea condiciones: prioridad (regla 9), menos obras a la vez, más aforo de construcción; y, si quiere, fija colonos a una zona de construcción (asignación manual, `produccion/zonas`, regla 13).»

**Regla 5, «tramos de traslado y vaciado»** (añadido): «El trabajo de transporte lo hacen los porteadores de logística y, mientras tenga aforo, el campamento (`logistica/transporte`).»

**Caso límite 1** («Ningún colono disponible»): añadir «o ninguna zona de construcción con aforo ni campamento con aforo».

### 4.4 `colonos/atributos-y-habilidades/especificacion.md`

Con la [PREGUNTA 19] (a), **sin cambios**: las categorías siguen siendo por puesto (regla 8). La categoría Minería ya está prevista («se añaden con sus sistemas»). Solo una nota en la regla 8: «Los dominios de `produccion/zonas` agrupan procesos y no son categorías.» Con la opción (b), la regla 8 pasaría a «una categoría por dominio».

### 4.5 `logistica/almacenamiento/especificacion.md`

**Regla 4, primer punto.**
- Antes: «Un almacenamiento es **local** si su zona tiene algo más que almacenamientos (un edificio de trabajadores, un puesto de tala…)»
- Después: «Un almacenamiento es **local** si su zona urbana tiene algo más que almacenamientos (un edificio, una subzona de otro tipo); las zonas de explotación que la solapan no cuentan»

**Regla 4, segundo punto.**
- Antes: «Lo que produce una zona nace en un almacenamiento local de esa misma zona que lo admita y tenga hueco»
- Después: «Lo que producen los trabajadores de una zona urbana nace donde se produce (`produccion/recursos-y-materiales`, regla 9) y su destino es un almacenamiento local de esa zona urbana que lo admita y tenga hueco» (es la propuesta de recolección, regla 8, y minería, regla 9, ya pendiente).

### 4.6 `produccion/recursos-y-materiales/especificacion.md`

**Regla 9**, «el almacén de su edificio o zona»: añadir «(la zona urbana del trabajador que produce; una zona de explotación no tiene almacén)».

### 4.7 `docs/00-vision/pilares.md` (aprobado; solo la principal)

- Pilar 2, «Qué significa», tercer punto: «El jugador no microgestiona colonos individuales (§9).» → «El jugador no **necesita** microgestionar colonos individuales: la asignación es automática; si quiere, puede fijar cupos y colonos a mano (decisión del usuario, 2026-11-27).»
- Pilar 2, «Qué significa», punto (P): «Una orden sobre un colono concreto es excepcional (emergencia sanitaria, por ejemplo) y nunca la vía normal de jugar.» → «Asignar un colono a mano es opcional y nunca necesario para que la colonia funcione.»
- Pilar 2, «No cumple»: «Marcar a un colono "en descanso" o reasignarlo a mano a su tarea preferida» → «Marcar a un colono "en descanso", o que la colonia **exija** reasignaciones a mano para funcionar».
- Anti-pilares: «Sin microgestión de colonos individuales.» → «Sin microgestión **obligatoria** de colonos individuales.»

### 4.8 `docs/00-vision/descripcion-del-juego.md` (del usuario; solo si lo pide)

Propuesta de texto, no edición: §6 «Se asigna automáticamente al puesto que mejor encaja con sus atributos (B: zone-system). El jugador no microgestiona colonos individuales» → «… Se asigna automáticamente; el jugador puede, si quiere, fijar cupos o colonos a mano, pero nunca lo necesita»; §4 Zonas y producción: añadir «Las zonas urbanas tienen un dominio; las zonas de explotación marcan dónde se trabaja el mundo y las explotan las zonas urbanas asignadas»; §9 igual que el anti-pilar.

### 4.9 Otros aprobados afectados (sin cambio de reglas, solo requisitos)

- `interfaz/herramientas-de-trazado` (base aprobada): la extensión de zonas (por diseñar) incluye la herramienta de zonas de explotación (4.1, interfaz). La base no cambia.
- `interfaz/avisos`: sin cambios (M24).
- `partida/tiempo`, `ecologia/vegetacion`, `mundo/*`, `logistica/caminos`, `agua/hidrologia`: sin cambios.

---

## 5. Impacto en los borradores (sin editarlos)

**`colonos/trabajo`**
- «Lo que no se toma del borrador», primer punto («cualquier reasignación manual»): se invierte; la asignación manual opcional entra (M16, M17).
- Regla 3 (puestos de zona): las plazas de zona pasan a **aforo**; los puestos son de proceso (por edificio, FM2) o **genéricos** (por par zona urbana–zona de explotación, FM5).
- Regla 4 y F5: el reparto entre procesos de una zona se hace **dentro de cada zona de explotación**; encima, el reparto de genéricos entre zonas de explotación (FM5) y el conflicto aforo-proceso ([PREGUNTA 13]).
- Regla 7: los colonos fijados siguen sujetos a «asignable».
- Reglas 10 y 11: orden M17 (fijados, cupos, automático); los fijados no hacen cambios voluntarios.
- Regla 12: cambios forzados con fijación (M18).
- Regla 13: aprendices con puestos manuales ([PREGUNTA 6]).
- Regla 14: genéricos sin explotación ([PREGUNTA 7]).
- Regla 15, sitio: el de un genérico es su zona de explotación; el de un puesto de proceso, su edificio.
- Regla 17, motivos: añadir `asignado_a_mano`, `cupo`; razones sin puesto `sin_explotacion`, `fijado_sin_plaza`, `excluido`.
- Regla 21: orden M22. Regla 23: sustituida por M16. Fantasía, «El primer día de trabajo»: con el campamento, los 12 tienen trabajo desde el día 1 si el jugador dibuja una zona de explotación.
- Contrato con obras: constructores ([PREGUNTA 1]).

**`construccion/edificios`**
- Regla 2: el `edificio_de_trabajadores` pasa a dar **aforo** y ser **comedor** (función `trabajadores`); función nueva `proceso` con `puestos_proceso`; la capacidad `trabajar` se queda en el de trabajadores.
- Regla 8: «Plazas de trabajo» → «Aforo»; el sitio de trabajo de los genéricos ya no es la puerta del edificio, sino su zona de explotación (el edificio es su comedor y su base).
- Regla 13 (ampliar): [PREGUNTA 18].
- Regla 14: «forzar que un edificio "sea" de un oficio» queda: un edificio no tiene oficio, pero la zona urbana sí tiene dominio.
- Celdas bajo el edificio respecto a zonas de explotación: [PREGUNTA 11].

**`produccion/recoleccion`**
- Regla 3: `area_recoleccion` deja de ser subzona y pasa a dos **tipos de explotación**, `tala` (dominio madera) y `recoleccion` (dominio recolección), con solape entre ellos según [PREGUNTA 10]. Las casillas talar/frutos dejan de mezclarse en una misma área (cada tipo es de un dominio).
- Regla 6: «plantas elegibles de todas las áreas activas de su zona» → «de las zonas de explotación de su tipo asignadas a su zona urbana».
- Reglas 8 y 9: destino y hueco, por la **zona urbana del trabajador** (M14).
- Regla 10: sin ancla de edificio; el proceso es de explotación (regla 7 nueva de zonas). Leñadores y recolectores salen de zonas de madera y de recolección, o del campamento.
- Regla 12 y F4 (**cambio de balance importante**): con el campamento, recolectar fruta ya **no exige** el primer edificio de trabajo; el camino crítico del día 31 se acorta. Hay que recalcular la tabla de sensibilidad de `pruebas.md` y medirlo en el soak.
- F3 (capacidad diaria de una zona): pasa a depender de FM4 (capacidad) y FM5 (genéricos repartidos).

**`produccion/mineria`** (las 25 recomendadas, aceptadas por el usuario)
- Regla 3: `area_extraccion` pasa a tipo de explotación `extraccion` (dominio minería); «un área de extracción y un área de recolección no comparten celda» queda como incompatibilidad de solape ([PREGUNTA 10] b).
- Regla 11 (M5 aceptada: el ancla es el `edificio_de_trabajadores`): se concreta como **edificio de trabajadores en una zona urbana de dominio minería**, que da el aforo de mineros; la «demanda» (celdas elegibles) pasa a ser el **contenido** de la zona de explotación (M11).
- Reglas 6, 9 y 10: «su zona» → la zona urbana del minero para el destino y el hueco; las celdas, de las zonas de explotación asignadas.
- Regla 15 (MVP): añadir la zona urbana de dominio minería; `pila_de_material` (pregunta 4 aceptada) va en esa zona urbana.
- Edificio Anegado: el aforo de la zona baja a 0 y los mineros quedan sin puesto (antes: *Falta el elemento ancla*; ahora: *Sin aforo*).

**`colonos/ciclo-de-vida`**
- Regla 19 y requisito 20: el Bosque de difuntos pasa a **zona de explotación sin trabajo** ([PREGUNTA 14] a), que resuelve lo que su requisito dejaba a zonas («si admite solapamiento con otras zonas»: sí con zonas urbanas; con otras de explotación, según [PREGUNTA 10]).

**Requisitos a especificaciones aún sin escribir**
- `agricultura/cultivos`: dominio `agricultura`; tipo de explotación `cultivo` con sus bancales como contenido (no como subzonas urbanas, que es lo que hoy dice zonas en «Dependen de zonas»); su `m2_por_trabajador` y el recuento de contenido por temporada; edificio de trabajadores en zona de agricultura (granja). `agricultura/ganaderia`: si el corral es subzona urbana o zona de explotación (pastos), decidirlo allí.
- `produccion/procesos-y-subproductos`: declarar por tipo de edificio o subzona de proceso sus `puestos_proceso`, su dominio, su categoría y atributos; las prioridades por proceso (ya pedidas) se usan también en [PREGUNTA 13].
- `logistica/transporte` y `colonos/transporte`: porteadores del dominio logística y acarreo propio de cada dominio ([PREGUNTA 2]); viaje a zonas de explotación lejanas.
- `partida/inicio-y-fin`: el campamento como zona urbana implícita (M19), `aforo_inicial_campamento`, su comedor y su almacenamiento inicial (comida y leña).
- `progresion/*`: cada dominio tecnológico nuevo declara su dominio de zona, sus tipos de explotación y sus edificios de proceso.
- `interfaz/capas-de-informacion` y la extensión de zonas de `herramientas-de-trazado`: [PREGUNTA 8].
- **Mapa de sistemas** (principal): las dependencias zonas → trabajo → obras y recolección/minería cambian de forma; el campamento entra en inicio y fin.

---

## 6. Cómo lo vería el jugador, y riesgos

**Sin tocar nada a mano.**
1. **Día 1.** Doce colonos en el campamento. El jugador dibuja una zona de recolección sobre la nopalera y una de tala junto al soto. Sin más órdenes (asignación automática al campamento, [PREGUNTA 12]), a las 07:30 salen colonos hacia las dos; los troncos y las tunas llegan a la pila del campamento.
2. **Primera caseta.** Dibuja una zona urbana de madera junto al soto, con una caseta de 4 × 6 y una pila. Al terminarla, la zona de tala pasa sola a la zona de madera (la más cercana con aforo) y el campamento pierde 6 plazas (FM6). Ve a seis leñadores comer a mediodía en la caseta y la leña crecer en su pila.
3. **Serrería.** Coloca una serrería de 2 puestos en la zona de madera: dos leñadores pasan a serrar, y ve menos hachas en el soto y tablas junto a la serrería. Si quiere más leñadores, amplía el aforo con otra caseta.
4. **Cantera.** Dibuja una zona urbana de minería y una de extracción sobre el afloramiento; los mineros pican y llevan la piedra a su pila de material.

**Si quiere controlar.** Abre la zona de madera y, en la sección de asignación manual, pone el cupo de la serrería a 1, o fija a la carpintera más hábil en la serrería. Nada de eso es necesario.

**Lo que lee en el mundo.** Colonos sentados en casa a media mañana: sobra aforo o falta explotación (el panel dice cuál). Un soto sin hachas: la zona de tala no tiene capacidad (todos los chopos en rebrote). Una caseta vacía a mediodía: no hay trabajadores en esa zona.

**Riesgos.**
- **R1. La asignación manual invita a la microgestión.** Contrario al espíritu del pilar 2 si se vuelve la forma eficaz de jugar. Mitigación: la automática debe ser buena por sí sola (playtest: una colonia sin ningún ajuste manual tiene que funcionar); la sección manual va plegada.
- **R2. Dos capas de zona son más difíciles de leer.** Mitigación: patrones distintos en la capa de zonas y paneles separados ([PREGUNTA 8]); una zona de explotación siempre dice a qué zonas urbanas sirve.
- **R3. Transición del campamento confusa.** Si la zona de tala no pasa sola a la caseta, los leñadores nuevos no tienen trabajo y el campamento ya no tiene aforo. Mitigación: asignación automática dinámica ([PREGUNTA 12] a).
- **R4. Vaivén de puestos.** La capacidad por contenido baja con cada árbol talado y el aforo cambia cuando aparece un serrador apto (un leñador pierde el puesto). Mitigación: el contenido se fija por franja (M11); los cambios por aforo son forzados pero no encadenados (trabajo, regla 10); medirlo en el soak (cambios forzados por colono y año).
- **R5. Viajes largos.** Una zona de explotación lejos de su zona urbana cuesta horas de camino y la comida de la jornada obliga a volver a la caseta. Es física y se ve; el jugador lo corrige con caminos o con una zona urbana más cerca. Vigilar que no haga inviable la primera cantera.
- **R6. Balance del arranque.** El campamento quita el edificio de trabajo del camino crítico del día 31 (recolección, F4): la partida puede volverse más fácil. Recalcular con el soak; `aforo_inicial_campamento` es la palanca.
- **R7. Coste por paso.** FM5 recorre pares (zona urbana, zona de explotación) por rondas; con cientos de zonas sigue siendo barato, pero el ADR debe evitar recalcular capacidades por paso (contenido por franja, M11).
- **R8. Tensión con textos aprobados y con la descripción** (sección 4.7 y 4.8). Hasta que se propaguen, los documentos se contradicen.

---

## Pendiente de arquitectura (→ ADR)
- Representación de las dos capas de zona por celda (zona urbana y zonas de explotación, con solape si se elige) y su consulta.
- Cálculo de aforo, genéricos y capacidad al leerse, y del contenido por franja, sin recorrer zonas enteras cada paso.
- Guardado de asignaciones (automáticas y manuales), cupos, fijaciones y exclusiones con identificadores estables.
- Orden de los sistemas en la fase 2 (M22) dentro del ADR del orden de procesos.

## Preguntas abiertas

1. **[PREGUNTA 1] ¿Quién construye?** (a, recomendada) dominio `construccion`: constructores de casetas de construcción sobre todas las obras, más el campamento; (b) cada zona urbana sus obras y el resto el campamento; (c) cualquier colono sin puesto, como hoy.
2. **[PREGUNTA 2] ¿Quién acarrea?** (a) todo el dominio `logistica`; (b, recomendada) mixto: cada dominio lleva lo suyo a su pila, logística entre almacenes y a obras, el campamento todo mientras tenga aforo; (c) solo los genéricos de cada zona, sin logística.
3. **[PREGUNTA 3] Del campamento a zonas con dominio.** (a) aforo fijo permanente; (b, recomendada) aforo que se descuenta con el de las zonas con dominio (FM6); (c) por dominio; (d) el jugador levanta el campamento.
4. **[PREGUNTA 4] Edificio de proceso de otro dominio.** (a) se rechaza; (b, recomendada) se permite y descuenta aforo; (c) se permite sin puestos.
5. **[PREGUNTA 5] Fijado a mano y aforo que cambia.** (a, recomendada) se respeta mientras haya plaza; los que no caben quedan «fijados, sin plaza», empezando por el último fijado; (b) siempre, aunque supere el aforo; (c) la fijación se borra.
6. **[PREGUNTA 6] Aprendices y puestos manuales.** (a, recomendada) los manuales no cuentan para aprendices y no se gradúan; (b) un fijado puede ser aprendiz y la graduación lo libera; (c) sin aprendices donde haya asignación manual.
7. **[PREGUNTA 7] Genérico sin zona de explotación.** (a, recomendada) la plaza queda vacía y el colono, libre para otros puestos; (b) acarrea o ayuda en obras; (c) se le asigna sola la explotación compatible más cercana.
8. **[PREGUNTA 8] Panel.** (a, recomendada) paneles de zona urbana y de zona de explotación, con la asignación manual plegada y «fijar aquí/quitar» en la ficha del colono; (b) además una pantalla global de trabajo; (c) solo la pantalla global.
9. **[PREGUNTA 9] Comida de la jornada.** (a, recomendada) en el edificio de trabajadores, de la fuente más cercana a él; (b) despensa del edificio abastecida por transporte; (c) ración desde casa.
10. **[PREGUNTA 10] Solape de zonas de explotación.** (a) no; (b, recomendada) sí entre tipos compatibles de `data/` (tala con recolección), no con extracción ni cultivo; (c) sí, sin restricción.
11. **[PREGUNTA 11] Celdas de explotación bajo edificios y pilas.** (a, recomendada) exclusión derivada, sin rechazo; (b) rechazo al colocar; (c) recorte permanente.
12. **[PREGUNTA 12] Asignación por defecto de una zona de explotación.** (a, recomendada) automática y dinámica a la zona urbana compatible más cercana con aforo, o al campamento; la manual queda fija; (b) siempre manual; (c) automática a todas las compatibles.
13. **[PREGUNTA 13] Aforo escaso: proceso o genérico.** (a, recomendada) por prioridad, y en empate el proceso; (b) siempre el proceso; (c) siempre los genéricos.
14. **[PREGUNTA 14] Bosque de difuntos.** (a, recomendada) zona de explotación sin trabajo; (b) zona urbana con dominio funerario; (c) tercera clase de zona.
15. **[PREGUNTA 15] Edificio de trabajadores en zona sin dominio.** (a, recomendada) aforo solo para puestos de proceso; (b) se rechaza; (c) genéricos de todo, como el campamento.
16. **[PREGUNTA 16] Cambiar el dominio con trabajadores.** (a, recomendada) se permite: cambio forzado de genéricos y se desasignan las explotaciones incompatibles; (b) se rechaza; (c) se permite y las asignaciones incompatibles se conservan inactivas.
17. **[PREGUNTA 17] «Quitar» un colono.** (a, recomendada) exclusión persistente hasta que el jugador la quite; (b) lo libera una vez; (c) exclusión temporal.
18. **[PREGUNTA 18] Ampliar el edificio de trabajadores en el MVP.** (a) sí, obra de ampliación; (b, recomendada) en el MVP se construyen más; ampliar llega con la planta libre.
19. **[PREGUNTA 19] Dominio y categoría.** (a, recomendada) separados: el dominio agrupa procesos y cada puesto conserva su categoría; (b) uno a uno.
