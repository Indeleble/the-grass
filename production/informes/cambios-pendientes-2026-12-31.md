# Cambios pendientes en los documentos aprobados (2026-12-31)

Sesión `r1231-cambios-docs`. Es una propuesta: **no se ha editado ningún documento aprobado.** Recoge tus 18 respuestas del paso 3, las 7 sobre acequias y la excepción de la ficha 015e. Líneas de `main` en `6375a17f4`.

> **Estado (2026-12-31, r1232):** los bloques **A y B están aprobados y aplicados**, con las recomendadas de las preguntas 1 a 7. Los bloques C, D y E y la pregunta 8 siguen pendientes. Contradicciones halladas al aplicar: `production/informes/cambios-de-diseno/impacto-2026-12-31-acequias-que-riegan.md`.

## Resumen

**Qué cambia para el juego**

- **Las acequias sirven para regar, no solo para llevar agua.**
  - Pueden levantar pared donde el suelo queda bajo, hasta 1 m, con piedra y tierra.
  - Se les pone una compuerta en el borde para inundar un campo.
  - Atraviesan los muros, y un muro nuevo no las corta.
  - Las de piedra pierden menos agua; las de tierra mojan más su orilla.
  - Al cambiar de tamaño a mitad de trazo, el tramo nuevo no empieza más alto que el final del anterior.
- **La lluvia importa.** Sobre tierra pelada corre y se lleva lo fértil; una ladera desnuda se nota en unos tres años. Las plantas, las ramas y la hierba seca la protegen. El suelo rico guarda más agua.
- **Guardar agua tiene dos usos.** Una presa sobre grava alimenta el subsuelo, y los árboles de ribera beben de él. Una balsa forrada con arcilla guarda agua para el verano.
- **El bosque se recupera con trabajo.** Quedan árboles viejos por encontrar, distintos en cada valle. Hay semillas, vivero y arbustos que protegen a los arbolitos. Una especie se puede perder.
- **Trabajos nuevos a la vista:** acolchar una zona pintada y preparar surcos.

**Cuándo.** Al MVP van la pared, la compuerta, el cruce de muros y la acequia de piedra. Lo demás espera a que haya lluvia, suelo, plantas y colonos.

**Qué contradice algo aprobado**

| Aprobado hoy | Tu respuesta |
|---|---|
| El agua no arrastra tierra fértil en el MVP | La lluvia la arrastra (el relieve sigue sin cambiar) |
| La materia orgánica no cambia el agua del suelo | La cambia, con un tope |
| El fondo de la acequia va siempre bajo el terreno, y excavarla no gasta material | Con pared puede ir por encima, y gasta piedra y tierra |
| En un tramo recto, el borde de la acequia no se abre | Se abre con una compuerta |
| La acequia solo pasa bajo un muro, nunca por encima de él | También lo corta y puede ir por encima |
| La toma de una acequia sigue siempre al hondo elegido | Salvo en el tramo que nace de un cambio de tamaño |
| Las especies que faltan solo llegan con la reforestación o de fuera | Quedan árboles viejos en el valle |
| El revestido de piedra y el acolchado son técnicas que hay que aprender | Los has decidido sin esa condición: falta aclararlo (preguntas 1 y 2) |

**Qué necesito de ti:** el sí a los textos, por bloques (A acequias, B 015e, C a E ecología), y las 8 preguntas del final. Recomiendo aprobar ya A y B, y dejar C a E para cuando toque la ecología.

---

## Abreviaturas y método
- Rutas bajo `docs/10-sistemas/`. **OH** `agua/obras-hidraulicas/especificacion.md` · **EXT** `interfaz/herramientas-de-trazado/extension.md` · **HID** `agua/hidrologia/especificacion.md` · **RIE** `agua/riego/especificacion.md` · **SUE** `mundo/suelo/especificacion.md` · **TER** `mundo/terraformacion/especificacion.md` · **GEN** `mundo/generacion-del-mapa/especificacion.md` · **VEG** `ecologia/vegetacion/especificacion.md` · **CUL** `agricultura/cultivos/especificacion.md` · **ZON** `produccion/zonas/especificacion.md` · **REC** `produccion/recursos-y-materiales/especificacion.md` · **ATR** `colonos/atributos-y-habilidades/especificacion.md`.
- «Dice» cita el texto actual; […] marca un corte. «Añadir» va al final de esa línea o debajo.
- Los identificadores nuevos van en inglés (ADR-0026). Los números vienen de los borradores del paso 3; **[supuesto]** marca los que no salen de una fuente ni de una respuesta tuya.
- Todo texto propuesto lleva al aplicarse «(decisión del usuario, 2026-12-31)».
- Los textos por el caudal nuevo están en `caudal-r1219.md` (rama `sesion/r1219-caudal`, sin integrar) y no se repiten.

