---
titulo: Inicio y fin de la partida
sistema: partida/inicio-y-fin
estado: aprobado
fecha: 2026-12-30
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md, docs/10-sistemas/colonos/necesidades/especificacion.md, docs/10-sistemas/colonos/trabajo/especificacion.md, docs/10-sistemas/produccion/recoleccion/especificacion.md, docs/10-sistemas/logistica/almacenamiento/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md]
---

# Inicio y fin de la partida

> **Cambio admin 2026-12-30** (decisión del usuario del 2026-12-30: «la comida se estropea» y «el nopal tiene dos caras»; `production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md`). La comida inicial se estropea y la nopalera es de 1.200 (regla 7). Vale para cuando entren plantas y colonos: el MVP sigue siendo solo hierba. Datos y código, pendientes en `production/epics/comida-y-nopal.md`. Las cifras nuevas son cuentas de papel, sin medir en el juego.

## Resumen
Define cómo nace una partida y cómo termina. Al crear la partida el jugador elige solo la semilla y el tamaño del mapa (4 km de referencia en el MVP); el sistema encadena la generación del valle, el asentamiento del agua, la creación del campamento con sus 12 fundadores y sus existencias (comida para 30 días, 540 kg naturales = 3.287 kg en el mundo, y 1 m³ natural de leña = 6,09 m³ en la pila; `data/` en unidades naturales y k una sola vez, regla 7), y entrega la partida en pausa, en el año 1, primavera, día 1. El único final es la extinción de la colonia (D4): cuando `colonos/ciclo-de-vida` publica «Colonia extinta», la partida termina, se detiene el tiempo y se muestra un resumen. No hay victoria ni otra derrota.

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `MVP` · Depende de: `mundo/generacion-del-mapa, colonos/ciclo-de-vida, colonos/necesidades, colonos/trabajo, produccion/recoleccion, logistica/almacenamiento, partida/tiempo, agua/hidrologia` · Pilares: `Condiciones, no órdenes; Una comunidad de generaciones; el estado del mundo se ve en el mundo`

## Origen en la descripción
- §5 «Inicio configurable (D11, D19)»: el jugador elige semilla y tamaño del mapa (4 a 8 km); colonos, recursos y dureza son fijos por ahora.
- §5 «Inicio garantizado (D39)» y «Estado inicial»: punto de inicio llano junto al cauce; casi un erial.
- §6 «Inicio»: 12 colonos de 16 a 45 años, atributos aleatorios, no configurable (D19).
- §3 «Fracaso (D4)» y §1 «Sin objetivo impuesto»: la partida termina solo si la colonia se extingue.
- §5 «Tiempo (D18)»: un día de 4 minutos, estación de 15 días, año de 60.

## Visión general
Este sistema es la puerta de entrada y de salida. No simula nada propio: **orquesta** la creación (llama a generación, hidrología, ciclo de vida, necesidades, almacenamiento y tiempo, en ese orden) y **lee** un solo estado al final (Colonia extinta). Lo que fija él mismo es corto: la semilla y el tamaño que pide al jugador, el número y las edades de los fundadores, el campamento y su aforo, y qué pasa al extinguirse la colonia.

El arranque es deliberadamente exigente pero justo: la comida alcanza casi hasta el día 30, la leña de la pila cubre los primeros días de frío y la nopalera de arranque cubre el puente hasta la primera cosecha, siempre que el jugador asigne la recolección a tiempo (antes del día ~26–28), seque la fruta y tenga pronto una despensa (recolección, F4). Nada de esto es un tutorial ni un aviso: el mundo y las pilas lo cuentan.

## Fantasía del jugador
Un grupo de refugiados llega al valle al amanecer del primer día de primavera. Doce personas distintas, con sus edades y sus manos, duermen al raso junto a una pila de leña y unos sacos de comida, y el valle es casi un erial. El jugador decide dónde empezar a transformarlo. Si fracasa, no hay pantalla de «has perdido» con puntos: la última persona muere, se planta su árbol y el valle queda ahí, mostrando lo que se hizo.

