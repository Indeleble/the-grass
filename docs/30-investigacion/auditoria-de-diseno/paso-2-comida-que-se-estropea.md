---
titulo: Paso 2, la comida se estropea (C1)
sistema: investigacion
estado: borrador
fecha: 2026-12-30
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
  - docs/30-investigacion/auditoria-de-diseno/paso-2-nopal.md
  - docs/30-investigacion/auditoria-de-diseno/paso-2-numeros-del-primer-ano.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/logistica/almacenamiento/especificacion.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
---
# La comida se estropea

Propuesta para la respuesta 7b: cada alimento se estropea a su ritmo y hay formas de conservarlo. **No cambia nada todavía.** Las especificaciones citadas están aprobadas; su cambio iría por `/propagate-design-change`. Vale para cuando entren plantas y colonos: el MVP actual es solo hierba.

## Cómo funciona
1. **Cada día se estropea una parte** de lo guardado. No hay fechas de caducidad ni lotes. El ritmo se da como **vida media**: los días naturales que tarda en estropearse la mitad.
2. **Depende del alimento y de dónde está.** En una despensa cubierta dura el triple que al aire libre.
3. **Nada desaparece.** Lo estropeado pasa a residuo vegetal con la misma masa, en el mismo sitio, y sirve para compost.
4. **La fruta se puede secar** en un secadero al aire libre, desde el primer día, sin leña ni técnica. Cuesta trabajo y se pierde una quinta parte del alimento.
5. **Los colonos comen antes lo que antes se estropea:** fruta fresca, fruta seca y grano, en ese orden.
6. **Se ve.** Fruta pocha en el montón y residuo junto a la pila. Ni aviso ni cuenta atrás.

**Las decisiones que abre:** cuánta fruta secar y cuánta comer fresca, cuándo gastar la primera madera en una despensa, y cuánto campo sembrar si lo que sobra se pierde.

## Los números
Propuesta para `data/`, sin crear nada. Las vidas medias van en días naturales; un día de juego son 6,0875 (`partida/tiempo`).

| Alimento | ID | Vida media al aire libre | En despensa | Se pierde en un año, al aire libre | En despensa |
|---|---|---|---|---|---|
| Grano (mijo, lenteja) | `food` (el actual) | 1.460 | 4.380 | 16 % | 6 % |
| Tuna fresca | `prickly_pear_fruit` | 10 | 30 | Todo (un tercio cada día de juego) | Todo (un 13 % cada día de juego) |
| Tuna seca | `dried_prickly_pear` | 365 | 1.095 | 50 % | 21 % |

Porcentajes: [cálculo], 1 − 0,5^(días / vida media).

