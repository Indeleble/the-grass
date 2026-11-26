---
titulo: Recursos y materiales
sistema: produccion/recursos-y-materiales
estado: borrador
fecha: 2026-11-26
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md]
---

# Recursos y materiales

## Resumen
Catálogo único de los recursos del juego, en `data/` y con IDs estables. Fija tres reglas para todos los sistemas:
- la conservación: nada entra ni sale sin un proceso;
- las existencias de la colonia: lo almacenado, libre o reservado;
- las variantes por atributos.

Define los cuatro recursos del MVP (tierra, piedra, madera y leña, todos en m³ de volumen real) y los montones sueltos de lo que no tiene sitio.

> **Referencia rápida** — Capa: `Base` · Prioridad: `MVP` · Depende de: `partida/tiempo (débil)` · Pilares: `Pilar 3. Nada desaparece; Pilar 1. El ecosistema es la infraestructura; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción
- §4 Transversal técnico y D17: el contenido va en `data/` con IDs de texto estables, y admite mods de datos.
- §4 Zonas y producción: «Cada proceso deja subproductos con destino. El almacenamiento es local y global.»
- §7 Punto de partida: piedra, madera, fibras, cerámica. D20: ruinas con material reciclable. D21: chatarra en frío. D35: leña y carbón vegetal como únicos combustibles. D33: residuos que se acumulan donde se producen.
- Pilar 3 «Nada desaparece» y el anti-pilar «Sin recursos que aparezcan sin origen ni ciclos».
- Árbol de sistemas: subsistema creado en la revisión del árbol (C-6, 2026-11-21) como catálogo único.

## Visión general
Recursos y materiales es el catálogo único de todo lo que la colonia puede tener, mover, gastar o desechar: materias primas, productos, subproductos, residuos y combustibles. Cada recurso tiene un ID de texto estable, unas etiquetas de uso, una unidad y unas propiedades, y está definido en `data/`. Los demás subsistemas lo citan; no definen recursos por su cuenta (D17).

Además del catálogo, fija tres reglas para todo el juego:
- **Conservación.** Ningún recurso aparece ni desaparece sin un proceso que lo explique (pilar 3).
- **Existencias de la colonia.** Qué cuenta como «lo que hay», que es lo que consultan las obras, los planos y los procesos.
- **Variantes.** Cómo una misma materia puede tener variantes, como la tierra por sustrato y con suelo o sin él.

El jugador no maneja los recursos directamente (Desc §3: no mueve recursos a mano). Los ve en el mundo, en montones, acopios y almacenes, y los consulta en los paneles. Sin este subsistema cada sistema inventaría sus propios materiales, el pilar 3 no se podría comprobar y los mods no tendrían un sitio donde añadir contenido.

Esta especificación define el esquema, las reglas y los recursos que ya usan las especificaciones aprobadas: tierra, piedra, madera y leña. Los demás recursos de los borradores quedan en un inventario sin propiedades. Los definirá, con este mismo esquema, el subsistema que los produzca o los use (elección del usuario, 2026-11-26).

## Fantasía del jugador
El jugador nota los recursos; no los maneja (Visión general). La fantasía es que **todo viene de algún sitio y va a alguno** (pilar 3).

El montón de piedra junto a la terraza recién levantada tiene detrás un afloramiento rebajado. La pasarela sobre el arroyo es madera que antes era soto de ribera. La ceniza del horno acaba en el compost o se queda en el suelo, junto a él. El jugador no necesita un registro para saber de dónde salió cada cosa: lo ve en el valle (principio transversal).

La escasez también se lee en el paisaje. El primer invierno, la pila de leña baja y la ribera se ve más clara. El jugador entiende que la madera es el bosque, y que quemar es talar (D35), antes de mirar ningún número (pilar 1). Los paneles confirman lo que el mundo ya sugiere: cuánto hay, dónde está y cuánto falta para una obra.

Lo que el jugador nunca debe sentir es que un material aparece en un almacén sin que nada lo haya producido, o que un residuo se esfuma porque nadie lo recogió (pilar 3, D33).

## Diseño detallado
### Reglas
1. **Qué es un recurso.** Cada recurso se define en `data/` con:
   - un ID de texto estable (D17);
   - un nombre visible traducible;
   - una unidad;
   - una masa por unidad;
   - sus etiquetas de uso;
   - sus atributos;
   - opcionalmente, su deterioro.

   Los mods de datos añaden recursos con el mismo esquema. Un ID nunca se renombra ni se reutiliza.
2. **Validación al arrancar.** Se rechazan los datos en estos casos:
   - una unidad fuera del conjunto cerrado;
   - una masa por unidad ≤ 0;
   - una etiqueta o un atributo no declarados;
   - un valor de atributo fuera de los que declara su recurso;
   - una referencia de otros datos (especies, procesos, obras) a un ID que no existe.
3. **Unidades** (elección del usuario, 2026-11-26).
   - Cada recurso declara una sola unidad: m³, kg, l o pieza.
   - Los m³ son volumen real, sin esponjamiento: un metro cúbico excavado es un metro cúbico en el acopio y en el relleno, como ya supone el balance exacto de terraformación (regla 4).
   - Las piezas son enteras.
   - Una cantidad nunca es negativa, y sumar o restar cantidades no crea ni pierde nada (→ ADR: cantidades exactas).
4. **Atributos y variantes** (elección del usuario, 2026-11-26).
   - Un recurso declara sus atributos. Los **discretos** tienen una lista cerrada de valores y separan variantes, como el sustrato de la tierra. Los **continuos** tienen un rango y, al juntarse dos cantidades, se mezclan con la media ponderada por cantidad (F1).
   - Un **lote** es una cantidad de un recurso con un valor para cada atributo. Dos lotes con los mismos valores discretos, en el mismo sitio, son uno solo.
   - Quien pide un recurso puede fijar valores discretos (terraformación pide tierra con suelo o sin él) o aceptar cualquiera.
   - En el MVP solo hay atributos discretos. Los continuos de la tierra los definirá `mundo/suelo`.
5. **Etiquetas de uso** (elección del usuario, 2026-11-26).
   - Un recurso puede tener varias etiquetas: construcción, combustible, relleno, alimento, enmienda, forraje… La lista está en `data/` y los mods la amplían.
   - «Subproducto» y «residuo» no son etiquetas, sino el papel que tiene un recurso en un proceso concreto, y los define `produccion/procesos-y-subproductos`. El serrín es subproducto del aserrado y materia prima del compost.
6. **Conservación** (pilar 3).
   - Un recurso solo **entra** al juego de tres maneras:
     - (a) extraído del mundo por el sistema dueño de ese cambio: excavar o picar (terraformación), retirar o talar plantas (vegetación y recolección), cosechar…;
     - (b) producido por un proceso que consume otros recursos;
     - (c) como existencias de un escenario de validación o, cuando existan, como reservas iniciales de `partida/inicio-y-fin`.
   - Solo **sale** de dos maneras:
     - consumido por una obra, un proceso o una necesidad que lo declare;
     - devuelto al mundo como terreno (un relleno), enmienda u otra forma que declare su sistema.
   - Cualquier otro cambio es un error.
   - Toda entrada y toda salida llega como un comando o un evento del sistema dueño, también desde un mod. Nunca se escribe directamente sobre las existencias.
7. **Existencias de la colonia** (elección del usuario, 2026-11-26).
   - Son la suma de lo guardado en cualquier almacenamiento: los acopios de `mundo/terraformacion` y los almacenes y subzonas de almacenamiento de `logistica/almacenamiento` y `produccion/zonas`. Se cuentan por recurso y por variante, y se dividen en **libre** y **reservado**. Lo comprometido de terraformación es una forma de reservado.
   - No cuentan lo que va en tránsito, lo que ya está en una obra ni los montones sueltos, aunque sigue existiendo.
   - Un almacenamiento que su dueño marca como **no disponible** (por ejemplo, un acopio con agua: terraformación, regla 5) sigue contando, pero lo que guarda no se reserva.
   - Las existencias son de toda la colonia. Si un almacenamiento es alcanzable desde una obra lo decide `logistica/transporte`.
8. **Reservas.**
   - Un consumidor puede reservar una cantidad libre, que pasa a reservada. Nunca se reserva más de lo que hay libre.
   - Quién va primero, si la reserva es de todo o nada y de qué almacenamiento se toma lo decide cada consumidor (por ejemplo, terraformación, reglas 4 y 5).
   - Cancelar una reserva devuelve la cantidad a libre en el mismo almacenamiento.
9. **Montones sueltos** (elección del usuario, 2026-11-26).
   - Lo que se produce o se deja y no tiene sitio en ningún almacenamiento queda como montón suelto en la celda donde se produce. Por ejemplo, la leña de una planta retirada sin almacenamiento cerca, o un residuo que nadie recoge (D33).
   - Hay como mucho un montón por celda, y puede tener varios recursos.
   - Se ve, no cuenta en las existencias, no corta el paso y en el MVP el agua no lo mueve.
   - Sigue ahí hasta que `logistica/transporte` lo lleva a un almacenamiento.
   - Los efectos de un residuo acumulado (higiene, suelo, plagas, ánimo) son de `produccion/procesos-y-subproductos`, que según el mapa es el dueño de D33.
10. **Madera y leña** (elección del usuario, 2026-11-26; cierra el problema 11).
    - Son dos recursos. La **madera** son los troncos que sirven para construir. La **leña** son las ramas y la madera menuda, y es combustible.
    - Una planta talada o retirada da las dos, en las cantidades por planta que fija la lista de especies (contrato provisional con `ecologia/vegetacion`).
    - La madera se puede trocear y convertir en leña mediante un proceso de `produccion/procesos-y-subproductos`. La leña nunca se convierte en madera.
    - La madera no lleva la etiqueta combustible: para quemarla, primero se trocea (elección del usuario, 2026-11-26). Así quemar siempre pasa por la leña, y la tensión de D35 se lee en una sola pila.
11. **Deterioro** (elección del usuario, 2026-11-26).
    - El esquema admite una vida útil opcional, que depende de cómo se guarda el recurso (las condiciones las define `logistica/almacenamiento`).
    - Al caducar, un recurso no desaparece: se convierte en el recurso que declare su definición, como un residuo orgánico (pilar 3).
    - En el MVP, ninguno de los cuatro recursos se deteriora.
12. **Recursos del MVP.**

    | ID | Unidad | Etiquetas | Atributos discretos | Origen | Destino |
    |---|---|---|---|---|---|
    | `tierra` | m³ | relleno | `sustrato` (grava, arena, limo, arcilla); `suelo` (con, sin) | Excavar (terraformación) | Rellenos y elevaciones (terraformación) |
    | `piedra` | m³ | construcción | — | Picar roca (terraformación) | Muros de piedra (terraformación, caminos) |
    | `madera` | m³ | construcción | — | Plantas taladas o retiradas | Pasarelas y muros de madera (caminos, terraformación) |
    | `lena` | m³ | combustible | — | Plantas taladas o retiradas; trocear madera | La define quien queme: necesidades (calor), cocina, procesos |

    - La roca excavada nunca es tierra: sale como `piedra` (terraformación, regla 7). Los sustratos de la tierra son los cuatro de generación menos la roca.
    - La grava, la arena y la arcilla que se sacan de una cantera, de un pozo o de un depósito no son recursos aparte: son `tierra` con ese sustrato, normalmente sin suelo (elección del usuario, 2026-11-26). Un proceso que pida arcilla pide `tierra` con `sustrato` = arcilla.
13. **Lo que el jugador no puede hacer:** crear ni borrar recursos, ni moverlos a mano (Desc §3). Actúa con zonas, obras, almacenamientos y prioridades, y los colonos mueven los recursos.
14. **Ritmo.** En el MVP no hay nada que avance por tick ni por día. Las existencias cambian por evento, dentro del paso y la fase del sistema que causa el cambio (`partida/tiempo`), y en el mismo orden determinista que él. Cuando haya deterioro, avanzará por día de juego.

### Estados y transiciones
Estados de una cantidad de recurso:

| Estado | ¿Cuenta en existencias? | Pasa a | Cuando |
|---|---|---|---|
| Libre (en un almacenamiento) | Sí | Reservada | Un consumidor la reserva |
| | | En tránsito | El dueño del almacenamiento la traslada a otro (vaciar un acopio) |
| Reservada (o comprometida) | Sí, como reservada | Libre | Se cancela o se libera la reserva |
| | | En tránsito | Transporte la saca para entregarla |
| En tránsito | No | En obra o consumida | Se entrega a su consumidor |
| | | Libre | Llega a un almacenamiento |
| | | Suelta | Quien la lleva no puede dejarla en ningún sitio (provisional; lo confirma `logistica/transporte`) |
| Suelta (montón) | No | En tránsito | Transporte la recoge |
| En obra | No | Consumida | La obra termina |
| | | Libre o suelta | La obra se cancela y devuelve lo no gastado (terraformación, regla 12) |
| Consumida | No (ya no es un recurso) | — | Forma parte de una construcción, del terreno o de un producto |

Las cantidades nuevas entran como libres en un almacenamiento o como montón suelto (regla 6).

### Interacción con otros sistemas
Todo cambio llega como comando o evento. Ningún sistema escribe en las existencias de otro.

| Sistema | Entra a recursos | Sale de recursos | Dueño de la interfaz |
|---|---|---|---|
| mundo/terraformacion (aprobada) | Tierra y piedra producidas, consumos de tierra, piedra y madera; los acopios como almacenamientos, y cuáles están con agua | Catálogo (IDs `tierra`, `piedra`, `madera`, atributos); existencias libres y reservadas | Recursos: catálogo y existencias. Terraformación: acopios y orden de reservas |
| logistica/caminos (aprobada) | Madera consumida por las pasarelas | ID `madera` y existencias | Recursos |
| mundo/generacion-del-mapa (aprobada) | — | Unidad de la madera (m³); la leña no es madera | Recursos |
| ecologia/vegetacion | Madera y leña por planta (lista de especies) | IDs `madera` y `lena` | Vegetación: cantidades por planta |
| logistica/almacenamiento, produccion/zonas | Almacenamientos, su contenido y disponibilidad; condiciones de guarda | Qué se puede guardar (unidad, masa) | Almacenamiento |
| logistica/transporte | Cantidades en tránsito, recogida de montones | Masa por unidad; montones sueltos | Transporte |
| construccion/obras | Consumos de obra; devoluciones al cancelar | Existencias | Obras |
| produccion/procesos-y-subproductos | Conversiones (madera → leña), subproductos y residuos | Catálogo, etiquetas | Procesos: papeles y efectos de los residuos |
| mundo/suelo | Atributos continuos de la tierra | Atributo `suelo` | Suelo |
| interfaz/herramientas-de-trazado y paneles | — | Existencias por recurso y variante | Interfaz |
| partida/inicio-y-fin (fuera del MVP) | Reservas iniciales | Catálogo | Inicio y fin |

### Inventario de los borradores (sin definir)
Recursos que aparecen en los borradores. Tienen un ID propuesto, pero ni unidad ni propiedades: los definirá con este esquema el subsistema indicado. La grava, la arena y la arcilla no están: son `tierra` (regla 12).

| ID propuesto | Recurso | Borrador | Lo definirá |
|---|---|---|---|
| `piedra_labrada` | Piedra trabajada | zone-system §Flujos; world-generation §Ruinas | produccion/procesos-y-subproductos |
| `chatarra`, `vidrio` | Material de ruinas | world-generation §Ruinas; D20, D21 | ruinas (fuera del MVP) |
| `metal_en_bruto`, `escoria` | Fundición | zone-system §Subproductos | procesos (con tecnología) |
| `tablas`, `serrin`, `astillas`, `virutas` | Madera procesada | zone-system §Subproductos | procesos |
| `carbon_vegetal` | Combustible | D35 | procesos |
| `paja`, `residuos_vegetales`, `estiercol`, `ceniza`, `compost`, `humus` | Ciclo del suelo | zone-system §Subproductos y §Ciclos | procesos, agricultura |
| `ceramica`, `fragmentos_arcilla` | Alfarería | zone-system §Subproductos | procesos |
| `leche`, `cuajada`, `queso`, `yogur` | Leche | agriculture §Productos animales | ganadería, cocina |
| `carne`, `carne_cocinada`, `carne_ahumada`, `cecina`, `conserva_en_grasa` | Carne | agriculture §Productos animales; cooking §Conservas | ganadería, cocina |
| `lana_sucia`, `lana_limpia`, `hilo_lana`, `tejido_lana`, `cuero`, `cuero_tratado` | Textil | agriculture §Productos animales; zone-system §Flujos | ganadería, procesos |
| `miel`, `cera` | Colmena | agriculture §Productos animales; cooking §Conservas | ganadería |
| `pan_seco`, `fruta_seca`, `aceitunas_salmuera`, `encurtidos` | Conservas | cooking §Conservas | cocina |
| `harina`, `aceite` | Procesado agrícola | zone-system §Flujos | procesos, cocina |
| `plantulas` | Vivero | zone-system §Ciclos | reforestación |

## Fórmulas

### F1. Mezcla de un atributo continuo
La fórmula `a_mezcla` se define como:

`a_mezcla = Σ (q_i × a_i) / Σ q_i`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| q_i | float | > 0 | unidad del recurso | calculado | Cantidad de cada lote que se junta |
| a_i | float | [a_min, a_max] del atributo | la del atributo | calculado | Valor del atributo en cada lote |
| a_min, a_max | float | — | la del atributo | data/ | Rango que declara el atributo |

**Rango de salida:** entre el menor y el mayor de los a_i, y por tanto dentro de [a_min, a_max]. Si Σ q_i = 0 no hay lote y no se calcula. Conserva Σ q·a.
**Ejemplo:** 3 m³ de tierra de limo con suelo, con un atributo hipotético de suelo de 4, más 1 m³ con 8: (3×4 + 1×8) / 4 = 5. En el MVP no hay atributos continuos (regla 4).

### F2. Masa de una cantidad
La fórmula `masa` se define como:

`masa = q × masa_por_unidad[r]`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| q | float (entero si es pieza) | ≥ 0 | unidad del recurso | calculado | Cantidad |
| masa_por_unidad[r] | float | > 0 (lo exige la validación, regla 2) | kg/m³, kg/l, kg/pieza (1 si la unidad es kg) | data/ | Masa por unidad del recurso; una sola por recurso, sin variar con sus atributos (elección del usuario, 2026-11-26) |

**Rango de salida:** ≥ 0 kg, sin cota superior: crece con la cantidad. Cuánta masa lleva un colono lo limita `logistica/transporte`.
**Ejemplo:** 2 m³ de piedra × 2600 kg/m³ = 5200 kg. 0,15 m³ de madera (un metro de tablero de pasarela) × 600 kg/m³ = 90 kg.

### F3. Existencias
La fórmula se define como:

`E(r,v) = Σ_s q_s(r,v)` · `E_libre(r,v) = E(r,v) − R(r,v)` · `E_reservable(r,v) = Σ_{s disponible} (q_s(r,v) − R_s(r,v))`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| q_s(r,v) | float | ≥ 0 | unidad del recurso | calculado | Cantidad del recurso r, variante v, en el almacenamiento s |
| R_s(r,v), R(r,v) | float | 0 ≤ R_s ≤ q_s | unidad del recurso | calculado | Reservado (incluido lo comprometido) en s y en total |

**Rango de salida:** 0 ≤ E_reservable ≤ E_libre ≤ E. «Disponible» es lo que marca el dueño del almacenamiento (regla 7). Una variante sin valores fijados suma todas las variantes del recurso.
**Ejemplo:** el acopio A tiene 10 m³ de piedra, 3 de ellos reservados, y el acopio B, que está con agua, tiene 5 m³. E = 15, E_libre = 12, E_reservable = 7.

### F4. Conservación (invariante)
Se define como, para cada recurso r y en cada momento:

`Σ entradas(r) − Σ salidas(r) = E(r) + T(r) + O(r) + S(r)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| entradas, salidas | float | ≥ 0 | unidad del recurso | calculado | Acumuladas desde el inicio de la partida (regla 6) |
| E, T, O, S | float | ≥ 0 | unidad del recurso | calculado | En almacenamientos, en tránsito, en obra y en montones sueltos |