## Diseño detallado
### Reglas
1. **Entradas de la creación** (D11, D19). El jugador elige solo dos cosas: la **semilla** (texto) y el **tamaño del mapa** (`tamano_mapa_m`; en el MVP solo 4 km, tamaños de 4 a 8 km fuera del MVP, generación regla 10). Colonos, recursos y dureza son fijos y no se ofrecen.
2. **Semilla propuesta.** La pantalla propone una semilla aleatoria **visible** que el jugador puede cambiar o repetir (repetirla = sortear otra semilla; generación, caso «semilla vacía»). El azar de esa propuesta se toma en `src/Game` (presentación) y nunca en `src/Simulation`: la simulación recibe siempre un texto y no usa `DateTime` ni `Random` global. Una semilla vacía o solo de espacios no llega a la simulación: la pantalla no deja crear con ella y repone una propuesta. La normalización (NFC, recorte de espacios) es de generación (regla 1); este sistema pasa el texto tal cual lo escribió el jugador.
3. **Tamaño.** Si el tamaño recibido no es válido para el MVP (≠ 4 km), se rechaza al crear (generación, caso del tamaño): la pantalla del MVP muestra el tamaño fijo y no lo deja editar.
4. **Secuencia de creación** (orden fijo, determinista):
   1. Validar los datos activos (al arrancar; CLAUDE.md). Con datos inválidos no se crea la partida.
   2. Generación del valle: terreno, agua estática, punto de inicio con su rellano, plantas de arranque (con la leña de arranque `lena_arranque_min_m3` y la nopalera de arranque) (generación reglas 7 y 8).
   3. **Asentamiento del agua** (hidrología regla 16): el tiempo está en Detenido; fecha y hora fijas en el año 1, primavera, día 1, `hora_inicio_h`.
   4. Crear el **campamento** en el punto de inicio (regla 5) con su almacenamiento y sus existencias (regla 7).
   5. Crear a los **fundadores** (regla 8), con `crear_colono_inicial(edad)` de ciclo de vida.
   6. Pasar el tiempo a **En pausa** (tiempo, estados). La velocidad elegida es 1x.
   El paso 5 usa claves de azar derivadas de la semilla (el campamento y sus existencias no sortean nada); la creación entera no consulta ningún reloj ni azar externo.
5. **El campamento** (decisión del usuario, 2026-11-27: un campamento, un punto del valle). Es un único punto situado en el punto de inicio (en el rellano de generación). Hace tres papeles, cada uno definido por otra especificación:
   - **Hogar por defecto** de los colonos sin plaza (necesidades regla 8 del hogar): duermen al raso con `factor_descanso_al_raso`.
   - **Zona urbana implícita** con aforo `aforo_inicial_campamento` (= los colonos iniciales; trabajo F del aforo, que lo descuenta al crecer las zonas con dominio). Actúa como un **edificio de trabajadores**: sus **genéricos hacen de todo** el dominio que se le asigne (tala, recolección…), con comedor del mediodía (recolección Q10) y almacenamiento propio.
   - **Almacenamiento inicial** (regla 6).
   - **Plazas de concepción** (E-A10; decisión del usuario, 2026-11-30: el campamento exige plaza libre para concebir): `plazas_campamento` = 12 (`data/`). Son plazas de refugio, no de trabajo: no bajan al crecer las zonas con dominio (el aforo de trabajo, sí). Una plaza libre es `plazas_campamento` menos los colonos Vivos cuyo hogar es el campamento; ciclo de vida (regla 15.3) la comprueba al concebir y este sistema solo define el dato. Con 12 fundadores el campamento está lleno desde el primer paso: nadie concibe allí hasta que una vivienda libere a alguien. (decisión del usuario, 2026-11-30: valor 12 = colonos iniciales; el ajuste fino queda para el soak).
