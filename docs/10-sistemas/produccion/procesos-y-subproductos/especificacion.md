---
titulo: Procesos y subproductos
sistema: produccion/procesos-y-subproductos
estado: aprobado
fecha: 2026-12-30
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md, docs/10-sistemas/produccion/zonas/especificacion.md, docs/10-sistemas/colonos/trabajo/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md, docs/10-sistemas/logistica/almacenamiento/especificacion.md, docs/10-sistemas/logistica/transporte/especificacion.md, docs/10-sistemas/produccion/mineria/especificacion.md, docs/10-sistemas/agricultura/cultivos/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/partida/tiempo/propuesta-tiempo-observable.md]
---

# Procesos y subproductos

> **Cambio admin 2026-12-30** (decisión del usuario del 2026-12-30: «la comida se estropea» y «el nopal tiene dos caras»; `production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md`). Secar fruta es un proceso de cocina (regla 14). Vale para cuando entren plantas y colonos: el MVP sigue siendo solo hierba. Datos y código, pendientes en `production/epics/comida-y-nopal.md`. Las cifras nuevas son cuentas de papel, sin medir en el juego.

> Borrador de la sesión en paralelo «procesos». El usuario aceptó las diez recomendadas el 2026-11-30 (ya son decisiones). Lo que afecta a documentos aprobados va como propuesta en «Propuestas a otros sistemas». Primera revisión lean: `revisiones.md`.