**Rango de salida:** la igualdad es exacta (regla 3, → ADR). Si falla, es un error. No se ajusta ningún valor para que cuadre.
**Ejemplo:** se han excavado 120 m³ de tierra y se han rellenado 80. Hay 30 m³ en acopios, 4 en tránsito, 6 en un tramo en obra y 0 sueltos. 120 − 80 = 30 + 4 + 6 + 0.

## Casos límite
**Cantidades y reservas**
- **Si un consumidor pide reservar más de lo reservable (F3):** no se reserva más de lo reservable. Si se queda con una parte o no reserva nada lo decide él (terraformación reserva todo o nada).
- **Si dos consumidores reservan la misma cantidad en el mismo paso:** se atienden en el orden total de comandos del paso (`partida/tiempo`). El segundo solo ve lo que dejó el primero. Así el resultado es determinista.
- **Si se pide una variante que no hay (tierra con suelo cuando solo hay sin suelo):** para esa variante, lo reservable es 0. Si se completa con otra variante lo decide el consumidor (terraformación, regla 4).
- **Si una cantidad llega a 0:** el lote deja de existir. Un montón suelto sin nada desaparece. Un almacenamiento vacío sigue existiendo, y lo que pase con él lo decide su dueño.
- **Si unos datos piden una fracción de un recurso que se cuenta en piezas:** es un error de los datos, que la validación rechaza al arrancar (reglas 2 y 3).
- **Si F1 se aplica a lotes que suman 0:** no se calcula, porque no hay lote.