6. **Pila del campamento: dos `pila_exterior`** (una para leña y madera, otra para la comida; almacenamiento; recolección R21 y R24). El campamento es la única zona urbana con pila desde el día 1 y es el destino de lo que recogen sus genéricos (recolección regla 8). Sus **límites por defecto** son `limite_lena_campamento_m3` = 24,4 m³ de leña y `limite_madera_campamento_m3` = 36,5 m³ de madera (4,0 y 6,0 × k desde el Cambio admin 2026-11-30, coherentes con la leña inicial de 6,09 m³) (valores provisionales hasta el soak; son de recolección, aquí solo se aplican). La comida se guarda en `pila_exterior`, que la admite (almacenamiento; necesidades regla 9). (Decisión del usuario, 2026-11-30: la pila del campamento son dos `pila_exterior` separadas, una para leña y madera y otra para la comida; la `pila_de_material` es solo para piedra y tierra, de minería.)
   - **Tipo de pila (decisión del usuario, 2026-11-30):** según `logistica/almacenamiento` (regla 2), la `pila_de_material` solo admite piedra y tierra. El campamento tiene dos `pila_exterior` separadas: la de leña y madera (junto al punto de inicio) y la de comida.
   - **Suelo que ocupa** (almacenamiento F1: `V_cap = A × altura_pila_m`, F2: m³ aparentes = m³ × `volumen_apilado_m3_por_unidad`). Con `altura_pila_m` = 1,5, leña a 2,0 y madera a 1,5: 24,4 × 2,0 = 48,8 y 36,5 × 1,5 = 54,75, en total 103,55 m³ aparentes, que a 1,5 m de altura piden 103,55 / 1,5 = **69,03 m²**. La pila de leña y madera reserva **70 m²** (70 celdas de 1 m, un rectángulo de 7 × 10 celdas; capacidad 105 m³ aparentes) desde el primer paso, con los dos límites llenos a la vez. Las existencias iniciales (6,09 m³ de leña = 12,18 m³ aparentes) cubren 8,12 m² y el montón crece sobre el resto. La comida (3.287 kg) vive en **su propia `pila_exterior`, contigua a la de leña y madera**, sin reserva por límite (sin tope por defecto): 3.287 kg × 0,0025 m³ aparentes/kg (factor de apilado de la comida) = 8,2 m³ aparentes, que a 1,5 m de altura piden 5,48 m², es decir **6 celdas** (rectángulo de 2 × 3) al empezar; crece solo si el volumen aparente lo pide. (Decisión del usuario, 2026-11-30: 6 celdas contiguas a la pila de leña y madera, factor 0,0025 tomado de la escala de almacenamiento.)
   - **Dónde se coloca:** en el rellano de generación, con un lado contiguo a la celda del punto de inicio y sin cubrirla ni pisar el agua, un camino ni la pila de comida, de modo que los 12 fundadores que duermen al raso en el punto de inicio tengan la pila a un paso. Si el rellano no admite el rectángulo de 7 × 10 celdas, se usa la forma de 70 celdas de 4 vecinos más compacta junto al punto de inicio, en orden determinista de celda. Las celdas de la pila no admiten edificios, caminos ni terraformación (almacenamiento, regla 1). (Decisión del usuario, 2026-11-30: 70 m² reservados contiguos al punto de inicio, rectángulo de 7 × 10 si cabe; el lado concreto lo fija generación al elegir el rellano.)
7. **Existencias iniciales** (decisión del usuario, 2026-11-27). En el campamento, desde el primer paso y reservables (necesidades requisito 10):
   - **Escala (decisión del usuario, 2026-11-30, E-B2):** todos los valores de `data/` están en **unidades naturales** (por día natural). k = `factor_calendario` (6,0875) se aplica en un solo sitio: al crear la existencia en el mundo (este sistema multiplica una vez la cantidad natural por k) y, después, al retirar o avanzar en la simulación (necesidades, regla 21). Nunca se guarda un valor ya multiplicado en `data/` ni se multiplica una segunda vez lo que ya está en el mundo.
   - **Comida** para `dias_comida_inicial` días de la colonia entera (F1): 540 kg naturales con 12 colonos = **3.287 kg** en la pila (× k). Es grano. Dura casi 30 días, algo menos por lo que se estropea (recursos, regla 11) y por la semilla que se siembre; sin contar eso, hasta el final del día 30, con el primer día de hambre el 31 y, sin ninguna fuente, la colonia muere hacia el día 41.
   - **Leña**: `lena_inicial_campamento_m3` = 1 m³ natural → **6,09 m³** en la pila (× k; necesidades D3). Los árboles de `lena_arranque_min_m3` = 7 m³ naturales (generación; **~42,6 m³** en el mundo, unos 213 chopos) son **árboles en pie** (hay que talarlos) y **no** cuentan como existencias.
   - Ninguna otra: ni madera, ni herramientas, ni semillas (D19: «los recursos son fijos»; las reservas configurables, fuera del MVP, generación).