| Dato propuesto | Valor | De dónde sale |
|---|---|---|
| `half_life_days` por alimento | Tabla de arriba | Tuna: unos 9 días a 19 °C ([estudio 1](https://dspace.umh.es/bitstream/11000/36259/1/agriculture-11-00062-v2.pdf), [estudio 2](https://www.ncbi.nlm.nih.gov/pmc/articles/PMC8774991/)). Grano en despensa: cerca del 5 % que se cita para graneros tradicionales ([FAO 1](https://www.fao.org/4/w1544e/W1544E05.htm), [FAO 2](https://www.fao.org/3/t0818e/T0818E08.htm)). Grano al aire libre y tuna seca: [supuesto] |
| `storage_life_factor` | Aire libre 1; despensa 3 | [supuesto]. En frío, la tuna dura 2-5 semanas a 5-8 °C ([USDA](https://webarchive.library.unt.edu/eot2008/20090305020046/http:/www.ba.ars.usda.gov/hb66/115prickly.pdf)) |
| `hunger_points_per_kg` | Grano 32, tuna fresca 32, tuna seca 128 | 32 es el valor aprobado (necesidades, Parámetros); 128 = 32 × 0,8 / 0,2 [cálculo] |
| Proceso `dry_prickly_pear` | 1 kg de tuna fresca → 0,2 kg de seca y 0,8 kg de agua al aire | [supuesto] |
| Trabajo de secar | 0,10 h de referencia por kg fresco | [supuesto] |
| Tiempo de secado | 6 días naturales, alrededor de un día de juego | [supuesto] |
| Edificio `pantry` (despensa) | 4 × 6 m; 1,36 m³ de madera y 114 h de referencia | [cálculo] con los coeficientes de `construccion/edificios` |

**Límite de las fuentes:** solo se han leído los resúmenes del buscador, no los estudios enteros. Sirven para el orden de magnitud.

**Por qué `food` se queda como grano:** un ID no se renombra ni se reutiliza (recursos, regla 1). Lo que ya existe es grano; se añaden dos alimentos y solo cambia su nombre visible.

## ¿Cumple lo que pide la hoja de ruta?
Pide que «guardar todo deje de ser siempre lo mejor». Sembrando ocho hectáreas y secando toda la fruta, al aire libre se pierden **2.249 kg el primer año y 2.968 el segundo**, un tercio y casi la mitad de lo que comen doce personas en un año. Hoy se perderían cero. **Se cumple sobre el papel** (`paso-2-numeros-del-primer-ano.md`).

## Texto a cambiar en cada especificación
«Antes» es cita literal.

### `produccion/recursos-y-materiales`
**Regla 2**
- Antes: «un deterioro con vida útil (en días de juego, regla 14) ≤ 0»
- Después: «un deterioro con vida media (en días naturales, regla 11) ≤ 0»

**Regla 11, primer punto**
- Antes: «El esquema admite una vida útil opcional, que depende de cómo se guarda el recurso (las condiciones las define `logistica/almacenamiento`). **La vida útil corre como tasa lenta**, en días naturales (por día de juego × `factor_calendario`), no en días de juego»
- Después: «El esquema admite una vida media opcional, en días naturales: el tiempo en que se estropea la mitad de lo guardado al aire libre. Cada día de juego se estropea la fracción 1 − 0,5^(`factor_calendario` / (vida media × factor de la condición de guarda)). El factor lo da `logistica/almacenamiento` (regla 11). No hay lotes ni fechas de caducidad»

**Regla 11, último punto**
- Antes: «En el MVP, ninguno de los recursos se deteriora (tampoco `comida` ni `ceniza`; el deterioro de la comida llega con `produccion/cocina` y los almacenes cubiertos).»
- Después: «Se deterioran los tres alimentos de la regla 12, y su destino es `residuos_vegetales`. Los demás recursos no se deterioran.»

**Regla 12, fila `comida`**
- Antes: «`agricultura/cultivos` (el grano de mijo y lenteja es `comida`, directo, sin molienda ni deterioro; la semilla también es `comida`) y `produccion/recoleccion`; existencias iniciales de `partida/inicio-y-fin`»
- Después: «`agricultura/cultivos` (el grano de mijo y lenteja es `comida`, directo, sin molienda; la semilla también es `comida`); existencias iniciales de `partida/inicio-y-fin`»
- Se añaden dos filas, ambas en kg (masa 1), etiqueta alimento y destino «Necesidad de comida; al estropearse, `residuos_vegetales`»: `prickly_pear_fruit` (origen: recolección y plantaciones de nopal) y `dried_prickly_pear` (origen: secar).

**Regla 12, nota**
- Antes: «La comida es genérica: cualquier recurso con la etiqueta `alimento` cubre el hambre; `colonos/nutricion` añadirá alimentos concretos sin tocar `comida`.»
- Después: «`comida` es el grano. Cualquier recurso con la etiqueta `alimento` cubre el hambre, con su valor por kilo; `colonos/nutricion` añadirá otros sin tocar estos.»

**Regla 14**
- Antes: «En el MVP no hay nada que avance por tick ni por día en este subsistema.» y «Cuando haya deterioro, avanzará por día de juego, y su vida útil se mide en días de juego (regla 11).»
- Después: «Lo único que avanza por día en este subsistema es el deterioro.» y «El deterioro avanza una vez por día de juego, con la vida media en días naturales (regla 11).»

En la tabla de estados se quita «fuera del MVP» de las filas de «Caduca (regla 11; fuera del MVP)».

### `logistica/almacenamiento`
**Regla 2**
- Antes: «Los almacenes cubiertos llegarán con `construccion/edificios` como otro tipo.»
- Después: «La **despensa** (`pantry`) es un edificio de `construccion/edificios`: admite los alimentos y `residuos_vegetales` (límite 0 por defecto: lo estropeado es exceso y transporte lo saca); condición de guarda «cubierto».»
- En la lista de `pila_exterior`, «y `comida`» pasa a «, `comida`, `prickly_pear_fruit` y `dried_prickly_pear`».

**Regla 11**
- Antes: «en el MVP solo existe «al aire libre». La vida útil de un recurso con deterioro podrá depender de la condición de guarda del sitio donde está: cómo, lo dirá la especificación que defina el primer recurso con deterioro, con esta lista. En el MVP ningún recurso se deteriora.»
- Después: «existen «al aire libre» (factor 1) y «cubierto» (factor 3). El factor multiplica la vida media de lo que se guarda (recursos, regla 11). Un montón suelto cuenta como «al aire libre».»

**Regla 16**
- Antes: «En el MVP nada avanza por tick ni por día en este subsistema (no hay deterioro).»
- Después: «Nada avanza por tick ni por día en este subsistema; el deterioro lo aplica recursos (regla 11).»

**Parámetros:** se añade el factor de cada condición y el volumen apilado de los dos alimentos: 0,0025 m³/kg, como `comida` [supuesto].

### `colonos/necesidades`
**Regla 14**
- Antes: «en el MVP solo existe `comida` (regla 27). La fuente es un almacenamiento con existencias libres de comida.»
- Después: «son `comida` (grano), `prickly_pear_fruit` y `dried_prickly_pear` (regla 27). La fuente es un almacenamiento con existencias libres de alimento; en él, el colono toma antes el de vida media más corta.»

**Regla 26**
- Antes: «Ninguno se deteriora en el MVP (recursos, regla 11); el deterioro de la comida llega con `produccion/cocina` y los almacenes cubiertos. **Cuando llegue, la caducidad es una tasa lenta** (por día natural × `factor_calendario`, no por día de juego)»
- Después: «La `ceniza` no se deteriora; la `comida`, sí (recursos, regla 11). **Se estropea como tasa lenta** (por día natural × `factor_calendario`, no por día de juego)»
- En la fila `comida`, el origen «Cultivos y recolección (sin especificar)» pasa a «Cultivos».

**Regla 27**
- Antes: «**Comida genérica.** El MVP no distingue entre alimentos: `comida` cubre el hambre por kilo (F2). Un alimento nuevo, de nutrición o de un mod, con la etiqueta `alimento` también la cubre (con un valor por kilo propio cuando exista nutrición).»
- Después: «**Valor por kilo.** Cada alimento declara cuántos puntos de hambre cubre un kilo (F2): grano 32, tuna fresca 32, tuna seca 128. Un alimento de nutrición o de un mod declara el suyo.»

**F2 y Parámetros:** `comida_pts_por_kg` pasa de valor único a dato de cada alimento, y `kg_max_comida` se expresa en kg equivalentes de grano.

### `construccion/edificios`, regla 2
- Antes: «Los almacenes cubiertos (almacenamiento) y los demás edificios de proceso (horno, taller) son tipos futuros, no del MVP»
- Después: «La `pantry` (despensa) es el único almacén cubierto; los demás almacenes y edificios de proceso (horno, taller) son tipos futuros»

### `produccion/zonas`, tipos de subzona
- Antes: «Mesa de corte y secadero quedan para el catálogo futuro.»
- Después: «El secadero (`drying_yard`) es una subzona de proceso al aire libre, de `produccion/cocina`. La mesa de corte queda para el catálogo futuro.»

### `produccion/recoleccion`
**Regla 2, fila `recoger_frutos`:** la salida «`comida` (kg)» pasa a «`prickly_pear_fruit` (kg)». En la regla 9, el hueco se comprueba para ese recurso.

**Regla 12**
- Antes: «La fruta no se guarda en un almacén que la deteriore en el MVP (recursos, regla 11: ningún recurso se deteriora).»
- Después: «La fruta fresca se estropea en pocos días (recursos, regla 11): para que pase el invierno hay que secarla.»

### `agricultura/cultivos`
**Decisión 15**
- Antes: «Aplicada: directo, sin molienda ni deterioro (recursos, regla 11).»
- Después: «Aplicada: directo, sin molienda; se estropea despacio (recursos, regla 11).»

La regla 6 («Semilla = comida») no cambia: `comida` es el grano, así que la fruta no sirve de semilla. La regla 11 pasa a dar `prickly_pear_fruit`.

### `ecologia/vegetacion`, regla 28
- Antes: «en kg de `comida`»
- Después: «en kg de `prickly_pear_fruit`»

### `partida/inicio-y-fin`, regla 7
- Antes: «Dura hasta el final del día 30; el primer día de hambre es el 31»
- Después: «Es grano. Dura casi 30 días, algo menos por lo que se estropea y por la semilla que se siembre»

### Lo que falta por escribir
Secar es conservar, y conservar es de `produccion/cocina` (procesos, regla 13), que no tiene especificación. Hace falta una mínima, solo con el secadero. En la regla 14 de `produccion/procesos-y-subproductos` se citaría como proceso de cocina.

## Para después
Ahumar, bodegas excavadas, y graneros elevados contra animales cuando haya fauna. La sal está descartada (respuesta 15a).

## Preguntas abiertas
Por orden de importancia.
1. `[PREGUNTA]` ¿La comida se estropea un poco cada día, sin fechas? **Recomendada: sí.** Es fácil de entender y no obliga a vigilar lotes. La alternativa, una fecha por lote, es más realista pero llena la despensa de cuentas.
2. `[PREGUNTA]` ¿Se puede secar fruta desde el primer día, sin aprender una técnica? **Recomendada: sí.** Sin secar, quien viva solo de la fruta pasa hambre el día 44.
3. `[PREGUNTA]` ¿Una despensa en sitio fresco conserva mejor? **Recomendada: más adelante,** cuando la sombra y el agua cambien de verdad el calor de cada sitio. Primero, solo «al aire libre» o «cubierto».