## Bloque A. Acequias (7 respuestas y la pared)

### A1. Pared opcional (respuesta 3)
| Dónde | Dice | Propuesto |
|---|---|---|
| OH:63 | «**Acequia:** una curva libre trazada por el jugador» | Añadir: «Puede llevar **pared** donde el terreno queda por debajo (regla 3).» |
| OH:71 | «parte de la celda de arranque, baja con la pendiente elegida por metro de trazo y nunca sube (F1)» | Añadir: «Sin pared, además baja con el terreno. Con pared, solo baja con la pendiente.» |
| OH, tras :77 | (nuevo punto de la regla 3) | «**Pared** (opcional; la activa el jugador). Donde el terreno queda por debajo del borde de la acequia, se levanta pared hasta ese borde en vez de hundir el fondo. El borde pasa como mucho `max_ditch_wall_height_m` (1 m) del suelo; si hace falta más, el tramo no se puede trazar. Para ir más alta, la acequia corre sobre la coronación de un muro. La pared gasta piedra y tierra. En el MVP hay una sola pared genérica; las formas y los materiales realistas llegan después. El agua sale por los extremos como en cualquier acequia, pero **no por las esquinas con pared**. La celda con pared queda ocupada y corta el paso como un muro.» |
| OH:81 | «Las acequias no necesitan material de entrada.» | «Sin pared, las acequias no necesitan material. La pared gasta piedra y tierra por metro cuadrado de cara; la tierra sale primero de lo excavado en la propia acequia.» |
| OH:146 (F1) | «`solera_i = mín(solera_{i−1} − pendiente × L_i, cota_terreno_i − profundidad_acequia)`» | Añadir: «Con pared: `solera_i = solera_{i−1} − pendiente × L_i` y `pared_i = máx(0, solera_i + profundidad_acequia − cota_terreno_i)`, con `pared_i ≤ max_ditch_wall_height_m`.» |
| OH:147 (F1) | «`V_excavado = Σ ancho × (cota_terreno_i − solera_i) × L_i`» | «`V_excavado = Σ ancho × máx(0, cota_terreno_i − solera_i) × L_i`» |
| OH:164 | «solera ≤ cota del terreno − `profundidad_acequia` en todas las caras (salvo la primera, si la toma se ha subido)» | Añadir: «Con pared, la solera puede quedar por encima del terreno.» |
| OH:233 (caso 20) | «la solera baja con ella y no vuelve a subir» | Añadir: «Con pared, la acequia cruza la hondonada a su altura mientras la pared no pase del máximo.» |
| OH, tras :265 | (parámetros nuevos) | `max_ditch_wall_height_m` = 1, rango 0,2–1 [supuesto el rango] · `ditch_wall_stone_m3_per_m2` y `ditch_wall_earth_m3_per_m2`, por fijar en la historia de datos |
| EXT, tras :127 | (nuevo punto de la regla 32) | «**Pared:** opción del trazo, apagada por defecto. El perfil la dibuja sobre el terreno, y el resumen suma su piedra y su tierra. Si pasa del máximo, el tramo es `ditch_wall_too_high`.» |
| EXT:153, tabla | (fila nueva) | «Pared más alta que `max_ditch_wall_height_m` (`ditch_wall_too_high`): No construible» |

**ADR-0020, nota nueva.** La de :464 dice «**y nunca por encima de la celda**». Propuesto: «Con pared, el fondo puede quedar por encima de la celda. La celda cuenta para el agua como un muro bajo con la zanja en lo alto. **Por comprobar con agua antes de programarlo.**» La nota del desagüe (:477) necesita la excepción de la esquina con pared.