8. **Fundadores** (ciclo de vida regla 24; D19). Se crean `num_colonos_iniciales` = 12 colonos, uno por llamada a `crear_colono_inicial(edad)`, con la edad de F2 (16 a 45 años). Sin padres, sin parentesco entre sí, sin parejas ni gestaciones de partida (decisión del usuario, 2026-11-27, pregunta 9 de ciclo de vida). Los atributos innatos y el nombre los pone ciclo de vida y atributos, no este sistema; el sexo y la orientación los sortea ciclo de vida, por fundador, con `prob_mujer` y `pesos_orientacion` (ciclo de vida, reglas 12 y 24; decisión del usuario, 2026-12-06, S3). Este sistema no elige sexo ni orientación. Se crean en un orden fijo (índice 1 a 12), que fija sus identificadores.
9. **Primer día y primer año.** Los fundadores empiezan en el año 1, primavera, día 1, a `hora_inicio_h` (06:00 por defecto). El primer día es parcial (tiempo regla 3): sus tasas lentas y la edad avanzan solo desde esa hora; la muerte, la pareja y la concepción de ese día usan solo esa parte (ciclo de vida caso 15). **El primer año nunca es seco** (hidrología reglas 3 y 16: empieza en primavera con `nivel_acuifero_inicial_frac`; el pico de crecida nunca cae en el día 1): este sistema no lo calcula, solo depende de que el asentamiento se haga antes del arranque.
10. **El único final: la extinción** (D4). Cuando ciclo de vida publica **Colonia extinta** (ningún colono Vivo tras aplicar una muerte, regla 23), este sistema:
    1. marca la partida como **Terminada** y la causa como `extincion`;
    2. pide a tiempo pasar a En pausa y no permite reanudar el avance normal desde la pantalla de final (regla 11);
    3. recoge el **resumen del final** (regla 12) y lo muestra.
    No existe otra condición de fin: no hay victoria, ni derrota por recursos, ni por tiempo, ni por población baja mientras quede un colono Vivo.
11. **Qué pasa después de la extinción** (decisión del usuario, 2026-11-29). La partida queda en pausa, con una pantalla de final y tres opciones: **seguir observando** (cierra el panel y deja el tiempo **En pausa** hasta que el jugador lo reanude; entonces mira cómo evoluciona el valle sin colonos; la partida sigue Terminada y ya no puede cambiar su resultado; en este modo no hay herramientas que modifiquen el mundo, solo cámara, capas de consulta y control del tiempo), **nueva partida** y **salir al menú**. Encaja con el pilar «el estado del mundo se ve en el mundo» y con la regla 19 de ciclo de vida (el mundo sigue).
12. **Resumen del final** (contenido; decisión del usuario, 2026-11-29). Muestra: semilla y tamaño, fecha de la extinción (año, estación, día), días de juego vividos (el contador de días de la fecha, día entero en curso; decisión del usuario, 2026-11-30), máxima población alcanzada, total de colonos nacidos (sin contar a los `num_colonos_iniciales` fundadores) y fallecidos (fundadores incluidos, de modo que fundadores + nacidos − fallecidos = 0) y el nombre y la edad del último colono. Todo es lectura de estados que ya existen; no introduce estadísticas nuevas ni puntuación (D4: sin objetivo ni medida impuesta).
13. **Mods y guardado.** La creación usa los datos y mods activos (generación regla 1); el guardado registra la semilla, el tamaño, los mods y sus versiones (CLAUDE.md). El estado Terminada y su resumen son parte del estado guardado → `partida/guardado` (regla 22; cambio admin 2026-12-03).

### Estados y transiciones
Estado de la partida (lo posee este sistema; el del tiempo es de `partida/tiempo`):

| Estado | Qué significa | Entra por | Sale por |
|---|---|---|---|
| Sin partida | Menú; nada creado | Arranque; «Salir al menú» | Crear partida |
| Creando | Secuencia de la regla 4 (tiempo Detenido) | Crear partida con entradas válidas | Fin del asentamiento y de la creación → En curso; error → Sin partida |
| En curso | Partida jugable | Fin de la creación; cargar una partida no terminada | Colonia extinta → Terminada; salir al menú |
| Terminada | Colonia extinta; resumen visible | Colonia extinta (regla 10) | Nueva partida; salir al menú; (observando) sigue Terminada |