**Almacenamientos**
- **Si un almacenamiento pasa a no disponible con reservas hechas** (un acopio que queda con agua): las reservas se mantienen y su transporte espera. No se hacen reservas nuevas sobre él (terraformación, regla 5, generalizada a cualquier almacenamiento).
- **Si un almacenamiento deja de existir con contenido:** solo se puede retirar uno vacío y sin reservas (terraformación, regla 5). Si en el futuro algo lo destruye con contenido (por ejemplo, un edificio derribado, fuera del MVP), lo que guardaba queda como montón suelto en sus celdas. Nunca desaparece (pilar 3).

**Montones sueltos**
- **Si se produce un recurso en una celda que ya tiene un montón:** se junta con él, porque hay un montón por celda (regla 9). No hay tope por celda, ya que un montón solo crece con lo que se produce o se deja en ese sitio.
- **Si un montón queda en la huella de una obra que va a cambiar su celda:** antes de cambiarla, la obra lo traslada como trabajo de transporte: primero a un almacenamiento con sitio y, si no hay ninguno, a la celda libre más cercana fuera de la huella. Es como hace con las plantas (elección del usuario, 2026-11-26; ver Dependencias: es una propuesta para terraformación y obras).
- **Si un montón tiene agua encima:** se aplica el mismo criterio de lámina que a un acopio con agua (terraformación, reglas 5 y 14). Mientras dura, nadie lo recoge ni deja nada en él. Sigue existiendo y no se mueve (elección del usuario, 2026-11-26).
- **Si un montón está sobre un camino:** no corta el paso (regla 9) y el camino no cambia.