### A2. Compuerta en el borde (respuesta 2)
| Dónde | Dice | Propuesto |
|---|---|---|
| OH:64 | «**Compuerta:** un elemento sobre una cara de una acequia.» | «**Compuerta:** un elemento que se coloca **a través** de la acequia, para frenar el agua, o **en su borde**, para sacarla al campo.» |
| OH:74 | «En un tramo recto la pared aguanta aunque la ladera baje al lado.» | Añadir: «Solo se abre donde el jugador coloca una compuerta de borde (regla 6).» |
| OH:85 | «Va sobre una cara de acequia ya construida o a la vez que ella, y tiene tres aperturas en datos» | Añadir al final de la regla: «**Compuerta de borde (riego a manta).** Va en un lado sin canal de una celda con acequia. Abierta, el agua sale hacia ese lado a la altura del fondo de la acequia, como en un extremo abierto. Solo sale si el agua está más alta que el campo: hace falta que la acequia vaya alta (con pared) o cerrar aguas abajo una compuerta que suba el nivel. Tiene las mismas aperturas, pero **nace cerrada**.» |
| OH:119 | «Abierta / Media / Cerrada» | Añadir: «(la de borde nace cerrada)» |
| RIE:64 | «Una acequia con agua tiene lámina visible en las celdas que la contienen» | Añadir a la regla: «**A manta:** una compuerta de borde (`obras-hidraulicas`, regla 6) deja salir el agua sobre el campo, que la infiltra celda a celda. El jugador la abre y la cierra. Transportar e infiltrar son los dos fines de una acequia.» |
| EXT:134 | «o sobre una cara sin canal, **se rechaza**» | «o lejos de una acequia, **se rechaza**. Sobre el borde de una acequia coloca una **compuerta de borde** hacia ese lado (nace cerrada)» |
| EXT:134 | «Nace abierta; se ve en la cara con su icono.» | «A través de la acequia nace abierta; en el borde, cerrada. Se ve en la cara con su icono.» |

RIE:83 sigue valiendo: el riego **automático** por compuertas queda fuera.
**ADR-0020, nota nueva:** una cara lateral con compuerta es una cara abierta con apertura. A diferencia de la del extremo, su apertura es estado: entra en el guardado y en el hash.

### A3. Acequia y muro (respuestas 1 y 6)
Criterio propuesto, uno para bancales y presas: **si el borde de la acequia llega a la coronación, el muro se abre; si queda por debajo, el agua pasa cubierta**, como ya está aprobado.

| Dónde | Dice | Propuesto |
|---|---|---|
| OH:107 | «Solo con celdas de muro con la cota por encima de la solera: es un conducto cubierto.» | Añadir: «Eso vale cuando el borde de la acequia queda por debajo de la coronación (una presa). Si llega a ella (un bancal), el muro **se abre solo en esa celda** y el agua cae al lado bajo. El muro sigue siendo el mismo y sujeta la tierra a los lados. Al quitar la acequia, el hueco se cierra.» |
| OH, tras :237 | (caso nuevo, 25) | «**Muro levantado sobre una acequia ya hecha:** se permite y la acequia sigue pasando, abierta o cubierta según la regla 13. Si el cruce no cabe en esa regla (muro más grueso o giro dentro), el muro no se puede construir ahí.» |
| TER:220 | «las dos celdas de una cara con acequia no admiten cambio de columna mientras la acequia exista» | Añadir: «Un muro sí se puede levantar sobre ellas: la acequia lo atraviesa (`obras-hidraulicas`, regla 13).» |
| EXT:156 | «con un giro dentro del muro, o con la solera sobre su coronación» | «o con un giro dentro del muro» (se quita el tercer caso y su `[PREGUNTA]`) |
| EXT, tras :157 | (fila nueva) | «Cruce recto de un muro de una celda en el que el borde de la acequia llega a la coronación: Construible (dato: «el muro se abre»)» |
| EXT:436 | «¿Un cruce de muro con la solera **sobre** su coronación sigue siendo `conducto_no_admitido`?» | Cerrarla: «No. Con pared, la acequia puede correr por encima de un muro.» |

**ADR-0020, D5:** nota con el hueco abierto. El límite de una celda y cruce recto se mantiene, porque es lo medido.

### A4. Acequia de piedra (respuesta 4)
| Dónde | Dice | Propuesto |
|---|---|---|
| OH:67 | «El juego trae un solo tipo de acequia, de tierra; el ancho y el hondo los elige el jugador (regla 3).» | «El juego trae dos tipos: de **tierra** y de **piedra**. La de piedra pierde menos agua por el camino, a cambio de piedra y trabajo; la de tierra infiltra más y cría verde en su orilla. El ancho y el hondo los elige el jugador (regla 3).» |
| OH, tras :263 | (parámetro nuevo, por tipo) | `bed_infiltration_factor`: tierra 1; piedra 0,2 [supuesto]; rango 0–1 |
| HID:219 | «la capacidad se multiplica por `superficie mojada / superficie de la celda`» | Añadir: «y por el `bed_infiltration_factor` de su tipo. Cuando la zanja rebosa, el factor no cuenta.» |
| EXT:93 | «Hay más de un tipo (el juego trae uno, de tierra; los mods pueden añadir otros)» | «Hay más de un tipo (el juego trae dos, tierra y piedra; los mods pueden añadir otros)» |
| EXT:124 | «el juego trae uno, y un mod puede añadir otros dentro de los rangos de validación» | «el juego trae dos, de tierra y de piedra, y un mod puede añadir otros dentro de los rangos de validación» |
| ATR:258 | «**acequia revestida de piedra** (Construcción, oficial: menos pérdida por el lecho)» | Añadir: «(en el MVP sin colonos se puede construir sin la técnica)» — pregunta 1 |