Cargar una partida Terminada entra directamente en Terminada, en pausa, con su resumen (`partida/guardado`, regla 22).

### Interacción con otros sistemas
- **generacion-del-mapa:** recibe semilla y tamaño; entrega el punto de inicio, el rellano y las plantas de arranque (con la nopalera y la leña de arranque). Este sistema no genera nada.
- **hidrologia:** hace el asentamiento (tiempo Detenido); el primer año empieza en primavera y nunca es seco.
- **ciclo-de-vida:** ofrece `crear_colono_inicial(edad)` y el estado Colonia extinta; este sistema decide número y edades y reacciona a la extinción.
- **necesidades:** pide el campamento (hogar por defecto) y las existencias iniciales de comida y leña.
- **trabajo, recoleccion, almacenamiento:** el campamento como zona urbana implícita y edificio de trabajadores; su pila y sus límites.
- **colonos/transporte (C-A5, recomendada del informe):** este sistema emite, por cada fundador creado, el comando de colocación en el punto de inicio a `colonos/transporte` (su regla 1: transporte no crea ni retira colonos; solo aplica los comandos de los emisores, que son este sistema para los fundadores y ciclo de vida para nacidos y difuntos). Este sistema no coloca ni mueve a nadie.
- **ciclo-de-vida (E-A10):** lee de aquí `plazas_campamento` para la regla 15.3 (concepción con hogar en el campamento).
- **tiempo:** pasa a En pausa tras crear la partida; se detiene al terminar.
- **interfaz (por especificar):** pantalla de creación y pantalla de final.

## Fórmulas
### F1. Comida inicial
`comida_inicial_natural_kg = dias_comida_inicial × num_colonos_iniciales × consumo_comida_kg_dia`
`comida_inicial_mundo_kg = comida_inicial_natural_kg × k`

| Variable | Significado | Unidad | Rango | Fuente |
|---|---|---|---|---|
| `dias_comida_inicial` | Días de la colonia entera cubiertos | días | 1–60 | necesidades (30) |
| `num_colonos_iniciales` | Fundadores | colonos | 1–50 | este sistema (12) |
| `consumo_comida_kg_dia` | Consumo **natural** por colono y día natural | kg | > 0 | necesidades F6 (1,5) |
| `k` | `factor_calendario` | — | > 0 | tiempo / necesidades (6,0875) |

Ejemplo (E-B2, decisión del usuario, 2026-11-30): el dato es **1,5 kg naturales**. 30 × 12 × 1,5 = **540 kg naturales**; × k = **3.287 kg** en la pila del mundo. (El mundo retira 1,5 × k = 9,13 kg por colono y día de juego, necesidades F6 y regla 21; 9,13 es el resultado de aplicar k, no el dato.) Sin contar el deterioro ni la semilla, último día con comida: el día `dias_comida_inicial` (30); primer día de hambre: 31: **la fecha no cambia**. Con 1 colono: 45 kg naturales (274 en el mundo); con 50: 2.250 (13.696). Si necesidades cambia su consumo o k, la comida inicial se recalcula sola (no hay 3.287 en el código).

### F2. Edad de un fundador
`edad_i = edad_min_fundador + floor(u_i × (edad_max_fundador − edad_min_fundador + 1))`, con `u_i` ∈ [0, 1) sorteado con la clave (semilla, «fundador», i) para i = 1…`num_colonos_iniciales`.

| Variable | Significado | Unidad | Rango | Fuente |
|---|---|---|---|---|
| `edad_min_fundador` | Edad mínima | años | 16–45 | este sistema (16) |
| `edad_max_fundador` | Edad máxima | años | ≥ mínima | este sistema (45) |
| `u_i` | Sorteo uniforme de la clave | — | [0, 1) | azar con semilla |

Ejemplo: `u = 0` → 16; `u = 0,999…` → 45; `u = 0,5` → 16 + floor(0,5 × 30) = 31. Salida entera de 16 a 45 (30 edades posibles). Decisión del usuario, 2026-11-29: sorteo uniforme, sin reparto fijo ni garantía de jóvenes.

### F3. Aforo inicial del campamento
`aforo_inicial_campamento = num_colonos_iniciales` (trabajo F del aforo; el campamento acoge a los 12 al empezar).