## Resumen
Catálogo único de los **procesos de transformación**: qué entra, qué sale, qué subproductos deja y adónde van, y en qué orden se producen cuando compiten. Define:
- el **esquema de un proceso** en `data/` (entradas, salidas por fracción de masa, subproductos con destino, ancla, puestos, trabajo);
- el **ciclo** que ejecuta un colono, con su conservación exacta (nada desaparece);
- las **prioridades** baja, normal y alta por proceso y por zona;
- los **procesos del MVP** (trocear madera y compostar) y un catálogo futuro esbozado;
- la **frontera** con `produccion/cocina` y `produccion/herramientas`.

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `MVP (parcial)` · Depende de: `produccion/recursos-y-materiales, produccion/zonas, colonos/trabajo, construccion/edificios, logistica/almacenamiento, logistica/transporte, partida/tiempo` · Pilares: `Pilar 3. Nada desaparece; Pilar 2. Condiciones, no órdenes; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción
- §4 Zonas y producción: «Cada proceso deja subproductos con destino. El almacenamiento es local y global.»
- D33: los residuos que nadie recoge se acumulan donde se producen. D35: leña y carbón vegetal como únicos combustibles. D34: la tecnología mejora el rendimiento pero siempre cuesta energía, agua, material o trabajo.
- Pilar 3 «Nada desaparece» y su anti-pilar «Sin recursos que aparezcan sin origen ni ciclos». Pilar 2: el jugador fija condiciones (prioridades), no órdenes.
- `produccion/recursos-y-materiales`: «subproducto» y «residuo» son el papel de un recurso en un proceso concreto y lo define este subsistema (regla 5); madera → leña (regla 10); dueño de D33 y de que una conversión no cree masa (Casos límite).
- `partida/tiempo`, regla 4, clase 5 (flujos de la actividad × k), opción C de `propuesta-tiempo-observable.md`.

## Visión general
Un **proceso** es una receta con dueño y sitio: consume unas cantidades de recursos y devuelve otras, en un lugar (su ancla) donde trabaja un colono con un puesto de proceso. Este subsistema no inventa recursos de la nada ni produce por tick: el colono hace **ciclos**, cada ciclo es una operación indivisible de recursos y la masa que entra es exactamente la que sale, en recursos o devuelta al mundo (F1).

Todo proceso se hace con **trabajo**: un colono lo ejecuta ciclo a ciclo (trocear, apilar y voltear un compost). Un proceso puede añadir una **maduración**: lo producido tarda unos días naturales en nacer (compost, y más adelante secado o cocción), y ese tiempo lo pone el reloj natural (tasa lenta, ×k), no el colono.

Los procesos del MVP son los que piden los sistemas aprobados, ni uno más (alcance cerrado de esta sesión):
- `trocear_madera`: recursos pide que la madera se pueda convertir en leña y que la leña nunca dé madera. Deja **serrín** como subproducto.
- `compostar`: da sumidero al **residuo vegetal** y al serrín, que en un almacenamiento no tienen ninguno (recursos, regla 10 y Casos límite). Produce **compost**, una enmienda del suelo.

El grano **no se procesa** en el MVP: es `comida` directa (cultivos, pregunta 15). Ladrillo, adobe, cerámica, cal y piedra labrada son catálogo futuro: minería suministra arcilla y piedra, pero ningún sistema aprobado consume esos productos todavía (regla 14).

Procesos y subproductos no mueve recursos entre almacenamientos (transporte), no decide cuánta gente trabaja (trabajo) ni cómo es el edificio (edificios); declara qué ocurre dentro y qué deja.

## Fantasía del jugador
El jugador **ve** la cadena: un colono lleva troncos al aserradero, suena la sierra, la pila de leña crece y a su lado un montón de serrín, dorado y visible. Sin que nadie se lo diga, ese serrín acaba en la compostera junto al matorral retirado, y semanas después hay un montón oscuro de compost que alguien llevará al campo. No hay flechas ni avisos de «va a pasar»: solo lo que está pasando.

Decide **dónde** poner la mesa de corte y la compostera y **qué importa más** (prioridad alta a la leña en otoño). Nunca asigna colonos a un banco ni arrastra deslizadores (pilar 2). Lo que nunca debe sentir: que un subproducto desaparece porque «no había dónde guardarlo», o que una receta saca más de lo que entró (pilar 3).

## Diseño detallado
### Reglas
1. **Qué es un proceso.** Cada proceso se define en `data/` con ID de texto estable y se valida al arrancar. Declara:
   - su **ancla** (`ancla`): el tipo de edificio de proceso o de subzona de proceso donde ocurre (zonas, regla 7), y las **capacidades** que exige a la zona;
   - sus **entradas**: lista de (recurso o etiqueta de uso, variante fijada si hace falta). Una entrada por etiqueta (`compostable`) acepta cualquier recurso que la lleve;
   - sus **salidas**: lista de (recurso, `papel`, `fraccion_masa`), con `papel` ∈ {`principal`, `subproducto`}, más una fracción opcional **devuelta al mundo** con su forma (regla 3);
   - el **ciclo**: `entrada_ciclo_kg` (masa de entradas por ciclo), `horas_ref_ciclo` (horas de referencia de trabajo por ciclo) y, opcional, `dias_maduracion` (días naturales que tarda en nacer lo producido; 0 si nace al cerrar el ciclo);
   - la **categoría de habilidad** del puesto y su **atributo principal** (trabajo, F3);
   - el destino de lo que produce (regla 5).

   Los mods de datos añaden procesos con el mismo esquema (D17). Un ID nunca se renombra ni se reutiliza. El esquema y el motor de ciclos son de este subsistema; las **recetas** de cocina y de herramientas las declaran sus dueños con este esquema, y se registran en este catálogo (regla 13).
2. **Validación al arrancar.** Se rechaza el proceso con:
   - una entrada o salida a un ID, etiqueta o forma de devolución que no existe;
   - `Σ fracciones` (salidas + devuelto) distinto de exactamente 1 (regla 3);
   - una fracción de **salida** ≤ 0 (una salida declarada con fracción 0 no existe: se quita de la lista) o una fracción devuelta < 0 (0 equivale a no declararla); una salida en piezas se acepta con cualquier fracción: el acumulador de la regla 9 reparte las unidades enteras;
   - ningún `principal` entre sus salidas;
   - `horas_ref_ciclo` ≤ 0, `entrada_ciclo_kg` ≤ 0 o `dias_maduracion` < 0;
   - una conversión de **leña a madera** (recursos, regla 10; Casos límite): con `Σ fracciones = 1` ningún proceso ni ciclo de procesos puede crear masa, así que esa es la única validación de grafo que hace falta;
   - un ancla de tipo desconocido o un edificio de función `proceso` sin `puestos_proceso` ≥ 1 (edificios, regla 7).

   **Avisa, sin rechazar**, de un proceso de este catálogo cuya salida `principal` lleva la etiqueta `alimento` y no lo declara `produccion/cocina` (regla 13: la frontera es de cocina).
3. **Conservación por masa** (pilar 3; F1). Un proceso **no crea masa ni la pierde sin destino**: la masa consumida en un ciclo (F2 de recursos) es exactamente la masa de sus salidas más la devuelta al mundo.
   - Las salidas se declaran por **fracción de masa**, no por cantidad: la cantidad de cada una sale de `fraccion × masa_consumida / masa_por_unidad`. Así cambiar la masa de un recurso en `data/` no rompe la conservación.
   - Lo que se pierde físicamente (agua que se evapora, CO₂ de un compost o de una hoguera) se declara como **devuelto al mundo** en una **forma de la lista cerrada** `atmosfera` (vapor de agua y gases). Es una **salida** de tipo «devuelta al mundo» de los recursos consumidos. Decisión del usuario, 2026-11-30 (pregunta 2): la forma `atmosfera` se añade a la lista cerrada de formas de devolución.
   - **Exactitud con masas distintas.** La conservación se comprueba en **kg**, no en unidades: cada entrada aporta `cantidad × ρ` y cada salida `fraccion × M` (exacta). Para que `q_j = fraccion_j × M / ρ_j` y `q_j × ρ_j` vuelvan a dar la masa sin resto, `masa_por_unidad_kg` es un **decimal exacto** en `data/` y las cantidades son exactas (racionales: 40 kg de serrín son 2/30 m³, sin redondeo). Un float no garantiza la igualdad. (Decisión del usuario, 2026-11-30 — propuesta 8 a recursos: `masa_por_unidad_kg` pasa de float a decimal exacto; el ADR de cantidades exactas fija el tipo.)
   - Un proceso solo consume recursos **libres y reservados por él** (recursos, regla 8), nunca lo comprometido de un grupo.
4. **El ciclo** (F1, F3; la unidad de trabajo). Un colono con un puesto de proceso hace tandas de ciclos:
   1. **Reserva y recoge** las entradas de un almacenamiento con lo reservable (recursos, F3), el más cercano en línea recta al sitio y, en empate, el de menor identificador. Va a buscarlas él mismo: en el MVP no hay entrega a domicilio (transporte, regla 5), como la leña del calor. Decisión del usuario, 2026-11-30 (pregunta 9).
   2. **Lleva** la carga al sitio. La cantidad de una tanda es la menor entre lo que aguanta (carga de transporte, F1 y F2, × k), lo reservable y lo que cabe en el ancla. El viaje cuenta como horas del puesto (como en recolección) y no se escala por k: el colono se ve andar a su ritmo.
   3. **Consume** las entradas de un ciclo: pasan de su mano a **en proceso** (F4 de recursos, propuesta 1) y empieza el ciclo. Una entrada por etiqueta se consume por orden de menor identificador de recurso **hasta completar `entrada_ciclo_kg` de masa** (no de unidades) o agotar lo que lleva; la parte consumida de cada recurso se **anota por recurso** en el ciclo.
   4. **Termina el ciclo** tras `horas_ref_ciclo / (ef × k)` horas en el sitio (`ef` de trabajo; k = `factor_calendario`). En un proceso **sin maduración** salen las salidas, nacen según la regla 5 y el consumo se cierra. En uno **con maduración** el cierre solo pasa la masa a **madurando** (sigue en P, con su composición por recurso): las salidas y lo devuelto a `atmosfera` salen **al nacer el lote** (regla 8), no antes.
   5. Repite hasta agotar su carga o su jornada; vuelve a por más si hay entrada y su proceso sigue **operativo** (zonas, regla 7).
   - Cada ciclo es **una sola operación indivisible**: entradas y salidas cambian a la vez en la misma fase (recursos, regla 14), sin estados a medias. Lo que produce un colono lo ven los demás sistemas desde la fase 1 del paso siguiente.
   - **Tiempo observable** (`partida/tiempo`, regla 4, clase 5; opción C). La cantidad natural de un ciclo **no se multiplica por k** (un tronco no da k troncos de leña: sería masa de la nada). Escala la **cadencia**: cada ciclo dura 1/k del tiempo natural, así que el colono hace k ciclos por hora de referencia y se **ve** cada uno, a k veces la velocidad del andar. La carga por viaje escala por k (transporte). Cuando una salida en piezas × k no es entera, el **acumulador racional por acto** de recursos (regla 6) reparte las unidades; los continuos (m³, kg, l) no lo necesitan.
   - **Fin de jornada.** Al acabar la jornada del puesto, el ciclo en curso se termina si le falta por hacer menos que el umbral de «10 minutos» de transporte (su regla 10, no se duplica); si le falta más, se detiene y se reanuda en la jornada siguiente sin perder masa (la entrada ya consumida sigue *en proceso*, **atada al puesto y no al colono**: otro colono del puesto, o el mismo al día siguiente, la reanuda); la entrada que lleva y no ha consumido se deja como **montón suelto** en la celda de acceso del ancla (recursos, regla 9). Nada desaparece.
5. **Subproductos: papel, destino y sitio.**
   - «Subproducto» es el **papel** de una salida en un proceso (recursos, regla 5), no una propiedad del recurso: el serrín es subproducto del troceado y materia prima del compost. Un recurso puede ser `principal` en un proceso y `subproducto` en otro.
   - **Todo ciclo deja todas sus salidas**, principales y subproductos, aunque no haya dónde guardarlas: lo que no cabe nace como **montón suelto** en la celda del ancla (recursos, regla 9). Un subproducto nunca se descarta ni se pierde por falta de «recipiente adecuado» (pilar 3, D33); pierde utilidad, no existencia.
   - **Dónde nace.** Las salidas de un ciclo sin maduración nacen con la regla 9 de recursos: en el almacenamiento **local** de la zona urbana del trabajador que produce, si tiene hueco; si no, o si no hay local que lo admita, como montón en la celda de acceso del ancla (para una subzona, su celda de menor identificador). La zona urbana del productor es la del ancla (zonas, regla 10). La elección entre locales la hace almacenamiento (su regla 4). Lo que **madura** nace siempre como **montón en el ancla**: nada lo lleva a un almacén lejano de golpe; transporte lo recoge (regla 8).
   - **Destino.** El destino de un subproducto no es un «sitio» fijo sino el **uso que otro proceso o sistema le dé**: la lista de consumidores aparece en la ficha de cada recurso (F5). Desde el almacén general, el flujo y el exceso de transporte lo llevan donde haya hueco y prioridad. El subproducto que **ningún sistema consuma** (p. ej. ceniza sin enmienda aprobada, serrín sin compostera) se acumula visible en pila o montón: es el estado de la colonia, no un fallo.
6. **Cuándo para un proceso.** Estado «Detenido por el productor» de zonas (regla 7):
   - **Sin entrada**: no hay entrada reservable de ese proceso en ningún almacenamiento, o el ancla no tiene cabida (F3).
   - **Sin hueco del principal** (solo procesos **sin maduración**): el producto `principal` no tiene hueco en ningún local de la zona urbana (almacenamiento, regla 5). El proceso se pausa y el colono queda en **ocio** sin desasignarse (trabajo; zonas, regla 8). Es la única razón de parada por salida: **un subproducto sin hueco nunca detiene el proceso**, forma montón. Un proceso **con maduración** no para por salida: lo que madura nace siempre como montón en el ancla (regla 8), sin necesitar hueco.
   - Decisión del usuario, 2026-11-30 (pregunta 3): para por falta de hueco solo del principal, nunca de un subproducto.
7. **Prioridades de producción** (borrador §Prioridades de producción; pilar 2). Cada proceso lleva un nivel **baja, normal o alta** (los de trabajo) en cada zona urbana, **por defecto normal**; lo fija el jugador en el panel de la zona (zonas, regla 12). Es una condición, no una orden: el nivel decide dos cosas y nada más.
   1. **El nivel del puesto de proceso** que publica a trabajo: reparte el aforo y asigna a los colonos libres (zonas, regla 8; trabajo, regla de prioridad).
   2. **El orden de reserva** cuando dos procesos de la misma zona piden el mismo recurso libre en el mismo paso: primero el de nivel más alto; en empate, el de menor identificador de proceso, y después el de menor identificador de puesto (determinista, recursos, reglas 8 y 14). Nunca se toma lo ya reservado.
   - No hay demanda de transporte de entradas (regla 4), así que el nivel no sube la prioridad de ningún traslado.
   - No hay «mínimo» ni «máximo de stock» por proceso en el MVP: el freno es el hueco del principal (regla 6) y los límites de los almacenamientos (almacenamiento, reglas 7 y 9). Decisión del usuario, 2026-11-30 (pregunta 4): sin límite de stock por proceso (duplicaría los límites de almacenamiento).
8. **Maduración.** Si el proceso declara `dias_maduracion` > 0, el ciclo de trabajo **carga** el ancla y lo producido tarda en nacer. La carga vive **en proceso**, visible en el ancla (una pila propia; propuesta 1 a recursos). Los ciclos del mismo día de juego se juntan en un **lote** que madura junto; el lote guarda la **masa por recurso de lo consumido** y su `dia_natural_inicio` = contador de días naturales de tiempo **al cierre del día de juego** en que se cargó. Al acabar, las salidas (calculadas por F1 sobre la masa total del lote) nacen como **montón en el ancla** (regla 5) junto con la devolución a `atmosfera`, y transporte las recoge como cualquier montón (su demanda 1). La duración es `dias_maduracion` en **días naturales**, aplicada como **tasa lenta** × k por día de juego (`partida/tiempo`, regla 4, tasas lentas): el lote nace en el primer paso diario en que `contador − dia_natural_inicio ≥ dias_maduracion` (granularidad de un paso diario, ≤ k días naturales). Así a 1x se ve avanzar sin que los k de la actividad la acorten. Mientras madura no se reserva ni cuenta en las existencias, aunque se ve. Al acabar nacen sus salidas por la regla 5. Decisión del usuario, 2026-11-30 (pregunta 10): estado `P` y salida en un montón en el ancla.
9. **Unidades enteras (piezas).** Si una salida se mide en piezas (ladrillos, fuera del MVP), la regla 3 calcula su cantidad fraccionaria y el **acumulador racional** de recursos (regla 6) entrega piezas enteras por ciclo, sin resto perdido: el resto se arrastra al siguiente ciclo del **mismo puesto de proceso** y se conserva en el guardado. Qué es un acumulador y de quién es su tipo lo decide el ADR (recursos, `partida/tiempo` F2).
10. **Quién trabaja en un proceso.** Un proceso necesita un **puesto de proceso** de su ancla (edificios, regla 8; zonas, regla 8). Los puestos se descuentan del aforo; sin edificio de trabajadores el proceso está *Sin aforo*. Los genéricos del dominio **no** hacen procesos (zonas, regla 8). La eficiencia `ef`, la habilidad y la práctica son de `colonos/trabajo`: este subsistema solo declara la **categoría de habilidad** y el **atributo principal** de cada proceso.
    - `trocear_madera`: categoría `artesania`, atributo principal Manos, secundario Cuerpo. `compostar`: categoría `artesania`, Cuerpo (atributos del 2026-12-17; donde las tablas de este documento digan Fuerza o Resistencia, es Cuerpo). Decisión del usuario, 2026-11-30 (pregunta 5): categoría `artesania` para todos los procesos del MVP (`colonos/atributos-y-habilidades` la añade «con sus sistemas», regla 3).
11. **Efectos de los residuos acumulados (D33).** Este subsistema es el dueño de D33. En el MVP sus efectos son **solo físicos y visibles**:
    - ocupan sitio y se ven (recursos, regla 9: montones siempre visibles; sin umbral mínimo);
    - el residuo vegetal en un montón se pudre y vuelve al suelo (vegetación; recursos, regla 9); en un almacenamiento se acumula hasta que `compostar` lo consuma;
    - no hay higiene, plagas ni ánimo por residuos: no existen aún los sistemas que los reciben (necesidades, salud, fauna). Quedan como **ganchos** de datos (regla 12).
    - Decisión del usuario, 2026-11-30 (pregunta 6): sin efectos de higiene, plagas ni ánimo en el MVP.
12. **Ganchos de datos para efectos futuros.** El esquema de un recurso o proceso admite un bloque opcional `efectos_acumulacion` (lista de (efecto, escala, radio)), sin lógica ni valores en el MVP. Los sistemas futuros (higiene, plagas) lo leen; mientras no existan, no hace nada. Se valida si aparece (el efecto debe existir en el catálogo).
13. **Frontera con `produccion/cocina` y `produccion/herramientas`** (sin especificar). Se fija aquí para que ellos la heredan:
    - **De este subsistema**: el esquema de proceso, el motor de ciclos (reglas 3 a 9), la conservación por masa, los subproductos y su destino, las prioridades, los procesos de materiales, combustibles y enmiendas (madera, leña, carbón, arcilla, piedra, metal, textil) y el catálogo único (el registro de todas las recetas).
    - **De `produccion/cocina`**: toda receta cuya salida `principal` tenga la etiqueta `alimento` (moler, cocinar, hornear, conservar, ahumar), su deterioro y su consumo por `colonos/nutricion`. Los **subproductos no comestibles** de sus recetas (salvado, huesos, orujo) siguen las reglas 5 y 6 de aquí: cocina los declara con este esquema.
    - **De `produccion/herramientas`**: qué es una herramienta, su desgaste y su efecto en `ef`. **Fabricar** una herramienta es un proceso de este esquema (receta, ancla, trabajo) que declara herramientas, no este subsistema.
    - **Molienda del grano**: fuera del MVP. Cuando exista, es una receta de cocina (su salida es `alimento`). Decisión del usuario, 2026-11-30 (pregunta 7): la frontera es la etiqueta `alimento` de la salida principal.
14. **Alcance del MVP.** Secar fruta (`dry_prickly_pear`) es un proceso de `produccion/cocina` (regla 13), al aire libre en el secadero y desde el primer día, sin técnica ni leña; llega después del MVP. Del MVP, solo `trocear_madera` y `compostar`, con el edificio `aserradero` (función `proceso`) y la subzona `compostera`. Decisión del usuario, 2026-11-30 (pregunta 1): `aserrar_tablas`, ladrillo y adobe quedan fuera porque ningún sistema aprobado consume tablas, ladrillo ni adobe (sin consumidor no hay cadena). Ver «Catálogo futuro».
15. **Lo que el jugador no puede hacer:** crear ni borrar recursos, ordenar un ciclo, escoger qué colono trabaja (salvo cupos y fijaciones opcionales de trabajo, reglas 31–33) ni cambiar las fracciones de una receta (son datos). Sí puede: delimitar una zona con su aserradero o compostera, cambiar la prioridad de un proceso, y subir o bajar las prioridades y límites de los almacenamientos.
16. **Determinismo.** No hay azar en los procesos del MVP: las cantidades salen de las fracciones y las masas de `data/`; el orden de reserva (regla 7) y la elección del almacenamiento (regla 4) son totales. Un mod de código que añada azar usa el RNG con semilla de la simulación.

### Estados y transiciones
**Un colono con puesto de proceso** (por ciclo; el estado del proceso en la zona es el de zonas, regla 7):

| Estado | Pasa a | Cuando |
|---|---|---|
| Sin entrada | Yendo a por entrada | Hay entrada reservable y el proceso está operativo |
| Yendo a por entrada | Cargando | Llega al almacenamiento y reserva (recursos, regla 8) |
| Cargando | Llevando entrada | Ha cogido la tanda (F3) |
| Llevando entrada | En ciclo | Llega al ancla y consume un ciclo (la masa pasa a *en proceso*) |
| En ciclo | En ciclo / Llevando salida | Cierra el ciclo (F2): nacen las salidas; sigue si le queda carga |
| Llevando salida | Sin entrada | Deja el principal y el subproducto en el local de su zona o en un montón (regla 5) |
| (cualquiera) | Sin entrada o Ocio | Fin de jornada (regla 4) o proceso Detenido por el productor (regla 6) |

**Una carga en maduración:**

| Estado | Cuenta en existencias | Pasa a | Cuando |
|---|---|---|---|
| En proceso (madurando) | No (cuenta en P, visible) | Nacida | Pasan `dias_maduracion` naturales (F4) |
| Nacida | Según dónde nazca (montón en el ancla) | Suelta → almacenamiento | La recoge transporte (demanda 1) |

**Cambio de prioridad o de ancla durante un ciclo:** el ciclo en curso se termina con el nivel con el que empezó; el cambio vale desde el siguiente. Si el ancla deja de ser funcional (anegado, retirada) el ciclo en curso se **detiene sin perder masa**: la entrada ya consumida queda en proceso y el ciclo se reanuda cuando el ancla vuelve a ser funcional; si el ancla se destruye, lo que contenía queda como montón en sus celdas (recursos, Casos límite; regla 9).

### Interacción con otros sistemas
Todo cambio de recursos llega como comando con su tipo y su emisor (recursos, regla 6).

| Sistema | Entra a procesos | Sale de procesos | Dueño de la interfaz |
|---|---|---|---|
| produccion/recursos-y-materiales (aprobada) | Existencias reservables; masa por unidad; catálogo y esquema; reservas | Salidas consumidas (tipo «consumido por un proceso»), producidas (tipo «producido por un proceso»), devueltas al mundo (`atmosfera`); el nuevo recurso `serrin` y `compost` | Recursos: catálogo y existencias. Procesos: recetas |
| produccion/zonas (aprobada) | Zona urbana del productor; procesos operativos y su estado; capacidades; locales de la zona | Tipos de subzona de proceso y de edificio de proceso; requisitos (ancla, capacidades); prioridad por proceso y por zona | Zonas: sitio y panel. Procesos: requisitos y prioridades |
| construccion/edificios (aprobada) | Edificio de proceso funcional; sus `puestos_proceso`; celda de acceso | Tipo de edificio `aserradero` (función `proceso`) y sus `puestos_proceso` | Edificios: forma. Procesos: qué se hace dentro |
| colonos/trabajo (aprobada) | Quién ocupa el puesto; `ef`; `horas_efectivas` (k aplicado); jornada del edificio | Nivel de prioridad del puesto; categoría de habilidad y atributo principal por proceso | Trabajo: asignación y eficiencia. Procesos: tareas |
| logistica/almacenamiento (aprobada) | Hueco por recurso (para parar); elección del local; admisibles | Qué recursos nuevos deben admitir (`serrin`, `compost`); montones de salida | Almacenamiento: guardar y ofrecer. Procesos: producir y parar |
| logistica/transporte (aprobada) | Capacidad de carga (F1, F2, × k); umbral de fin de jornada; recogida de montones y de lo madurado | Nada nuevo: no hay demanda de entrada (no hay entrega a domicilio) | Transporte |
| partida/tiempo (aprobada) | `factor_calendario` k; día natural de la tasa lenta | Clase del proceso: flujo de la actividad × k (ciclos) y tasa lenta (maduración) | Tiempo |
| produccion/mineria, produccion/recoleccion, agricultura/cultivos (aprobadas) | Materias primas que consumen procesos futuros (arcilla, piedra, madera); residuos (rastrojo no recogible en el MVP) | Nada en el MVP | Cada uno |
| mundo/suelo (borrador) | Compost como `enmienda` (ficha propia) | Recurso con etiqueta `enmienda` | Suelo: efecto en `mo_pct` y `ph` |
| produccion/cocina, produccion/herramientas (sin especificar) | Sus recetas con este esquema; su frontera (regla 13) | Esquema, motor de ciclos, subproductos | Procesos: esquema. Ellos: recetas |
| interfaz/capas-de-informacion y paneles (por diseñar) | Estado de procesos, prioridades, lotes en maduración | Los datos de «Requisitos de interfaz» | Interfaz |

### Propuestas a otros sistemas
Los documentos aprobados no se editan aquí: las aplica la sesión principal por `/propagate-design-change`.
Los documentos aprobados no se editan aquí; cada propuesta da el documento, el lugar y el cambio exacto. Las decisiones de fondo son del usuario (2026-11-30); falta solo aplicarlas con `/propagate-design-change` en modo admin.
1. **A `produccion/recursos-y-materiales`** (aprobada). Seis cambios:
   - **F4, fórmula** (`### F4. Conservación`): `Σ entradas(r,v) − Σ salidas(r,v) = E(r,v) + T(r,v) + O(r,v) + S(r,v)` → `… = E + T + O + S + P`. En la tabla de variables, añadir «P: en proceso (consumido por un proceso cuyo ciclo no ha cerrado, o madurando)».
   - **F4, «Cuándo se comprueba»**: «Lo que consume un proceso es una salida al empezar, y lo que produce, una entrada al terminar; no hay término «en proceso».» → «Lo que consume un proceso es una salida al empezar el ciclo y pasa a P; al cerrar el ciclo, P baja y lo producido entra. Un ciclo se cierra en una sola operación (`procesos-y-subproductos`, regla 4).»
   - **Regla 6, «devuelto al mundo»** (línea «En el MVP solo hay una: terreno…»): → «En el MVP hay dos: terreno (rellenos y elevaciones de terraformación) y `atmosfera` (vapor de agua y gases que un proceso pierde, `procesos-y-subproductos`, regla 3). Otras, como la enmienda del suelo, las añade su sistema a esa lista.» Igual en «Contenido en `data/`» (`terreno` → `terreno` y `atmosfera`).
   - **Regla 5 y «Contenido en `data/`»**: añadir la etiqueta `compostable` a la lista de etiquetas (construcción, combustible, relleno, `alimento`, `enmienda`, forraje, `compostable`) y ponérsela a `residuos_vegetales` en la tabla de la regla 12.
   - **Regla 12, tabla y inventario**: dos filas nuevas. `serrin` — m³ — `compostable` — origen: «Trocear madera» — destino: «Compostar»; `compost` — m³ — `enmienda` — origen: «Compostar» — destino: «Enmienda del suelo (`mundo/suelo`); sin sumidero hasta que suelo la aplique, como la `ceniza`». Parámetros: `masa_por_unidad_kg` de `serrin` 600 (450–800) y de `compost` 800 (600–1000).
   - **Regla 6, tipos de entrada/salida**: añadir «consumido por un proceso» (ya existe como salida «consumido»: basta aclararlo), «producido por un proceso» y «devuelto al mundo: atmósfera» al registro de dueños; el dueño es `procesos-y-subproductos` (ADR).
