---
titulo: Procesos y subproductos
sistema: produccion/procesos-y-subproductos
estado: borrador
fecha: 2026-11-30
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md, docs/10-sistemas/produccion/zonas/especificacion.md, docs/10-sistemas/colonos/trabajo/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md, docs/10-sistemas/logistica/almacenamiento/especificacion.md, docs/10-sistemas/logistica/transporte/especificacion.md, docs/10-sistemas/produccion/mineria/especificacion.md, docs/10-sistemas/agricultura/cultivos/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/partida/tiempo/propuesta-tiempo-observable.md]
---

# Procesos y subproductos

> Borrador de la sesión en paralelo «procesos», redactado sin usuario delante (`.claude/rules/sesiones.md`). Cada decisión no tomada lleva la recomendada aplicada y `[PREGUNTA: aplicada la recomendada …]`; todas se repiten en «Preguntas abiertas». Lo que afecta a documentos aprobados va como propuesta en «Propuestas a otros sistemas».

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

Hay dos clases de proceso:
- **De trabajo**: lo hace un colono ciclo a ciclo (aserrar, trocear, apilar y voltear un compost). Es la única clase del MVP junto a la maduración.
- **De maduración**: una carga que ya está en su sitio se transforma sola con el tiempo natural (compost, secado, cocción de un horno, más adelante). El colono carga y descarga; el tiempo lo pone el reloj natural (tasa lenta, ×k).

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
   - `clase`: `trabajo` o `maduracion`;
   - su **ancla** (`ancla`): el tipo de edificio de proceso o de subzona de proceso donde ocurre (zonas, regla 7), y las **capacidades** que exige a la zona;
   - sus **entradas**: lista de (recurso o etiqueta de uso, variante fijada si hace falta). Una entrada por etiqueta (`compostable`) acepta cualquier recurso que la lleve;
   - sus **salidas**: lista de (recurso, `papel`, `fraccion_masa`), con `papel` ∈ {`principal`, `subproducto`}, más una fracción opcional **devuelta al mundo** con su forma (regla 3);
   - el **ciclo**: `entrada_ciclo_kg` (masa de entradas por ciclo) y `horas_ref_ciclo` (horas de referencia de trabajo por ciclo; en `maduracion`, `dias_maduracion` naturales);
   - la **categoría de habilidad** del puesto y su **atributo principal** (trabajo, F3);
   - el destino de lo que produce (regla 5).

   Los mods de datos añaden procesos con el mismo esquema (D17). Un ID nunca se renombra ni se reutiliza. El esquema y el motor de ciclos son de este subsistema; las **recetas** de cocina y de herramientas las declaran sus dueños con este esquema, y se registran en este catálogo (regla 13).
2. **Validación al arrancar.** Se rechaza el proceso con:
   - una entrada o salida a un ID, etiqueta o forma de devolución que no existe;
   - `Σ fracciones` (salidas + devuelto) distinto de exactamente 1 (regla 3);
   - una fracción < 0, o una salida en piezas con fracción que no dé unidades enteras sin acumulador (regla 9);
   - ningún `principal` entre sus salidas;
   - un ciclo sin horas, o con `horas_ref_ciclo` ≤ 0, o con `entrada_ciclo_kg` ≤ 0;
   - una conversión de **leña a madera**, o cualquier ciclo de recetas cuyas fracciones permitan crear masa neta: un grafo de procesos sin masa que sube (recursos, regla 10; Casos límite);
   - un ancla de tipo desconocido o un edificio de función `proceso` sin `puestos_proceso` ≥ 1 (edificios, regla 7).
3. **Conservación por masa** (pilar 3; F1). Un proceso **no crea masa ni la pierde sin destino**: la masa consumida en un ciclo (F2 de recursos) es exactamente la masa de sus salidas más la devuelta al mundo.
   - Las salidas se declaran por **fracción de masa**, no por cantidad: la cantidad de cada una sale de `fraccion × masa_consumida / masa_por_unidad`. Así cambiar la masa de un recurso en `data/` no rompe la conservación.
   - Lo que se pierde físicamente (agua que se evapora, CO₂ de un compost o de una hoguera) se declara como **devuelto al mundo** en una **forma de la lista cerrada** `atmosfera` (vapor de agua y gases). Es una **salida** de tipo «devuelta al mundo» de los recursos consumidos. [PREGUNTA: aplicada la recomendada — la forma `atmosfera` se añade a la lista cerrada de recursos; alternativa: los procesos conservan siempre toda la masa y la pérdida del compost se ignora (menos físico) o se declara como un recurso `agua`.]
   - Un proceso solo consume recursos **libres y reservados por él** (recursos, regla 8), nunca lo comprometido de un grupo.