**ADR-0013, nota nueva:** el factor por tipo se aplica sobre la nota del 2026-12-29 (:465).

### A5. Muro que filtra, preparado (respuesta 5)
| Dónde | Dice | Propuesto |
|---|---|---|
| HID:97 | «**Muros y paredes de roca:** sus celdas son estancas.» | Añadir: «La filtración de un muro es un dato de su material, `seepage_mm_per_day`, a 0 hasta que haya lluvia y suelo; entonces se prueba con la piedra seca. Una pared de roca no filtra nunca.» |
| TER, tras :546 | (parámetro nuevo) | `seepage_mm_per_day` (madera / piedra) = 0 / 0 |

RIE:77 («el muro estanco la retiene») y CA-12 de hidrología siguen valiendo mientras el dato sea 0.

### A6. Surcos (respuesta 7, con tu cambio)
| Dónde | Dice | Propuesto |
|---|---|---|
| CUL:71 | «Hay dos, y un **genérico de agricultura** hace la que toque» | «Hay tres (`preparar_surcos`, `sembrar` y `cosechar`), y un **genérico de agricultura** hace la que toque» |
| CUL, tras :72 | (nuevo) | «**`preparar_surcos`:** antes de sembrar, en las zonas que el jugador marca con surcos. Los colonos los abren en paralelo y **se les ve hacerlo**; nunca aparecen solos.» |
| CUL:74 | «`horas_siembra_m2` (incluye el labrado)» | Añadir: «abrir surcos cuesta aparte, `furrow_hours_per_m2`» (valor por fijar) |
| RIE:64 | «Una acequia de campo (de 0,5 m, `obras-hidraulicas`) en cada franja de celdas es la forma de repartir el agua por el campo.» | Añadir: «Más adelante, también los surcos que preparan los colonos (`agricultura/cultivos`, regla 5).» |

Cómo lleva el agua un surco de menos de 0,2 m no está decidido: necesita diseño antes que historia.

### Pruebas y criterios del bloque A
- **OH, `pruebas.md`:** cambian CA-08 (tierra que gasta la pared), CA-11 (la de borde nace cerrada), CA-43 (añadir el hueco abierto) y CA-61 (la esquina con pared no desagua). Nuevos: hondonada cruzada con pared, pared de más de 1 m rechazada, riego a manta con el agua por encima y por debajo del campo, cruce de bancal, muro sobre acequia y pérdida de piedra frente a tierra.
- **EXT, `pruebas-extension.md`:** CE-27 deja de rechazar la solera sobre la coronación.

## Bloque B. Excepción a la regla 32 (ficha 015e)
| Dónde | Dice | Propuesto |
|---|---|---|
| EXT:125 | «Mientras el jugador no la toca, es igual al hondo y lo sigue.» | Añadir: «La excepción es la acequia que empieza al partir un trazo por un cambio de ancho o de hondo: no empieza más alta que el final de la anterior y, si hace falta, su toma queda más honda que el hondo elegido.» |
| OH:72 | «por defecto, igual al hondo» | «por defecto, igual al hondo, salvo en la acequia que nace de un cambio de ancho o de hondo, que no empieza más alta que el final de la anterior» |
| OH:159 | «el jugador (por defecto, `profundidad_acequia`)» | «el jugador (por defecto, `profundidad_acequia`; en la acequia que nace de un corte, la que haga falta para no empezar más alta que la anterior)» |

- **Dos preguntas de la ficha, con su recomendada:** si el jugador toca la toma nueva, puede subirla; si el final anterior cae en una boca, el límite cuenta igual.
- **Criterio nuevo en `pruebas-extension.md`:** el primero de la 015e (fin a 9,50, corte a hondo 0,3, arranque a 9,50).
- **ADR-0020:** sin cambio; el comando ya lleva la cota.