2. **A `logistica/almacenamiento`** (aprobada). Regla 3 y «Contenido en `data/`»: los recursos admisibles de `pila_exterior` pasan a incluir `serrin` y `compost`. **Aviso:** el límite por defecto de `residuos_vegetales` en un local es 0 (decisión del 2026-11-27); `compostar` solo recibe serrín salvo que el jugador suba ese límite o el residuo esté reservable en otro almacenamiento (decisión del usuario, 2026-11-30: lo sube el jugador). Sin cambio de código.
3. **A `produccion/zonas`** (aprobada). Regla 4 («MVP. … Los tipos de subzona de procesos (mesa de corte, secadero) los declarará procesos»): → «… `compostera` (subzona de proceso del MVP; el aserradero es un edificio). Mesa de corte y secadero quedan para el catálogo futuro.» Sin más cambios: el panel (regla 12) ya lista estado y prioridad por proceso.
4. **A `construccion/edificios`** (aprobada). Catálogo de tipos del MVP y Parámetros: añadir `aserradero`, función `proceso`, `puestos_proceso` = 2; costes, lados y superficie mínimos los fija edificios (no se proponen aquí).
5. **A `colonos/atributos-y-habilidades`** (aprobada). Regla 3, línea «Metales, Artesanía, Ganadería… se añaden con sus sistemas»: → «Artesanía existe desde `procesos-y-subproductos` (atributo principal Fuerza en `trocear_madera`, Resistencia en `compostar`); Metales, Ganadería… se añaden con sus sistemas.» Resistencia es secundaria en `trocear_madera`, como en la tala.
6. **A `mundo/suelo`** (borrador; editable en su sesión). Ficha de enmienda del `compost` (efecto en `mo_pct` y `ph`) con el esquema de la de la `ceniza`; el compost nace en un montón y se aplica desde un almacenamiento.
8. **A `produccion/recursos-y-materiales`** (aprobada; segunda revisión). F2 y «Contenido en `data/`»: `masa_por_unidad_kg` de tipo float → **decimal exacto** (con `masa_por_unidad_kg` = 1 si la unidad es kg), para que la conservación por masa de un proceso con entradas de masa distinta sea exacta (regla 3 de procesos). Además, F4 «Cuándo se comprueba»: un lote en maduración que se destruye devuelve a montones las entradas consumidas, por recurso (P baja, S sube).
7. **A `colonos/necesidades`** (aprobada; nota, no bloquea). Regla del quemado (F5; «deja ceniza»): declarar la masa que no es ceniza como devuelta al mundo `atmosfera`, para que F4 cuadre con la misma regla de conservación por masa. Hoy 1 m³ de leña (600 kg) deja `ceniza` sin masa de salida explícita.