**Conservación y datos**
- **Si F4 no cuadra:** es un error de la simulación. Se registra y no se corrige ningún valor para que cuadre. Los tests y el soak lo comprueban.
- **Si un mod define un ID que ya existe:** la validación lo rechaza. Si un mod puede sustituir la definición de otro lo decidirá el ADR de mods (→ ADR).
- **Si un guardado cita un ID que ya no existe** (se quitó un mod): lo decide el ADR de guardado y mods, porque el guardado registra los mods y sus versiones (CLAUDE.md; → ADR).

**Economía**
- **Si nadie consume la leña en el MVP:** se acumula en los almacenamientos o en montones. No es un error, pero sí un sumidero vacío: quien la queme (`colonos/necesidades` por el calor, la cocina o los procesos) tiene que declararlo (ver Dependencias).
- **Si se trocea toda la madera:** no se puede deshacer (regla 10). Para construir otra vez hace falta talar, y esa tensión con el bosque es la que se busca (D35).
- **Estrategias degeneradas:** mover recursos entre almacenamientos no crea nada y cuesta trabajo y transporte. Mezclar no sube el total de un atributo continuo (F1 conserva Σ q·a). Trocear madera es irreversible. No veo ningún bucle que dé recursos gratis.

## Dependencias

**Recursos y materiales depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| partida/tiempo (aprobada) | Débil | Orden total de los comandos y fases del paso, en los que caen las entradas, las salidas y las reservas (regla 14). Día de juego, para el deterioro cuando exista | — |