4. **El ciclo** (F1, F3; la unidad de trabajo). Un colono con un puesto de proceso hace tandas de ciclos:
   1. **Reserva y recoge** las entradas de un almacenamiento con lo reservable (recursos, F3), el más cercano en línea recta al sitio y, en empate, el de menor identificador. Va a buscarlas él mismo: en el MVP no hay entrega a domicilio (transporte, regla 5), como la leña del calor.
   2. **Lleva** la carga al sitio. La cantidad de una tanda es la menor entre lo que aguanta (carga de transporte, F1 y F2, × k), lo reservable y lo que cabe en el ancla. El viaje cuenta como horas del puesto (como en recolección) y no se escala por k: el colono se ve andar a su ritmo.
   3. **Consume** las entradas de un ciclo: pasan de su mano a **en proceso** (F4 de recursos, propuesta 1) y empieza el ciclo.
   4. **Termina el ciclo** tras `horas_ref_ciclo / (ef × k)` horas en el sitio (`ef` de trabajo; k = `factor_calendario`): salen las salidas, nacen según la regla 5 y el consumo se cierra.
   5. Repite hasta agotar su carga o su jornada; vuelve a por más si hay entrada y su proceso sigue **operativo** (zonas, regla 7).
   - Cada ciclo es **una sola operación indivisible**: entradas y salidas cambian a la vez en la misma fase (recursos, regla 14), sin estados a medias. Lo que produce un colono lo ven los demás sistemas desde la fase 1 del paso siguiente.
   - **Tiempo observable** (`partida/tiempo`, regla 4, clase 5; opción C). La cantidad natural de un ciclo **no se multiplica por k** (un tronco no da k troncos de leña: sería masa de la nada). Escala la **cadencia**: cada ciclo dura 1/k del tiempo natural, así que el colono hace k ciclos por hora de referencia y se **ve** cada uno, a k veces la velocidad del andar. La carga por viaje escala por k (transporte). Cuando una salida en piezas × k no es entera, el **acumulador racional por acto** de recursos (regla 6) reparte las unidades; los continuos (m³, kg, l) no lo necesitan.
   - **Fin de jornada.** Al acabar la jornada del puesto, el ciclo en curso se termina si le quedan menos que el umbral de «10 minutos» de transporte (su regla 10, no se duplica); la entrada que lleva y no ha consumido se deja como **montón suelto** en la celda de acceso del ancla (recursos, regla 9). Nada desaparece.
5. **Subproductos: papel, destino y sitio.**
   - «Subproducto» es el **papel** de una salida en un proceso (recursos, regla 5), no una propiedad del recurso: el serrín es subproducto del troceado y materia prima del compost. Un recurso puede ser `principal` en un proceso y `subproducto` en otro.
   - **Todo ciclo deja todas sus salidas**, principales y subproductos, aunque no haya dónde guardarlas: lo que no cabe nace como **montón suelto** en la celda del ancla (recursos, regla 9). Un subproducto nunca se descarta ni se pierde por falta de «recipiente adecuado» (pilar 3, D33); pierde utilidad, no existencia.
   - **Dónde nace.** Cada salida nace con la regla 9 de recursos: en el almacenamiento **local** de la zona urbana del trabajador que produce, si tiene hueco; si no, o si no hay local que lo admita, como montón en la celda de acceso del ancla. La zona urbana del productor es la del edificio de proceso (zonas, regla 10). La elección entre locales la hace almacenamiento (su regla 4).
   - **Destino.** El destino de un subproducto no es un «sitio» fijo sino el **uso que otro proceso o sistema le dé**: la lista de consumidores aparece en la ficha de cada recurso (F5). Desde el almacén general, el flujo y el exceso de transporte lo llevan donde haya hueco y prioridad. El subproducto que **ningún sistema consuma** (p. ej. ceniza sin enmienda aprobada, serrín sin compostera) se acumula visible en pila o montón: es el estado de la colonia, no un fallo.