## Procesos del MVP
Los valores son **provisionales hasta el soak** y van a `data/` (Parámetros).

| ID | Maduración | Ancla | Entradas | Salidas (fracción de masa) | Puestos | Habilidad |
|---|---|---|---|---|---|---|
| `trocear_madera` | no | edificio `aserradero` | `madera` | `lena` principal 0,95; `serrin` subproducto 0,05 | 2 (del edificio) | `artesania`, Fuerza |
| `compostar` | sí, 90 días naturales | subzona `compostera` | cualquier recurso `compostable` (`residuos_vegetales`, `serrin`) | `compost` principal 0,50; devuelto `atmosfera` 0,50 | 1 (de la subzona) | `artesania`, Resistencia |

- **`trocear_madera`** es la conversión de madera en leña de recursos (regla 10): irreversible (no hay proceso inverso). La fracción de serrín es pequeña pero **nunca 0**: el corte deja serrín (física). Si en `data/` se pone 0, el serrín deja de existir y el validador rechaza un proceso cuyo subproducto declarado tenga fracción 0.
- **`compostar`**: el colono apila el material compostable y lo voltea (ciclo de trabajo); la pila **madura** `dias_maduracion` días naturales (regla 8) y al acabar nace compost. Sin relación carbono/nitrógeno en el MVP: acepta cualquier mezcla de recursos `compostable` (es un valor del grafo de datos futuro, no una regla). Decisión del usuario, 2026-11-30 (pregunta 8): compost sin C/N. El residuo vegetal solo llega al compost si el jugador sube su límite de local (decisión del usuario, 2026-11-30).
- **Cadena visible**: tala (`recoleccion`) → madera en pila → `trocear_madera` → leña (calor) y serrín → `compostar` (+ residuo vegetal) → compost, una enmienda del suelo (mismo mecanismo que la ceniza, `mundo/suelo`).
- **Destino del compost y la ceniza (D-A4, revisión cruzada 2026-11-30; `[PREGUNTA: aplicada la recomendada]`):** la zona `cultivo` los aplica a sus celdas desde la pila local de su zona urbana con la tarea `abonar` (`agricultura/cultivos`, Preguntas abiertas) y el comando `AplicarEnmienda` de suelo (regla 8). Ya no son un recurso sin sumidero: sin zona de cultivo con celdas libres se acumulan visibles en pila, que es el estado de la colonia. Alternativa descartada por ahora: sacar `compostar` del MVP. Aun así el compostaje **encoge** el volumen que pesa sobre los almacenes (80 kg de residuo dejan 40 kg de compost).