Por lo demás no depende de nada: es Base (mapa de sistemas). Las reglas que tocan almacenamientos, transporte y obras definen qué necesita recursos de ellos, pero el catálogo y la conservación funcionan sin ellos. En validación, las existencias las fija el escenario (regla 6c).

**Dependen de recursos y materiales:**

| Sistema | Tipo | Qué usa | Estado | ¿Lo lista? |
|---|---|---|---|---|
| mundo/terraformacion | Fuerte | IDs `tierra`, `piedra`, `madera`; atributos de la tierra; existencias y reservas; acopios como almacenamientos | Aprobada | Sí (provisional). **Propuesta:** quitar «provisional» y añadir que el producto de una planta retirada es madera y leña, en un almacenamiento o en un montón suelto (reglas 9 y 10), y que una obra traslada los montones de su huella (Casos límite) |
| logistica/caminos | Débil | ID `madera`; existencias | Aprobada | Sí (provisional). **Propuesta:** quitar «provisional» |
| mundo/generacion-del-mapa | Débil | Unidad de la madera (m³); la leña no es madera | Aprobada | Sí. **Propuesta:** la lista de especies lleva también la leña por planta, en m³ (regla 10) |
| interfaz/herramientas-de-trazado | Débil | Existencias, para el resumen del plano | Aprobada | **No.** Propuesta: añadirlo a sus dependencias |
| ecologia/vegetacion | Fuerte | IDs `madera` y `lena`; madera y leña por planta | Sin especificación | Tendrá que listarlo |
| produccion/recoleccion | Fuerte | IDs de lo que se tala, se pica o se cosecha; la grava, la arena y la arcilla son `tierra` (regla 12) | Sin especificación | Tendrá que listarlo |
| logistica/almacenamiento, produccion/zonas | Fuerte | Catálogo, unidad, masa, existencias, disponibilidad, deterioro | Sin especificación | Ídem |
| logistica/transporte | Fuerte | Masa (F2), estados en tránsito y suelto, recogida de montones | Sin especificación | Ídem |
| construccion/obras | Fuerte | Reservas, consumos y devoluciones; traslado de montones de su huella | Sin especificación | Ídem |
| produccion/procesos-y-subproductos | Fuerte | Catálogo y esquema; conversión de madera en leña; papeles de subproducto y residuo; efectos de los montones de residuos (D33) | Sin especificación | Ídem |
| colonos/necesidades | Débil | Consumo de leña (calor) y de comida, si los declara | Sin especificación | Ídem: el sumidero de la leña en el MVP |
| mundo/suelo | Débil | Atributos continuos de la tierra | Sin especificación | Ídem |
| partida/inicio-y-fin, colonos/nutricion, produccion/herramientas, progresion/tecnologias, produccion/cocina, agricultura/ganaderia | Fuerte para su contenido | Esquema del catálogo, para definir sus recursos (inventario) | Sin especificación | Ídem |
| partida/opciones-y-mods, guardado | Débil | IDs estables; recursos añadidos por mods | Sin especificación | Ídem |