## Bloque C. Lluvia, suelo y ladera (respuestas 1, 10, 11, 12, 14, 15 y 17)
| Dónde | Dice | Propuesto |
|---|---|---|
| HID:48 | «En el MVP el agua no erosiona ni deposita sedimento; queda para más adelante» | «El agua no cambia el relieve. La lluvia que corre sí se lleva la materia orgánica del suelo desnudo (`mundo/suelo`, regla 12), después del MVP» |
| HID:67 | «El agua que el suelo no admite (F2) se queda en la superficie» | Añadir: «La tierra desnuda se sella con la tormenta y admite mucho menos que la cubierta (F2).» |
| HID:70 | «La materia orgánica del suelo (`mo_pct`, de `mundo/suelo`) no cambia la hidráulica en el MVP: solo cuenta el sustrato.» | «Después del MVP, la materia orgánica aumenta la retención y la lluvia que admite el suelo, con tope (F2 y F3); en el MVP solo cuenta el sustrato.» |
| HID:117 | «erosión y sedimento (elección del usuario, 2026-11-21)» | «erosión del relieve y fondo que se ciega con barro» |
| HID:147 y :374 | «la materia orgánica no las cambia en el MVP» (en :374, «La materia orgánica no las cambia en el MVP») | Añadir en las dos: «; después, suma retención y admisión de lluvia» |
| HID:217 (F2) | «`I = min(lluvia de la tormenta, capacidad, hueco)` con el hueco de ese momento» | Añadir: «Después del MVP entra un cuarto límite, el sellado: `tope = d + (40 − d) × protección`, en mm por tormenta. `d` es 10 en el suelo de partida y sube hasta 25 con un 4 % de materia orgánica. `protección` va de 0 a 1 y suma la planta viva y la cubierta muerta.» |
| HID:231 (F3) | «`W_max = Σ(retencion_mm_por_m[sustrato_i] × e_i)` sobre los estratos de la capa activa» | Añadir: «más `7 mm × puntos de materia orgánica ganados sobre los de partida` por metro de suelo, hasta el 4 %. Si W_max baja, el agua que sobra pasa a la lámina.» |
| HID:256 (F4) | «`E_suelo = ET0[e] × (1 − sombra_veg × cobertura) × H / 100`» | Añadir: «La cubierta muerta resta hasta un 30 % más (en grava, menos: por ajustar). Entre las dos nunca pasan del 80 %.» |
| SUE:22 | «En el MVP no hay erosión, compactación ni nutrientes explícitos.» | Añadir: «El lavado de la ladera desnuda llega después del MVP (regla 12).» |
| SUE:78 | «mayor cuanto más desnudo está el sitio (`k_desnudo`)» | Añadir: «La cubierta muerta protege igual que la viva. Al activar el lavado se revisa `k_desnudo`, para no cobrar dos veces el mismo daño.» |
| SUE:93 | «Que la materia orgánica y la compactación entren en F2 y F3 queda aplazado a la Vertical slice con ganadería» | «La materia orgánica entra en F2 y F3 después del MVP: unos 7 litros por m² y punto, con tope en el 4 %, y menos agua que corre. La compactación sigue aplazada a la Vertical slice con ganadería» |
| SUE:96 | «**El ejemplo del pilar 1 «talar la ladera sube la erosión justo debajo» queda sin soporte en el MVP**; sigue siendo deseable para más adelante y no se descarta.» | «**Lavado de ladera (después del MVP).** La lluvia que corre se lleva materia orgánica: 0,09 % por mm en pendiente fuerte y desnuda, nada por debajo de 3° y el máximo desde 12°. La protección la reduce hasta anularla. Se posa donde el agua se frena: el pie de la ladera, un bancal, una zanja o una charca. La que llega al río sale del valle, salvo la que se posa tras una presa o en una charca, que se recupera excavando. El objetivo es que una ladera pelada se note en unos tres años; el ritmo está en `data/`. El relieve no cambia.» |
| SUE:392-393 y :414-415 | «Sin efecto hidráulico de la materia orgánica» y «**Sin erosión en el MVP**» | Nota en cada una: «Cambia después del MVP (decisión del usuario, 2026-12-31): reglas 11 y 12.» |
| VEG:122 | «Cada día, vegetación publica en cada celda la cobertura vegetal, de 0 a 1» | Añadir: «Publica aparte la **cubierta muerta** (hierba seca, ramas, hojas y acolchado), también de 0 a 1.» |
| TER:278 | «erosión por el agua (`agua/hidrologia`, regla 18)» | «erosión del relieve por el agua (`agua/hidrologia`, regla 18)» |
| OH:103 | «en el MVP el agua no erosiona ni deposita (hidrología, regla 18)» | Añadir: «Cuando la lluvia arrastre tierra fértil, tampoco cegará las acequias. El fondo de presas y charcas que se ciega con barro llega más adelante, cuando funcione el lavado.» |