### Catálogo futuro (esbozo, sin reglas ni valores)
Se lista para que el esquema lo admita; cada uno exigirá decisión del usuario y datos propios. No está en el MVP.

| Proceso | Entradas → salidas | Subproductos y su destino | Desbloquea / dueño del consumidor |
|---|---|---|---|
| `aserrar_tablas` | `madera` → `tablas` | `serrin` (compost), `astillas` (leña o relleno) | Edificios y caminos que pidan tablas |
| `secar_madera` (maduración) | madera verde → madera seca | vapor (`atmosfera`) | Rango de masa de madera/leña (recursos, Parámetros) |
| `carbon_vegetal` (D35) | `lena` → `carbon_vegetal` | ceniza, gases (`atmosfera`) | Fundición, calor de mayor potencia |
| `moldear_adobe`, `cocer_ladrillo` | `tierra` (arcilla) + `residuos_vegetales`/paja → `adobe`, `ladrillo` | `fragmentos_arcilla` (relleno), ceniza | Edificios de barro y de ladrillo; minería suministra la arcilla |
| `labrar_piedra`, `quemar_cal` | `piedra` → `piedra_labrada`, `cal` | ripio (= `tierra` sustrato grava, pregunta 9 de minería), polvo | Edificios y caminos |
| `fundir_metal` | mena + `carbon_vegetal` → `metal_en_bruto` | `escoria` (relleno, firme) | Herramientas (fabricar) |
| `curtir`, `hilar`, `tejer` | cuero, lana → textil | residuos orgánicos (compost) | Ganadería, vestido |
| `moler_grano`, `prensar_aceite` | grano, aceituna → `harina`, `aceite` | salvado, orujo (forraje, compost) | **Cocina** (frontera, regla 13) |