Ejemplo: 12 → 12 plazas; con 12 fundadores, ninguno queda sin puesto genérico al empezar. Si el dato cambia a menos de `num_colonos_iniciales`, sobran colonos sin aforo (inactivos por falta de plaza de trabajo, no de refugio): la validación avisa (Parámetros).

## Casos límite
1. **Semilla vacía o solo espacios:** la pantalla no crea y repone una propuesta (regla 2). Si aun así llega a la simulación, se rechaza con error; no se sustituye por ninguna semilla oculta.
2. **Tamaño distinto de 4 km en el MVP:** se rechaza (generación). La pantalla no lo ofrece editable.
3. **Datos inválidos (por ejemplo, `edad_max_fundador` < `edad_min_fundador`, `dias_comida_inicial` ≤ 0, `num_colonos_iniciales` = 0):** la validación al arrancar lo rechaza; no se crea la partida (regla 4.1).
4. **Fallo de generación o de asentamiento:** estado Creando → Sin partida con el error visible; no se deja una partida a medias.
5. **Misma semilla, tamaño y datos:** mismo valle, mismos fundadores (edades, nombres, atributos) y mismas existencias (determinismo, regla 4).
6. **Los doce fundadores sin ninguna pareja posible de mujer y hombre compatibles** (falta una mujer que admita hombres o un hombre que admita mujeres; con `prob_mujer` = m y la parte homosexual g, probabilidad `(1 − m(1 − g))¹² + (1 − (1 − m)(1 − g))¹² − g¹²`: con m = 0,5 y pesos 90/5/5, 2 × 0,525¹² ≈ **1/1140**; solo por el sexo, 1/2048), o sin ninguna pareja viable: la colonia no puede crecer y se extinguirá por vejez. Es legítimo, no se fuerza ningún reajuste del sorteo (Decisión del usuario, 2026-11-29: no forzar.)
7. **Comida o leña sin cubrir el calendario:** si el jugador no asigna la recolección antes del día ~26–28, hay hambre el día 31 y la colonia muere hacia el 41 (necesidades regla 15; recolección tabla d). No hay red de seguridad: es la dureza fija del arranque (D19). Este sistema no emite avisos sobre ello (el mundo sorprende, sin predicciones). Desde el 2026-12-17 la partida empieza con los doce fundadores **sin trabajo** hasta que el jugador los asigne (`colonos/trabajo`, reglas 36, 39 y 42), y SimCli y el soak necesitan un guion de asignaciones (regla 43). **La partida nueva empieza en pausa, con la lista de los doce fundadores abierta** para asignarlos (decisión del usuario, 2026-12-17; no es un aviso ni predice nada, y se puede cerrar sin asignar). Uno de los fundadores es maestro cantero (`colonos/atributos-y-habilidades`, regla 13).
8. **El último colono muere en el mismo paso en que nace un hijo o hay una gestación en curso:** ciclo de vida aplica las muertes antes que los nacimientos (C17) y publica Colonia extinta al quedar 0 Vivos; el nacimiento pendiente no se crea, y una gestación cuya gestante muere se pierde con ella. La partida termina (decisión del usuario, 2026-11-29: la extinción es definitiva y el hijo de ese paso no se crea; aclaración propuesta a ciclo de vida).
9. **Todos los colonos mueren en el mismo paso:** una sola extinción (se publica una vez); el resumen nombra como «último colono» al de menor identificador entre los fallecidos en ese paso (orden determinista).
10. **Extinción durante el asentamiento o con el tiempo En pausa:** imposible durante el asentamiento (no hay pasos); en pausa no hay pasos, así que no se produce.
11. **Extinción a 50x:** el paso en que ocurre se publica como cualquier otro; el cambio a En pausa es el de «pausa por aviso crítico» (tiempo regla 9) sin enfriamiento: la partida Terminada no se reanuda salvo con la opción «seguir observando» (regla 11).
12. **Cargar una partida Terminada:** entra En pausa y Terminada (regla 13).
13. **Crear una partida nueva con otra en curso:** pide confirmación y descarta la actual. La confirmación se extiende a «Nueva partida» y a «Salir al menú» desde Terminada. No aparece si la partida está **sin cambios** según `partida/guardado`, regla 17, y ofrece guardar antes: «Guardar y crear» o «Guardar y salir» (guardado, reglas 9 y 19; la acción solo continúa si el guardado termina bien; cambio admin 2026-12-03). La de «Nueva partida» se pide **una sola vez, al pulsar «Crear»** en la pantalla de creación, no al abrirla.