- **Ejemplo de F2 (HID:223), que habría que rehacer** [cálculo]: tormenta de 70 mm en limo; con cobertura 0,5 infiltran 25 y corren 45 (hoy 62,5 y 7,5); sin vegetación, 10 y 60 (hoy 50 y 20).
- **Pruebas:** CA-13e de hidrología y CA-04l de suelo dicen lo contrario; se sustituyen al activar cada regla. Son borradores.
- **ADR-0013:** nota en D4 (sellado; su criterio 3 fija el ejemplo antiguo) y en D9 (`W_max` deja de depender solo del terreno). **ADR-0001:** correrá mucha más agua en las tormentas, que es su caso más caro; hay que medirlo antes, como pediste. **ADR-0008 D9:** la cubierta muerta es una capa más y tiene que caber en el presupuesto de memoria.
- **Pilares:** sin cambio. El ejemplo de `pilares.md:52` pasa a cumplirse.

## Bloque D. Agua guardada (respuestas 2, 3, 13, 16 y 18)
| Dónde | Dice | Propuesto |
|---|---|---|
| HID:77 | «En el futuro expone el nivel freático para los pozos (`agua/obras-hidraulicas`).» | «Publica por tramo la **hondura del agua subterránea**: altura del sitio sobre el fondo del cauce más 0 a 4 m [supuesto], según lo vacío que esté. La leen los pozos y las raíces hondas. No aflora: no crea manantiales (D37).» |
| HID:279 (F5) | «`X_tramo` es la suma de lo servido a los pozos del tramo en orden de identificador» | Añadir: «Lo que beben las raíces hondas también sale de V, después de los pozos.» |
| VEG:82 | «Cada planta lee la humedad del suelo (H, de hidrología) en la celda más húmeda al alcance de sus raíces» | Añadir: «Si la hondura del agua subterránea no pasa de su `root_depth_m` × `S_raiz`, cuenta como suelo húmedo, y lo que bebe sale del acuífero.» |
| VEG, tras :627 | (dato nuevo de especie) | `root_depth_m`: sauce 2, chopo 3, taray 5 [supuesto]; 0 en la hierba y los cultivos |
| OH:88 | «cuando el acuífero de su tramo está por debajo de `nivel_pozo_seco_frac` de su capacidad (V/V_max)» | Añadir: «Cuando hidrología publique la hondura del agua, el pozo y las raíces leerán ese mismo nivel.» |
| TER:61 | «**Elevar:** sube hasta la altura objetivo.» | Añadir: «Al rellenar con arcilla se puede pedir **apisonada**: casi no deja pasar agua y sirve para forrar una balsa. Cuesta más trabajo.» |
| TER:394 (F3) | «V_relleno × horas_rellenar_m3» | Añadir al trabajo: «`+ V_apisonado × compacting_hours_per_m3`» (valor por fijar) |
| SUE:60 | «`k_infiltracion_mm_dia`, `retencion_mm_por_m`, `k_percolacion_mm_dia`, `k_lateral_mm_dia` y `humedad_campo_pct`» | Añadir: «La arcilla apisonada (`compacted_clay`) infiltra y percola 1 mm al día y no lleva suelo fértil. Solo nace de un relleno; la generación no la usa.» |
| OH:71 | «La pendiente por defecto es 0 (`pendiente_trazado_defecto`): **fondo plano**» | Añadir: «Una acequia puede no tener origen ni salida: es la **zanja a nivel**, que recoge la lluvia de la ladera y la infiltra.» |
| EXT, tras :127 | (nuevo punto de la regla 32) | «**A nivel:** opción que hace que el trazo siga la misma altura del terreno.» |

- **Sin texto que cambiar:** las medias lunas (13) quedan fuera, y el depósito cubierto (18) ya está aplazado en OH:24.
- **Respuesta 16:** es un criterio de balance. Ninguna obra de ladera, sola, da verde en pleno verano. Va como prueba de la fila LS9, no como regla.
- **ADR-0008 D3:** comprobar que un sustrato que solo nace de un relleno cabe en la pila de estratos.