6. **Cuándo para un proceso.** Estado «Detenido por el productor» de zonas (regla 7):
   - **Sin entrada**: no hay entrada reservable de ese proceso en ningún almacenamiento.
   - **Sin hueco del principal**: el producto `principal` no tiene hueco en ningún local de la zona urbana (almacenamiento, regla 5). El proceso se pausa y el colono queda en **ocio** sin desasignarse (trabajo; zonas, regla 8). Es la única razón de parada por salida: **un subproducto sin hueco nunca detiene el proceso**, forma montón.
   - [PREGUNTA: aplicada la recomendada — para por falta de hueco solo del principal, nunca de un subproducto; alternativa: nunca para por salida y llena el mapa de montones, lo cual cumple «montones visibles» pero es microgestión inversa (hay que limpiar); o para siempre que algún subproducto no tenga hueco.]
7. **Prioridades de producción** (borrador §Prioridades de producción; pilar 2). Cada proceso lleva un nivel **baja, normal o alta** (los de trabajo) en cada zona urbana, **por defecto normal**; lo fija el jugador en el panel de la zona (zonas, regla 12). Es una condición, no una orden: el nivel decide tres cosas y nada más.
   1. **El nivel del puesto de proceso** que publica a trabajo: reparte el aforo y asigna a los colonos libres (zonas, regla 8; trabajo, regla de prioridad).
   2. **El orden de reserva** cuando dos procesos de la misma zona piden el mismo recurso libre en el mismo paso: primero el de nivel más alto; en empate, el de menor identificador de proceso, y después el de menor identificador de puesto (determinista, recursos, reglas 8 y 14). Nunca se toma lo ya reservado.
   3. **El nivel de sus consumos**: ninguno extra, porque no hay demanda de transporte de entradas (regla 4); el nivel solo afecta a quién llega antes a la reserva.
   - No hay «mínimo» ni «máximo de stock» por proceso en el MVP: el freno es el hueco del principal (regla 6) y los límites de los almacenamientos (almacenamiento, reglas 7 y 9). [PREGUNTA: aplicada la recomendada — sin límite de stock por proceso; alternativa: «límite de stock» por recurso y zona (borrador `zone-system.md` §Límites de stock), que duplica los límites de almacenamiento.]
8. **Procesos de maduración.** Una carga en maduración vive **en proceso**, visible en el ancla (una pila o montón propio del ancla; recursos, propuesta 1). El colono la carga (ciclo de trabajo) y la descarga (una demanda de recogida de transporte la lleva si nadie la usa, regla 5). Su duración es `dias_maduracion` en **días naturales**, aplicada como **tasa lenta** × k por día de juego (`partida/tiempo`, regla 4, clase 2): así a 1x se ve avanzar sin que los k de la actividad la acorten. Mientras madura no se reserva ni cuenta en las existencias, aunque se ve. Al acabar nacen sus salidas por la regla 5.
9. **Unidades enteras (piezas).** Si una salida se mide en piezas (ladrillos, fuera del MVP), la regla 3 calcula su cantidad fraccionaria y el **acumulador racional** de recursos (regla 6) entrega piezas enteras por ciclo, sin resto perdido: el resto se arrastra al siguiente ciclo del **mismo puesto de proceso** y se conserva en el guardado. Qué es un acumulador y de quién es su tipo lo decide el ADR (recursos, `partida/tiempo` F2).
10. **Quién trabaja en un proceso.** Un proceso necesita un **puesto de proceso** de su ancla (edificios, regla 8; zonas, regla 8). Los puestos se descuentan del aforo; sin edificio de trabajadores el proceso está *Sin aforo*. Los genéricos del dominio **no** hacen procesos (zonas, regla 8). La eficiencia `ef`, la habilidad y la práctica son de `colonos/trabajo`: este subsistema solo declara la **categoría de habilidad** y el **atributo principal** de cada proceso.
    - `trocear_madera`: categoría `artesania`, atributo principal Fuerza, Resistencia secundaria (como la tala). `compostar`: categoría `artesania`, Resistencia. [PREGUNTA: aplicada la recomendada — categoría `artesania` para todos los procesos del MVP (`colonos/atributos-y-habilidades` la añade «con sus sistemas», regla 3); alternativa: una categoría propia `carpinteria` para la madera y `agricultura` para el compost.]