## Fórmulas

### F1. Balance de masa de un ciclo (invariante)
`Σ_i m_ent,i = Σ_j m_sal,j + m_dev` · `q_j = fraccion_j × M / ρ_j` con `M = Σ_i m_ent,i`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| m_ent,i | cantidad exacta | > 0 | kg | calculado (F2 de recursos) | Masa de cada entrada consumida en el ciclo |
| M | cantidad exacta | > 0 | kg | calculado | Masa total consumida; `entrada_ciclo_kg` en un ciclo completo, menos en una entrada parcial |
| fraccion_j | decimal exacto | [0, 1] | — | data/ | Fracción de masa de cada salida y de lo devuelto, con `Σ = 1` (validación, regla 2) |
| ρ_j | decimal exacto | > 0 | kg/unidad | data/ | `masa_por_unidad_kg` de la salida j (recursos, F2; propuesta 8: hoy float) |
| m_dev | cantidad exacta | ≥ 0 | kg | calculado | Masa devuelta al mundo (`atmosfera`) |

**Rango de salida:** cada `q_j` ≥ 0, entera si es pieza (acumulador, regla 9). `Σ m_sal + m_dev = M` exacto: **no se ajusta ningún valor para que cuadre** (recursos, F4). El resto de un ciclo parcial se arrastra solo en piezas.
**Ejemplo:** 0,05 m³ de madera (30 kg), `trocear_madera`: `lena` 0,95 × 30 / 600 = 0,0475 m³; `serrin` 0,05 × 30 / 600 = 0,0025 m³; `m_dev` = 0. 28,5 + 1,5 = 30. `compostar`: 0,1 m³ de residuo (80 kg): `compost` 0,5 × 80 / 800 = 0,05 m³ (40 kg), `atmosfera` 40 kg.

### F2. Tiempo de un ciclo en el sitio
`t_ciclo = horas_ref_ciclo / (ef × k)` y `ef = ef(colono, puesto)` de `colonos/trabajo`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| horas_ref_ciclo | float | > 0 | h de referencia | data/ | Trabajo de un ciclo a eficiencia 1 y a ritmo natural |
| ef | float | > 0 | — | calculado (trabajo, F7) | Eficiencia del colono en el puesto |
| k | float | ≥ 1 | — | `factor_calendario` (6,0875) | Tiempo observable (clase 5) |

**Rango de salida:** > 0 h de mundo; un ciclo con k = 6,0875 y ef = 1 dura entre segundos y minutos. No incluye el viaje (regla 4).
**Ejemplo:** `trocear_madera`: 0,3 / (1 × 6,0875) = 0,0493 h = 2,96 min. `compostar`: 0,1 / 6,0875 = 0,0164 h ≈ 1 min.

### F3. Cantidad de una tanda y rendimiento horario
`carga_tanda = min(carga_max_kg × k, reservable_kg, cabida_ancla_kg)` · `ciclos_tanda = floor(carga_tanda / entrada_ciclo_kg)` (el resto, si lo hay, es un ciclo parcial) · `kg_por_h_sitio = k × ef × entrada_ciclo_kg / horas_ref_ciclo`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| carga_max_kg | float | > 0 | kg | calculado (transporte, F1, F2) | Lo que aguanta el colono según su Fuerza efectiva y el volumen aparente |
| reservable_kg | cantidad exacta | ≥ 0 | kg | calculado (recursos, F3) | Entrada reservable de ese proceso |
| cabida_ancla_kg | float | > 0 | kg | data/ | Lo que cabe en el ancla a la vez (edificios o subzona), **descontando lo que ya contiene en proceso o madurando**: una compostera llena de lotes en maduración tiene cabida 0 y su proceso está *Sin entrada* hasta que un lote nace |

**Rango de salida:** `carga_tanda` ≥ 0; si es 0 el estado es *Sin entrada*. `kg_por_h_sitio` es el rendimiento en el sitio; el neto incluye el viaje y se mide con F3 de transporte.
**Ejemplo (k = 6,0875, ef = 1):** `trocear_madera`: 6,0875 × 30 / 0,3 = 608,75 kg/h en el sitio (≈ 1,01 m³ de madera por hora), frente a 100 kg/h (0,17 m³/h) natural. El viaje y la carga lo reducen.

### F4. Maduración
`dias_juego_maduracion = dias_maduracion / k` · avance por día de juego = k días naturales (tasa lenta, regla 8) · el lote nace en el primer paso diario con `contador_dias_naturales − dia_natural_inicio ≥ dias_maduracion`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| dias_maduracion | float | > 0 | días naturales | data/ | Duración real de la maduración |
| k | float | ≥ 1 | — | `factor_calendario` | Una tasa lenta se aplica × k por día de juego |

**Rango de salida:** > 0 días de juego, no entero: el lote madura al paso en que se supera el umbral. **Ejemplo:** `compostar`, 90 / 6,0875 = 14,8 días de juego; a 1x (día de 600 s) son ≈ 2,5 h de juego real.

### F5. Consumidores de un recurso (para la ficha y para el estado «sin salida»)
`consumidores(r) = { procesos con r o una etiqueta de r en sus entradas } ∪ { obras, necesidades y suelo que lo declaren }` · `sin_salida(r) = (consumidores(r) = ∅)`

**Rango de salida:** conjunto finito. El panel **dice qué es ahora**, no que un recurso «acabará» en un sitio. Sirve a `balance-check` para detectar cadenas sin salida (regla 14). **Ejemplo:** `serrin` → {`compostar`}; `lena` → {calor mínimo}; `compost` → {suelo, por la tarea `abonar` de la zona `cultivo`}.