## Parámetros (van a data/)

Masas en volumen real, sin esponjamiento (regla 3). Tierra: densidad típica de un suelo en su sitio (1300–1900 según sustrato y compactación), una sola por recurso. Piedra: roca maciza (caliza unos 2500, granito unos 2700). Madera y leña: madera de ribera (chopo, sauce), unos 450–550 seca al aire y unos 800 verde; valor intermedio mientras no se simule el secado.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `masa_por_unidad_kg` de `tierra` (kg/m³) | 1600 | 1200–2200 | Mover tierra es lentísimo; terraformar, inviable | Acarrear tierra sale casi gratis; contra «lenta y costosa» | F2; capacidad de carga de `logistica/transporte`; F3 de terraformación |
| `masa_por_unidad_kg` de `piedra` (kg/m³) | 2600 | 2000–3000 | Los muros de piedra lejos del afloramiento no se hacen | La distancia al afloramiento no importa (contra `distancia_afloramiento_inicio_max_m` de generación) | F2; transporte |
| `masa_por_unidad_kg` de `madera` (kg/m³) | 600 | 400–1000 | Pasarelas lejanas carísimas de acarrear | Acarrear madera es trivial | F2; transporte |
| `masa_por_unidad_kg` de `lena` (kg/m³) | 600 | 400–1000 | La leña lejana no compensa: se tala junto al campamento | Talar lejos sale gratis; la presión sobre el bosque cercano desaparece | F2; transporte; D35 |