## Bloque E. Árboles, semillas y acolchado (respuestas 4 a 9)
| Dónde | Dice | Propuesto |
|---|---|---|
| VEG:76 | «quedan en el catálogo como datos sin colocar: no hay semillas en el valle hasta que la reforestación o la exploración las traigan (D24, D22)» | «no crecen en el valle al empezar, salvo unos pocos **ejemplares viejos**. Encina, algarrobo, pino y olivo: tres de las cuatro en cada valle. Aliso y morera: una de las dos. Cambian con la semilla de la partida. El espino albar lo traen las aves; el haya y el roble, una ruina o la exploración» |
| VEG, regla 9, tras :94 | (nuevo) | «**Plántula al sol:** una plántula pierde vigor por sed hasta el doble de rápido a pleno sol, y al ritmo normal a la sombra. El objetivo es que superen tres años 2 de cada 10 al sol y 5 de cada 10 al abrigo.» |
| VEG:299 (F5) | «`σ ← σ − dano_estres_dia × (v_estres − v) / v_estres × Δ` si `v < v_estres`» | Añadir: «En una plántula, la pérdida se multiplica por `1 + seedling_sun_stress × (1 − sombra)`, con `seedling_sun_stress` = 1.» |
| VEG:114 | «no llegan semillas de fuera del valle (decisión del usuario, 2026-11-27, pregunta 9)» | Añadir: «**Una especie se puede perder:** si muere su último adulto y no quedan semillas ni plantones, solo la devuelven las aves o una ruina. Sin aviso.» |
| VEG:116 | «Crea una planta de una especie en una posición, como plántula» | Añadir: «Con la reforestación, plantar gasta un **plantón** del vivero. También se puede **sembrar** una semilla en el sitio, que prende mucho menos.» |
| VEG:155 | «sin coste de semilla propio del MVP» | Añadir a la regla: «Al llegar el vivero, esta plantación gratuita desaparece.» |
| GEN, tras :137 | (grupo nuevo de la regla 8) | «**Ejemplares viejos** (después del MVP): de 1 a 3 por especie, cuatro o cinco especies por valle, a 300 m o más del inicio y al menos una a menos de 1 km [supuesto]. Se colocan donde sobreviven sin ayuda. Son grandes y distintos, y se ven desde lejos; nada los señala.» |
| REC:254 | «`plantulas`» | Añadir la fila `semillas` (por especie; valen un año [supuesto]) y pasar las dos a reforestación |
| ZON:133 | «cultivo y desbroce (`clearing`, el que declara `produccion/recoleccion`, regla 2; después del MVP)» | «cultivo, desbroce (`clearing` […]) y **acolchado** (`mulching`): los colonos extienden 1 kg por m² de hierba seca o restos en la zona pintada; después del MVP» |
| ZON:215 | «será un tipo de subzona (vivero, área de plantación) declarado por ese sistema» | Sin cambio: ya deja sitio al vivero |
| REC:140 | «**El residuo vegetal no tiene sumidero en el MVP**» | Añadir: «Después, se gasta en compost y en acolchado.» |
| ATR:258 | «**acolchado con paja** (Agricultura, oficial: menos evaporación en el campo)» | Aclarar según la pregunta 2 |

- **`ecologia/reforestacion` no tiene especificación.** Semillas, vivero, siembra directa y pérdida de especies van ahí: hace falta `/design-system` antes de cualquier historia.
- **Duda sin resolver:** si un aliso aguanta un año seco en algún sitio del valle. Hay que probarlo antes de fijar GEN.

## Tareas: dónde se recoge cada cosa
Hoy solo tienen ficha la 015e y la infiltración de la acequia (033). Compuerta y paso bajo muro tienen fila (OH7 y OH5), sin historia. Para no ampliar `obras-hidraulicas`, que ya superó su límite de crecimiento, propongo **tres épicas nuevas**. Los archivos se cuentan al escribir cada ficha.

**En historias que ya existen**

| Historia | Qué añadir |
|---|---|
| 015e | Se desbloquea al aprobar el bloque B y cerrar la 015 |
| 033 (obras) | Criterio: la pérdida se multiplica por el factor del tipo; con 1, igual que hoy |
| **053 (obras, nueva)** | **Quitar una acequia** desde su ficha: aprobado (OH:83) y sin historia. Conviene junto a la 016 |

**Épica nueva `acequias-que-riegan.md`** (MVP; detrás de la 016)