11. **Efectos de los residuos acumulados (D33).** Este subsistema es el dueño de D33. En el MVP sus efectos son **solo físicos y visibles**:
    - ocupan sitio y se ven (recursos, regla 9: montones siempre visibles; sin umbral mínimo);
    - el residuo vegetal en un montón se pudre y vuelve al suelo (vegetación; recursos, regla 9); en un almacenamiento se acumula hasta que `compostar` lo consuma;
    - no hay higiene, plagas ni ánimo por residuos: no existen aún los sistemas que los reciben (necesidades, salud, fauna). Quedan como **ganchos** de datos (regla 12).
    - [PREGUNTA: aplicada la recomendada — sin efectos de higiene, plagas ni ánimo en el MVP; alternativa: ánimo negativo por residuo acumulado junto a viviendas (necesita una regla de distancia arbitraria y un indicador que `colonos/necesidades` no tiene).]
12. **Ganchos de datos para efectos futuros.** El esquema de un recurso o proceso admite un bloque opcional `efectos_acumulacion` (lista de (efecto, escala, radio)), sin lógica ni valores en el MVP. Los sistemas futuros (higiene, plagas) lo leen; mientras no existan, no hace nada. Se valida si aparece (el efecto debe existir en el catálogo).
13. **Frontera con `produccion/cocina` y `produccion/herramientas`** (sin especificar). Se fija aquí para que ellos la heredan:
    - **De este subsistema**: el esquema de proceso, el motor de ciclos (reglas 3 a 9), la conservación por masa, los subproductos y su destino, las prioridades, los procesos de materiales, combustibles y enmiendas (madera, leña, carbón, arcilla, piedra, metal, textil) y el catálogo único (el registro de todas las recetas).
    - **De `produccion/cocina`**: toda receta cuya salida `principal` tenga la etiqueta `alimento` (moler, cocinar, hornear, conservar, ahumar), su deterioro y su consumo por `colonos/nutricion`. Los **subproductos no comestibles** de sus recetas (salvado, huesos, orujo) siguen las reglas 5 y 6 de aquí: cocina los declara con este esquema.
    - **De `produccion/herramientas`**: qué es una herramienta, su desgaste y su efecto en `ef`. **Fabricar** una herramienta es un proceso de este esquema (receta, ancla, trabajo) que declara herramientas, no este subsistema.
    - **Molienda del grano**: fuera del MVP. Cuando exista, es una receta de cocina (su salida es `alimento`). [PREGUNTA: aplicada la recomendada — frontera por la etiqueta `alimento` de la salida principal; alternativa: la molienda y el prensado (harina, aceite) son de procesos por ser transformación de materia prima agrícola y solo cocinar y conservar son de cocina.]
14. **Alcance del MVP.** Solo `trocear_madera` y `compostar`, con el edificio `aserradero` (función `proceso`) y la subzona `compostera`. [PREGUNTA: aplicada la recomendada — `aserrar_tablas`, ladrillo y adobe quedan fuera porque ningún sistema aprobado consume tablas, ladrillo ni adobe (edificios usa madera, piedra y tierra: sin consumidor no hay cadena, y un proceso sin consumidor es una cadena sin salida); alternativa: incluir `aserrar_tablas` con `tablas` y que caminos y edificios las pidan al propagar.] Ver «Catálogo futuro».
15. **Lo que el jugador no puede hacer:** crear ni borrar recursos, ordenar un ciclo, escoger qué colono trabaja (salvo cupos y fijaciones opcionales de trabajo, reglas 31–33) ni cambiar las fracciones de una receta (son datos). Sí puede: delimitar una zona con su aserradero o compostera, cambiar la prioridad de un proceso, y subir o bajar las prioridades y límites de los almacenamientos.
16. **Determinismo.** No hay azar en los procesos del MVP: las cantidades salen de las fracciones y las masas de `data/`; el orden de reserva (regla 7) y la elección del almacenamiento (regla 4) son totales. Un mod de código que añada azar usa el RNG con semilla de la simulación.

<!-- continua -->