**Contenido en `data/` (sin rango de balance):** la definición de los cuatro recursos del MVP (regla 12: ID, nombre, unidad, etiquetas, atributos discretos y sus valores) y la lista de etiquetas de uso (construcción, combustible, relleno). El rango `a_min`–`a_max` de cada atributo continuo lo pondrá quien lo defina (`mundo/suelo`).

**Parámetros de otras especificaciones que se enlazan y no se duplican:** `material_muro_por_m2` y `capacidad_acopio_m3` (terraformación), `madera_tablero_m3_por_m` y `madera_pilares_m3_por_m2` (caminos), `madera_arranque_min_m3` (generación), y la madera y la leña por planta (lista de especies, `ecologia/vegetacion`).

**Para el modder:** puede añadir recursos, etiquetas y atributos, y ajustar las masas. Las unidades son un conjunto cerrado: un mod no crea unidades nuevas.

## Requisitos visuales y sonoros
- **Montones sueltos (regla 9).** Se ven en su celda y se lee qué contienen y aproximadamente cuánto, sin abrir ningún panel (principio transversal). Mientras se use greybox:
  - madera, troncos;
  - leña, haz de ramas;
  - piedra, bloques grises;
  - tierra, un cono del color de su sustrato, el mismo que usa el terreno para ese sustrato.

  El tamaño crece con la cantidad, por escalones y no de forma continua. Si un montón tiene varios recursos, se ven varias pilas en la celda.