## Casos límite
**Ciclos y entradas**
- **Si hay menos entrada que `entrada_ciclo_kg`:** se consume lo que hay y el ciclo es parcial: sus salidas son proporcionales (F1 con M menor) y el tiempo es proporcional a M (F2 × M / `entrada_ciclo_kg`). Una entrada ya reservada de menos de un ciclo no se queda esperando: se procesa.
- **Si la entrada se cancela mientras se lleva** (la reserva se cancela, recursos, regla 8): la tanda se deja como montón en la celda donde esté el colono. Nada desaparece.
- **Si una entrada es una etiqueta (`compostable`) y hay varios recursos de masa distinta:** se consumen en el orden de menor identificador de recurso hasta completar `entrada_ciclo_kg` **de masa**, salvo que el proceso declare una proporción (futuro). El resultado sigue F1 con la masa total. Ejemplo: 50 kg de `residuos_vegetales` (0,0625 m³) y 50 kg de `serrin` (1/12 m³) con ciclo de 80 kg: consume los 50 kg de residuo y 30 kg de serrín (0,05 m³); quedan 20 kg de serrín (1/30 m³) reservables; `compost` = 0,5 × 80 / 800 = 0,05 m³, `atmosfera` 40 kg. Si solo hay 70 kg (40 + 30), el ciclo es parcial: `compost` 0,04375 m³ (35 kg) y 35 kg a `atmosfera`.
- **Si el colono muere, se desasigna o el puesto desaparece con un ciclo detenido o con entrada en la mano:** el ciclo pertenece al puesto y espera a otro colono; la entrada en la mano queda como montón en su celda (como al cancelarse la reserva). Si el puesto o su edificio desaparecen, la masa en proceso, con su composición por recurso, queda como montón en las celdas del ancla. Nada desaparece.
- **Si dos colonos reservan la misma entrada en el mismo paso:** el orden total de recursos, regla 14, y de la prioridad del proceso (regla 7). El segundo ve lo que dejó el primero.
- **Si el proceso no tiene aforo o ancla:** estado de zonas (*Sin aforo*, *Falta el elemento ancla*); el colono, si lo hay, queda en ocio sin desasignarse.

**Salidas y subproductos**
- **Si no hay hueco para el principal:** el proceso se pausa (regla 6). Un ciclo ya empezado termina y su principal nace en un montón en la celda del ancla.
- **Si no hay local que admita el serrín:** nace en un montón en la celda del ancla. Si transporte lo lleva al almacén general, ahí se guarda; si nadie lo admite, el montón sigue ahí y se ve (D33).
- **Si el serrín o el residuo se acumulan sin compostera:** crecen en pila o montón (el residuo, en montón, se pudre y vuelve al suelo: recursos, regla 9). No hay penalización añadida (regla 11).
- **Si el ancla de un proceso de maduración se destruye con una carga dentro:** quedan como montón en las celdas del ancla **las entradas consumidas, por recurso y con su masa** (no el compost: la devolución a `atmosfera` y las salidas aún no han ocurrido) y su tiempo ya madurado se pierde, porque lo suelto no madura (recursos, Casos límite). Nada desaparece y F4 cuadra: P baja y las existencias en montón suben lo mismo.
- **Si la entrada es la madera de la que depende una obra:** no se protege. Las reservas de la obra son de recursos y van primero (reservada ≠ libre); el proceso solo toma lo libre. No hay «madera reservada para construir» fuera de las reservas.
- **Si el jugador trocea toda la madera:** es irreversible (recursos, regla 10); la tensión con el bosque es la buscada (D35). Un proceso no avisa.

**Datos**
- **Si un mod añade un proceso cuyas fracciones suman distinto de 1, o que convierte leña en madera, o que forma un ciclo con ganancia de masa:** la validación lo rechaza al arrancar (regla 2).
- **Si un mod cambia la masa por unidad de un recurso:** las cantidades de salida se recalculan por F1, y la conservación sigue exacta; las **piezas** (acumulador) se redondean con el mismo acumulador.
- **Si un proceso define una salida con ID inexistente:** se rechaza al arrancar. **Si un guardado cita un proceso que ya no existe** (se quitó un mod): lo decide el ADR de guardado y mods (como recursos).

**Tiempo**
- **A 5x o 50x:** el ciclo dura 1/k y se ve; con k = 6,0875 cada ciclo son segundos o minutos de mundo. La cadencia y la maduración van por reloj natural (F4). No hay lógica distinta por velocidad (`partida/tiempo`, regla 6).
- **Si la jornada es muy corta (el aserradero con jornada propia):** un ciclo dura tan poco que cabe siempre; la regla de fin de jornada (regla 4) solo afecta a lo que lleva en la mano.

**Montones y agua**
- **Si un montón de salida cae bajo agua:** no se recoge ni se deja nada en él (recursos, Casos límite); lo nuevo nace en la celda libre más cercana (recursos, regla 9).
- **Si el ancla está Anegada:** el edificio no es funcional y sus procesos *Sin aforo*; la carga en proceso se conserva y se reanuda al bajar el agua (edificios, regla 13).

## Dependencias

**Procesos y subproductos depende de:**

| Sistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| produccion/recursos-y-materiales | Fuerte | Catálogo, esquema, masa, reservas, conservación, acumulador | Aprobada |
| produccion/zonas | Fuerte | Zona urbana, locales, ancla, capacidades, estado «Detenido por el productor», prioridad | Aprobada |
| construccion/edificios | Fuerte | Edificio de proceso, `puestos_proceso`, celda de acceso | Aprobada |
| colonos/trabajo | Fuerte | Puestos, eficiencia, jornada, nivel de prioridad | Aprobada |
| logistica/almacenamiento | Fuerte | Hueco, locales, admisibles, límites | Aprobada |
| logistica/transporte | Fuerte | Carga por viaje, umbral de fin de jornada, recogida de montones | Aprobada |
| partida/tiempo | Fuerte | `factor_calendario`, tasas lentas, orden de fases | Aprobada |
| mundo/suelo | Débil | Compost como enmienda | Borrador |

**Dependen de procesos y subproductos:**

| Sistema | Tipo | Qué usa |
|---|---|---|
| produccion/recursos-y-materiales | Fuerte | Conversión madera → leña, papeles de subproducto y residuo, D33, compost del residuo |
| produccion/zonas | Fuerte | Procesos con ancla y capacidades; prioridad por proceso; tipos de subzona de proceso |
| construccion/edificios | Fuerte | `puestos_proceso`; el tipo `aserradero` |
| produccion/mineria | Débil | Procesos que consumen arcilla, piedra y ripio (catálogo futuro) |
| produccion/cocina, produccion/herramientas, agricultura/ganaderia | Fuerte | El esquema, el motor de ciclos y la frontera (regla 13) |
| mundo/suelo | Débil | Compost como enmienda |