## Dependencias
| Sistema | Tipo | Qué usa este sistema | Qué le da | Estado |
|---|---|---|---|---|
| mundo/generacion-del-mapa | Fuerte | Valle, punto de inicio, rellano, plantas de arranque (nopalera y leña de arranque) | Semilla y tamaño | Aprobada |
| colonos/ciclo-de-vida | Fuerte | `crear_colono_inicial(edad)`; estado Colonia extinta; población | Número y edades de fundadores; `plazas_campamento` | Aprobada |
| colonos/necesidades | Fuerte | Hogar por defecto, `dias_comida_inicial`, consumo, `lena_inicial_campamento_m3` | Campamento y existencias iniciales | Aprobada |
| colonos/trabajo | Fuerte | Campamento como zona urbana con aforo y genéricos | `aforo_inicial_campamento` | Aprobada |
| produccion/recoleccion | Fuerte | Pila del campamento y sus límites; calendario del día ~26–28 | El campamento como destino | Aprobada |
| logistica/almacenamiento | Fuerte | `pila_exterior` (dos) | Qué se guarda y cuánto al empezar | Aprobada |
| colonos/transporte | Débil | Colocación de los fundadores en el punto de inicio (C-A5) | Comando de colocación de cada fundador (regla 1 de transporte) | Aprobada |
| partida/tiempo | Fuerte | Estados Detenido / En pausa; `hora_inicio_h`; primer día parcial | Orden de pausar al terminar la creación y al extinguirse | Aprobada |
| agua/hidrologia | Débil | Asentamiento previo; primer año nunca seco | — | Aprobada |
| partida/guardado | Débil | «Guardar y crear», «Guardar y salir», marca «sin cambios», carga de Terminada | Estado Terminada y su resumen; semilla y tamaño | Aprobada |
| interfaz | Débil | — | Pantallas de creación y de final | Sin especificación |

## Parámetros (van a data/)
Los parámetros de otras especificaciones se **usan** aquí y no se redefinen (un solo dueño). Los propios son los de la tabla primera.

| Parámetro | Valor inicial | Rango | Si es alto | Si es bajo | Se usa en |
|---|---|---|---|---|---|
| `num_colonos_iniciales` | 12 | 1–50 | Arranque más fácil, comida inicial mayor | Arranque muy frágil | Reglas 7 y 8; F1, F3 |
| `edad_min_fundador` (años) | 16 | 16–45 | Menos vida laboral | Menores casi adultos | F2 |
| `edad_max_fundador` (años) | 45 | ≥ `edad_min_fundador` | Fundadores cerca de la vejez | Pocos adultos mayores | F2 |
| `aforo_inicial_campamento` | 12 (= `num_colonos_iniciales`) | ≥ 1 | Más genéricos con puesto | Colonos sin aforo | Regla 5; F3 |
| `plazas_campamento` | 12 (provisional hasta el soak) | ≥ 0 | Los hijos nacen en el campamento sin vivienda; la carencia vuelve a ser el único freno | Nadie concibe en el campamento; el crecimiento exige vivienda | Regla 5; ciclo de vida regla 15.3 |

Validación: `edad_max_fundador` ≥ `edad_min_fundador`; `aforo_inicial_campamento` ≥ `num_colonos_iniciales` (aviso si es menor); `num_colonos_iniciales` ≥ 1; `plazas_campamento` ≥ 0 (aviso si es menor que `num_colonos_iniciales`: el campamento nace sobrepoblado, sin plazas libres).

De otros sistemas (solo referencia): `tamano_mapa_m` (4.000, generación); `lena_arranque_min_m3` (7 naturales; ~42,6 en el mundo × k; generación) y `nopalera_plantas_min` (1.200 nopales; generación la pone, con su regla y tope propios); `dias_comida_inicial` (30), `consumo_comida_kg_dia` (1,5 naturales por día natural) y `lena_inicial_campamento_m3` (1 natural; 6,09 en el mundo; necesidades); `limite_lena_campamento_m3` (4,0 naturales; 24,4 en el mundo) y `limite_madera_campamento_m3` (6,0 naturales; 36,5 en el mundo; recolección R24); k = `factor_calendario` = 6,0875 (E-B2: `data/` en unidades naturales, k una sola vez, regla 7); `hora_inicio_h` (06:00; tiempo); `prob_mujer` y `pesos_orientacion` (ciclo de vida); `nivel_acuifero_inicial_frac` (0,3; hidrología). Todos provisionales hasta calibrar con el soak.