- **Almacenamientos.** Es un requisito para `logistica/almacenamiento` y `mundo/terraformacion` (acopios). El contenido de un almacenamiento se ve en proporción a lo que guarda, por recurso. La pila de leña que baja en invierno (Fantasía) tiene que leerse desde la cámara normal.
- **Datos que necesita la vista:** por montón y por almacenamiento, la lista de (recurso, variante, cantidad). Por recurso, su aspecto, que se declara en `data/` como referencia a un recurso visual. Un mod de recursos puede dar el suyo (→ ADR: cómo se enlazan los datos con los recursos visuales).
- **Presupuesto (technical-artist).** Al despejar un soto pueden quedar cientos de montones. Se dibujan agrupados por tipo de pila (MultiMesh o equivalente). La cifra máxima se fija con el presupuesto de render (→ ADR).
- **Sonido:** no tiene sonidos propios. El de cargar, soltar o apilar es de transporte y de obras.

## Requisitos de interfaz
- **Existencias de la colonia** (regla 7, F3). Por recurso, y desplegadas por variante:
  - el total, lo libre y lo reservado;
  - lo que está en almacenamientos no disponibles (con agua), señalado con texto y no solo con color.

  Las variantes de la tierra se nombran con texto, como «limo, con suelo».
- **Ficha de un montón suelto:** qué contiene y cuánto. Si tiene agua encima, se indica que no se puede recoger.
- **Resumen del plano** (`interfaz/herramientas-de-trazado`, regla 5). Usa lo reservable (F3) de cada recurso que pide el plano. Ese resumen y su aviso de «falta» no bloquean, ya existen y no se tocan.
- **Sin avisos propios.** La falta de material es estado de la obra («esperando material»: terraformación, regla 15), y un montón suelto no es crítico. Los efectos de los residuos los avisará quien los defina (procesos).
- **Unidades visibles:** m³ con un decimal, kg, l, y piezas enteras.

📌 Interfaz: el ux-designer debe especificar el panel de existencias y la ficha del montón en `docs/10-sistemas/interfaz/` antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| mundo/terraformacion | Regla 4 (balance exacto, tierra comprometida, reserva todo o nada, con suelo o sin él); regla 5 (acopios, con agua, existencias); regla 7 (la roca sale como piedra); regla 12 (devolución al cancelar); regla 13 (plantas retiradas); reglas 14 y 15 (criterio de lámina, esperando material) | Reglas 3, 6–9, 12; Estados; Casos límite |
| logistica/caminos | F5 y regla 9 (madera de las pasarelas, `madera_tablero_m3_por_m`, `madera_pilares_m3_por_m2`) | Regla 12; Parámetros |
| mundo/generacion-del-mapa | Regla 6 (los cinco sustratos); regla 8 (madera de arranque en m³, la leña no cuenta); `madera_arranque_min_m3`, `distancia_afloramiento_inicio_max_m` | Reglas 10, 12; Parámetros |
| interfaz/herramientas-de-trazado | Regla 5 (resumen del plano frente a lo que hay) | Requisitos de interfaz |
| partida/tiempo | Orden total de los comandos y fases del paso | Regla 14; Casos límite |

## Pendiente de arquitectura (→ ADR)
- **Cantidades exactas.** Cómo se representan las cantidades para que sumar, restar y mezclar (F1) no acumulen error y F4 cuadre exactamente. Ya lo pide terraformación (regla 4).
- **Formato y validación del catálogo.** El formato de los IDs (ASCII, sin tildes: `lena`), el esquema de `data/` y cómo se convierte en estructuras tipadas al arrancar (regla 2).
- **Mods.** Si un mod puede sustituir la definición de un recurso de otro y qué pasa con un guardado que cita un ID que ya no existe (Casos límite).
- **Registro de entradas y salidas.** Cómo se lleva la cuenta de F4 para los tests y el soak sin coste en partida.
- **Recursos visuales.** Cómo enlaza un recurso de `data/` con su aspecto (icono, pila), y el presupuesto de montones dibujados.

## Preguntas abiertas
Ninguna. Decisiones del usuario del 2026-11-26:
- alcance (esquema + MVP + inventario);
- enfoque doble;
- fantasía A + B;
- leña y madera, dos recursos, con troceado en un solo sentido y solo la leña se quema;
- unidad por recurso, con m³ de volumen real;
- existencias = lo almacenado;
- variantes por atributos discretos y continuos;
- etiquetas de uso;
- deterioro opcional, sin deterioro en el MVP;
- masa por unidad, una por recurso;
- montón suelto en su sitio, que no corta el paso, que traslada la obra y que no se recoge con agua;
- grava, arena y arcilla = `tierra`.