## Parámetros (van a data/)
Todos provisionales hasta el soak (`/soak-test`); las masas son las físicas del texto de recursos.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `trocear_madera.entrada_ciclo_kg` | 30 | 10–60 | Ciclo parcial frecuente; carga mayor que `cabida_ancla` | Muchos ciclos por tanda: más actos visibles, mismo resultado | F1, F3 |
| `trocear_madera.horas_ref_ciclo` | 0,3 | 0,15–1,0 | La leña es cara de hacer: el bosque cercano se tala sin ser troceado | Trocear sale gratis; la madera no tiene coste de oportunidad | F2; D35; `horas_retirar_planta` (terraformación) |
| `trocear_madera.fraccion_serrin` | 0,05 | 0,02–0,10 | El serrín domina las pilas | Casi no hay subproducto (debe ser > 0) | F1; compostar |
| `compostar.entrada_ciclo_kg` | 80 | 40–200 | Ciclo parcial frecuente | Muchos ciclos por tanda | F1, F3 |
| `compostar.horas_ref_ciclo` | 0,1 | 0,05–0,5 | El compost es caro de apilar | Gratis | F2 |
| `compostar.dias_maduracion` | 90 | 45–180 días naturales | Compost casi inalcanzable en una partida corta | Maduración sin sentido | F4; `partida/tiempo` |
| `compostar.fraccion_atmosfera` | 0,50 | 0,30–0,60 | Poco compost, el residuo se come la pila | Compost sin pérdida (no físico) | F1 |
| `masa_por_unidad_kg` de `serrin` (kg/m³) | 600 | 450–800 | Serrín pesado de acarrear | Gratis | F2 de recursos; transporte |
| `masa_por_unidad_kg` de `compost` (kg/m³) | 800 | 600–1000 | Compost lento de acarrear | Gratis | F2; transporte |
| `puestos_proceso` del `aserradero` / de la `compostera` | 2 / 1 | 1–8 | Aforo consumido sin genéricos (zonas, regla 8) | Un proceso inoperable | Zonas, edificios |
| `cabida_ancla_kg` | Por ancla (edificios o subzona) | > `entrada_ciclo_kg` | — | Ciclos parciales siempre | F3 |
| `prioridad_defecto` | normal | baja / normal / alta | — | — | Regla 7 |

**Contenido en `data/` sin rango de balance:** la definición de los procesos (ID, clase, ancla, entradas, salidas, formas de devolución), las dos nuevas formas y etiquetas (`atmosfera`, `compostable`), los recursos `serrin` y `compost`, y la lista de procesos por tipo de edificio o subzona. **Para el modder:** puede añadir procesos con el mismo esquema, formas de devolución y etiquetas; no unidades nuevas (recursos). **Parámetros que se enlazan y no se duplican:** `factor_calendario` (tiempo), `carga_ref_kg` y el umbral de fin de jornada (transporte), `m2_por_plaza` (zonas), `horas_retirar_planta` (terraformación).

## Requisitos visuales y sonoros
- **Aserradero**: edificio con sierra y pila de troncos; sonido de sierra mientras haya un colono en ciclo. **Compostera**: subzona con una pila baja y oscura; sin humo ni efectos de aviso.
- **Serrín**: montón dorado, fino, distinto del haz de ramas de la leña. **Compost**: montón oscuro. Ambos con tamaño por escalones (recursos, Parámetros). Sin umbral mínimo de montón.
- **Ciclo**: el colono se ve cargar, entrar en el sitio (la vista deja de dibujarlo en el interior del edificio, como edificios, regla 8) y salir con lo producido. Un proceso en maduración se ve como una pila con avance perceptible (cambio de color por fracciones), nunca con una cuenta atrás.
- **Sin flechas de flujo, líneas de ruta ni marcas de «va a producir»**: solo el estado (principio transversal).

## Requisitos de interfaz
- **Panel de la zona** (zonas, regla 12): por cada proceso, su **estado** (de zonas, regla 7, con lo que falta), su **prioridad** (baja/normal/alta, control de tres valores), qué **consume y produce** y quién ocupa su puesto.
- **Ficha de recurso**: los **consumidores** (F5) y su papel (principal, subproducto) en cada proceso. Sin sugerencias.
- **Maduración**: la ficha de la carga muestra su cantidad y el **avance** (fracción), sin tiempo restante.
- **Sin avisos propios** de procesos: la falta de entrada o de hueco es estado del proceso, no aviso; el aviso de ocio de edificio es de `interfaz/avisos` (zonas, regla 8).
- **Sin deslizadores de reparto** entre procesos: la prioridad es un nivel de tres valores (pilar 2).

📌 Interfaz: el ux-designer debe especificar el panel de la zona con procesos y la ficha de recurso en `docs/10-sistemas/interfaz/` antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| produccion/recursos-y-materiales | Reglas 5, 6, 8, 9, 10, 11 y 14; F2 (masa), F3 (reservable), F4 (conservación); acumulador racional; Casos límite (madera → leña, «una conversión no crea masa») | Reglas; Fórmulas |
| produccion/zonas | Reglas 7 (capacidades, ancla, estados), 8 (puestos de proceso), 10 (zona del productor), 12 (panel); F2 y F3 | Reglas; Fórmulas |
| colonos/trabajo | Regla de prioridad; `horas_efectivas`; F3 (eficiencia); jornada del puesto | Reglas; Fórmulas |
| construccion/edificios | Reglas 7, 8, 9 (celda de acceso), 13 (Anegado); función `proceso` | Reglas |
| logistica/almacenamiento | Reglas 4 (local), 5 (hueco), 6, 9 (exceso), 3 (admisibles) | Reglas |
| logistica/transporte | Reglas 4, 5, 10 (fin de jornada); F1, F2, F3 | Reglas; Fórmulas |
| partida/tiempo | Regla 4 (clases 2 y 5); F2 (acumulador); `propuesta-tiempo-observable.md` | Reglas |
| produccion/mineria | Pregunta 9 (ripio), arcilla y piedra suministradas | Interacción |

## Pendiente de arquitectura (→ ADR)
- **Estado en proceso (P).** Cómo se guarda lo que consume un ciclo hasta que cierra y cada lote en maduración, y cómo entra en F4 (propuesta 1 a recursos).
- **Ciclos como comandos.** Que un ciclo sea una sola operación indivisible de varios recursos (entradas y salidas) aplicada en la fase 1 del paso siguiente; orden total y registro de dueños con los nuevos tipos.
- **Acumulador racional por puesto** (regla 9): su tipo y su guardado, compartido con el de recursos y `partida/tiempo`. En un proceso con maduración y piezas, a qué se ata el resto (puesto o lote): hoy el MVP no tiene ninguno.
- **Cantidades y masas exactas** (regla 3): `masa_por_unidad_kg` decimal exacto y cantidades racionales; la conservación se verifica en kg.
- **Lotes de maduración** (regla 8): estructura (por día de juego), cadencia por tasa lenta y cómo se guardan.
- **Esquema de procesos en `data/`**: formato, validación del grafo (sin ganancia de masa ni leña → madera) y conversión a estructuras tipadas; si un mod de código puede añadir tipos de proceso o solo datos.
- **Índice de reservas por proceso y prioridad**, recalculado por evento (como el índice de huecos de almacenamiento).

## Preguntas abiertas
Cerrada, **decisión del usuario, 2026-11-30 (D-A4):** la zona `cultivo` aplica compost y ceniza desde su pila local con la tarea `abonar` (`horas_abonar_m2` = 0,02 provisional hasta el soak); detalle en `agricultura/cultivos`. Las once preguntas están resueltas por el usuario (2026-11-30); la 11.ª (límite de `residuos_vegetales` en un local) se cerró así: **lo sube el jugador** (una condición, pilar 2), sin almacenamiento propio en la compostera. Lo provisional hasta el soak (valores de Parámetros) no es pregunta. La propuesta 8 de la segunda revisión la aceptó el usuario al aprobar (2026-11-30).

## Cambios en los documentos aprobados (resumen)
Propuestas 1 a 7 aplicadas en modo admin el 2026-11-30 (sesión `adm-procesos`; ver la entrada «Cambio admin (2026-11-30): propagación de procesos y subproductos» de cada `revisiones.md`). Propuesta 8 (`masa_por_unidad_kg` decimal exacto en recursos), de la segunda revisión: aceptada por el usuario y aplicada en modo admin el 2026-11-30.