| Fila | Recoge | Antes hace falta |
|---|---|---|
| AR1 | Compuerta a través de la acequia (recoge OH7) | 016 |
| AR2 | Compuerta de borde: estado, agua en CPU y en GPU, herramienta | AR1 |
| AR3 | La acequia atraviesa un muro, abierta o cubierta (recoge OH5 y OH6) | Nota de ADR-0020 |
| AR4 | Muro levantado sobre una acequia. Hoy la validación no lo mira | AR3 |
| AR5 | Prueba con agua de la acequia con pared (`/spike`) | Bloque A aprobado |
| AR6 | Pared: datos y F1; construir y guardar; agua en GPU; herramienta; dibujo (unas 5 historias) | AR5 |
| AR7 | Tipo de piedra: datos, material y aspecto | 033 |
| AR8 | Dato de filtración de los muros, a 0 | — |
| AR9 | Después del MVP: formas y materiales realistas de la pared | AR6 y diseño |

**Épica nueva `ladera-y-suelo-vivo.md`** (aplazada; se activa con la lluvia y el suelo montados, hidrología 033a)

| Fila | Recoge |
|---|---|
| LS1 | Medir el coste de las tormentas con suelo sellado (`/spike`), antes que nada |
| LS2 | Sellado y admisión de lluvia (1, 14) |
| LS3 | Retención por materia orgánica (14, 15) |
| LS4 | Cubierta muerta publicada, y su efecto (10) |
| LS5 | Lavado y depósito (11, 12) |
| LS6 | Hondura del agua subterránea y raíces hondas (2) |
| LS7 | Arcilla apisonada (3) |
| LS8 | Zanja a nivel en la herramienta (13) |
| LS9 | Prueba de balance: tres laderas y un verano (11, 16) |
| LS10 | Más adelante: fondo que se ciega (17), medias lunas (13) y depósito cubierto (18) |

**Épica nueva `reforestacion.md`** (aplazada; se activa al retomar las plantas)

| Fila | Recoge |
|---|---|
| RF1 | Especificación de `ecologia/reforestacion` (`/design-system`) |
| RF2 | Datos de las nueve especies que faltan, y prueba del aliso |
| RF3 | Ejemplares viejos y reparto de especies por valle (6, 7) |
| RF4 | Plántula al sol: ampliar vegetación 005 o 024 (4) |
| RF5 | Semillas, vivero y siembra directa (8) |
| RF6 | Especie perdida; vuelta por aves o ruinas (5) |
| RF7 | Zona de acolchado (9); su efecto es de LS4 |
| RF8 | Surcos preparados a la vista; pasa a la épica de cultivos cuando exista |

## Preguntas
Cerradas de la 1 a la 7 el 2026-12-31: el usuario acepta las recomendadas. Sigue abierta la 8.

1. **¿La acequia de piedra hay que aprenderla?** Recomendada: en el MVP no, porque no hay colonos; después pide la técnica ya aprobada.
2. **¿Y acolchar?** Recomendada: cualquiera puede extender restos; la técnica mejora el resultado en los campos.
3. **¿Desde dónde se mide el metro de pared?** Recomendada: del suelo al borde de la acequia. Con 0,5 m de hondo, el agua corre hasta 0,5 m sobre el suelo.
4. **¿Y si la pared necesita más de 1 m?** Recomendada: ese tramo no se puede trazar y se dice por qué. La otra opción es que la acequia baje, y se perdería altura sin que lo notes.
5. **¿La compuerta de borde nace cerrada?** Recomendada: sí, para que no se vacíe la acequia al colocarla.
6. **¿El muro se abre solo si es de una celda y el cruce es recto?** Recomendada: sí por ahora; es lo único medido.
7. **¿Las dos dudas de la 015e?** Recomendada: el jugador puede subir la toma nueva a mano, y el límite vale también en una boca.
8. **[PREGUNTA] ¿Creamos las tres épicas nuevas?** Recomendada: sí, la primera en el MVP y las otras dos aplazadas.

## Orden para aplicarlo (sesión principal)
1. Integrar `r1219-caudal` y aplicar sus textos: toca los mismos archivos que A y C, y estas líneas se moverán.
2. `/propagate-design-change` con el bloque B, que desbloquea la 015e.
3. Bloque A, con sus notas de ADR-0020 y ADR-0013, y la épica `acequias-que-riegan`.
4. Bloques C a E al llegar la ecología. Hasta entonces, basta con crear sus dos épicas aplazadas para que nada se pierda.