## Requisitos visuales y sonoros
- El valle se muestra al amanecer y se ve a los fundadores echar a andar (tiempo, caso 14; ciclo de luz).
- El campamento tiene que leerse en el mundo: la pila de leña y los sacos de comida son objetos visibles con su cantidad real (principio transversal: el estado del mundo se ve en el mundo). Sin marcadores ni avisos de «te quedan N días».
- La extinción se ve en el valle: el último árbol funerario plantado (ciclo de vida regla 19) y la cámara que se queda en pausa sobre el campamento o el árbol. Sonido: un cierre ambiental sin fanfarria ni música de derrota (decisión del usuario, 2026-11-29: silencio ambiental).

## Requisitos de interfaz
📌 Especificados en `partida/inicio-y-fin/pantallas.md` (la pantalla de creación y la de final son de este sistema):
- **Pantalla de creación:** campo de semilla (con la propuesta aleatoria visible, botón para repetirla y copiar la semilla), tamaño del mapa (fijo en 4 km en el MVP) y «Crear». Nada más (D19).
- **Pantalla de final:** resumen de la regla 12 y las tres opciones de la regla 11. Sin puntuación.
- **Confirmación** al pulsar «Crear» con otra partida en curso o Terminada con cambios, y al «Salir al menú» desde Terminada con cambios (caso 13; `partida/guardado`, reglas 17 y 19), con la opción de guardar antes.

## Referencias cruzadas
- generación: regla 1 (semilla), regla 8 (plantas de arranque), regla 10 (tamaños), V16 y V21.
- ciclo de vida: reglas 14, 15, 19, 23 y 24 y caso 15.
- necesidades: reglas 8, 9 y 15 de los requisitos y regla 2 de las preguntas resueltas.
- trabajo: aforo del campamento (F del aforo); recolección: R21, R24, regla 8 y tabla (d) del día 28.
- tiempo: reglas 3, 9 y 14, caso 13 (Detenido); hidrología: reglas 3 y 16.
- Descripción del juego: §3, §5 y §6; D4, D11, D19.

## Pendiente de arquitectura (→ ADR)
- Dónde vive el estado de la partida (Sin partida / Creando / En curso / Terminada) y cómo se publica a `Game` sin referenciar Godot.
- La secuencia de creación como una operación determinista en `Simulation`; el azar de la semilla propuesta, solo en `Game`.
- Formato del guardado de la partida Terminada y su resumen (con `partida/guardado`).
- Clave de azar de los fundadores y su compatibilidad entre versiones (mismo valle con la misma semilla).

## Preguntas abiertas
Sin preguntas abiertas sobre `plazas_campamento`: decisión del usuario, 2026-11-30 (valor 12, el campamento nace lleno y el crecimiento exige vivienda).

Decisión del usuario, 2026-11-30 (revisión cruzada): E-B2 opción (a), `data/` en unidades naturales y k una sola vez. C-A5 aplicada con la recomendada del informe (sin pregunta nueva de diseño).

Decisiones cerradas (usuario, 2026-11-29 y 2026-11-30; todas las recomendadas): días vividos del resumen = contador de días de la fecha, día entero en curso (regla 12); edades de los fundadores por sorteo uniforme (F2); sin forzar sexo ni orientación de los fundadores (caso 6; decisión de no forzar mantenida el 2026-12-06, S3); tras la extinción, pausa con pantalla de final y tres opciones (regla 11); contenido del resumen (regla 12); extinción definitiva aunque nazca un hijo en el mismo paso (caso 8); silencio ambiental al final; pila de material para leña y madera y pila exterior para la comida (regla 6).

### Cambio admin 2026-12-30: preguntas abiertas
- `[PREGUNTA: aplicada la recomendada — `dias_comida_inicial` sigue en 30 y no se compensa lo que se estropea]` La comida inicial dura algo menos; lo dirá el soak.
