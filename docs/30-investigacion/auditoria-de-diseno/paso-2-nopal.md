---
titulo: Paso 2, el nopal de dos caras (C2)
sistema: investigacion
estado: borrador
fecha: 2026-12-30
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
  - docs/30-investigacion/auditoria-de-diseno/paso-2-comida-que-se-estropea.md
  - docs/30-investigacion/auditoria-de-diseno/paso-2-numeros-del-primer-ano.md
  - docs/30-investigacion/auditoria-de-diseno/base-cientifica-de-la-ecologia.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/produccion/recoleccion/especificacion.md
  - docs/10-sistemas/agricultura/cultivos/especificacion.md
---
# El nopal de dos caras

Propuesta para la respuesta 8b: el nopal salva el primer año, se extiende solo por lo seco, y un nopalar grande y único atrae su plaga. **No cambia nada todavía.** Las especificaciones citadas están aprobadas; su cambio iría por `/propagate-design-change`. Vale para cuando entren plantas y colonos.

## Las dos caras

| La buena | La mala |
|---|---|
| Da fruta el primer verano, sin sembrar nada | La fruta dura días: hay que secarla y se pierde una quinta parte |
| Vive donde no vive casi nada y no gasta semilla | Plantado, tarda tres veranos en rendir de lleno |
| Vuelve a brotar | La fruta sin coger la llevan los animales: aparecen matas donde no las quieres |
| Un seto o un rodal mezclado es estable | Un nopalar grande y único puede enfermar entero |

## Primero, los números
Hoy el nopal domina: 7.613 m² y 275 horas al año frente a 73.050 m² y 780 horas de mijo (cultivos, F10, riesgo D-A1). Dos cambios lo corrigen:
1. **Más separación al plantar: de 2,5 a 5 m.** A 2,5 m, las copas de 3 m ya se pisan. En plantaciones reales se citan marcos de 4 × 6 y 5 × 7 m ([fuente](https://mel.cgiar.org/reporting/downloadmelspace/hash/37ed8f6e1e78952663861d5589aff16c/v/924078674d78d9b95c81adc5ada162a2); leído solo el resumen).
2. **La fruta se estropea y se seca** (`paso-2-comida-que-se-estropea.md`).

La fruta por planta no cambia: 6 kg.

**Alimentar a 12 personas todo el año con un solo alimento** ([cálculo], D = 200 m, sin heladas):

| | Terreno al aire libre | Trabajo | Terreno con despensa | Trabajo |
|---|---|---|---|---|
| Nopal | 50.000 m² (2.000 plantas) | 601 h | 39.750 m² (1.590 plantas) | 472 h |
| Mijo | 80.500 m² | 865 h | 75.500 m² | 811 h |
| Nopal respecto al mijo | 62 % | 70 % | 53 % | 58 % |

**¿Cumple lo pedido?** La hoja de ruta pide que ningún alimento cubra el año con menos de la mitad de terreno y trabajo que los demás. **Frente al mijo, sí, aunque con despensa el terreno queda muy justo. Frente a la lenteja sola, no:** necesitaría 134.170 m² [cálculo]. Se acepta porque la lenteja está pensada para recuperar el suelo, no para sostener al pueblo (cultivos, F8).

**Nopalera de arranque: de 974 a 1.200 plantas.** Con pérdidas, 974 dejan sin comida a quien vive solo de la fruta el día 71, cinco días antes de la fruta siguiente. Con 1.200 y una despensa pronto, llega (`paso-2-numeros-del-primer-ano.md`). Cabe bajo el tope de 1.500.

## Se extiende solo
Hoy cada nopal deja nuevas matas a 3 m como mucho: en veinte años avanza unos 15 m. Se añade un segundo camino: **los animales se llevan la fruta que nadie ha cogido.**

- Una semilla lejana por cada 6 kg sin coger, hasta a 60 m.
- Agarra una de cada diez en un buen sitio, menos cuanto peor es.
- Una nopalera de 1.200 plantas sin cosechar daría unas 80 matas nuevas al año. Cosechada del todo, ninguna por esta vía. [cálculo]
- En veinte años, sin tocarlo, puede llegar a unos 300 m. [cálculo]

El jugador lo frena cosechando, dando sombra o cubriendo el suelo con otras plantas. No hace falta una regla especial: un nopal no nace en una celda ocupada. Hasta que haya fauna, «los animales» son solo esta regla.

**Hace falta poder arrancarlo.** Hoy ninguna orden del jugador quita un nopal: la tala lo excluye. Se propone una zona de **desbroce** (`clearing`), con el retiro de plantas que ya existe en vegetación: 1 hora por planta, con raíz, y deja residuo para compost.

## Su plaga
La cochinilla del nopal (*Dactylopius opuntiae*) es una plaga real y activa en España (`base-cientifica-de-la-ecologia.md` §5.3, [C13]).

- **Cuándo puede aparecer:** cuando alrededor de un nopal, a 20 m, hay al menos 30 nopales adultos y son 8 de cada 10 plantas leñosas.
- **Con qué frecuencia:** alrededor de una vez cada diez años en un nopalar así, con el azar de la semilla de la partida.
- **Qué hace:** quita vigor, y con él fruta. Mata una planta en unos tres años y pasa a los nopales a 10 m o menos.
- **Cómo se ve:** motas blancas en las palas. No hay aviso ni pronóstico.
- **Cómo se frena:** dejando huecos, mezclando especies o arrancando las enfermas.

**El principiante está protegido sin trampas:** la nopalera de arranque es tan clara que tiene unas 7 plantas en ese círculo, no 30. Una plantación a 5 m tiene unas 50. [cálculo] El riesgo lo crea quien planta un gran nopalar único.

Los «30» y «8 de cada 10» son condiciones internas del mundo: no se enseñan ni disparan un aviso.

## Valores para `data/`
Propuesta, sin crear nada.

| Dato | Hoy | Propuesta | Fuente |
|---|---|---|---|
| `separacion_m` del nopal (cultivos) | 2,5 | 5 | Marcos reales, enlace de arriba |
| `nopalera_plantas_min` (generación) | 974 | 1.200 | [cálculo] |
| `fruit_kg_per_far_seed` | — | 6 | [supuesto] |
| `far_dispersal_radius_m` | — | 60 | [supuesto] |
| `far_establishment_probability` | — | 0,1 × viabilidad | [supuesto] |
| `pest_radius_m` / `pest_min_hosts` / `pest_host_share` | — | 20 / 30 / 0,8 | [supuesto] |
| `pest_annual_probability` | — | 0,1 por nopalar | [supuesto] |
| `pest_years_to_kill` / `pest_spread_m` | — | 3 / 10 | [supuesto] |
| `clearing_hours_per_plant` | — | 1 | [supuesto] |

## Texto a cambiar en cada especificación
«Antes» es cita literal.

### `ecologia/vegetacion`
**Regla 5**
- Antes: «el pastoreo y el ramoneo, las plagas, la polinización»
- Después: «el pastoreo y el ramoneo, las plagas (salvo la del nopal, regla 30), la polinización»

**Regla 16, se añade un punto**
- «**Dispersión por la fruta.** Al cerrar la ventana de fruta, cada `fruit_kg_per_far_seed` kg que nadie ha cosechado en una planta lanza un propágulo a un punto sorteado hasta `far_dispersal_radius_m`. Germina con las mismas condiciones que los demás, con `far_establishment_probability` × v. Lo que no llega a un propágulo entero se decide por sorteo.»

**Regla 28**
- Antes: «Lo no cosechado al acabar la ventana se pierde (no se acumula entre temporadas).»
- Después: «Lo no cosechado al acabar la ventana cae al suelo como materia orgánica y dispersa la especie (regla 16); no se acumula entre temporadas.»

Así coincide con recolección, que ya dice que la fruta caída vuelve al suelo.

**Regla nueva (30 si sigue libre)**
- «**Plaga del nopal.** Una vez al año, si a `pest_radius_m` de un nopal adulto hay al menos `pest_min_hosts` nopales adultos y son al menos `pest_host_share` de las leñosas, su nopalar puede infestarse con `pest_annual_probability` (sorteo por clave). Un nopal infestado pierde vigor hasta morir en `pest_years_to_kill` años y la pasa a los que están a `pest_spread_m` o menos. Retirar la planta la elimina. El estado va al guardado.»

**F12 y tabla de especies:** la fila `nopal` conserva «verano, 3, 3, 0,2, 1,5» y añade los datos nuevos.

### `produccion/recoleccion`
**Regla 2:** se añade el tipo `clear_plants` (desbroce): objetivo, plantas de las especies que marque la zona; comando `retirar`; salida, el residuo vegetal de la planta. Donde dice «Hay **dos tipos de explotación**: `tala`» y «`recoleccion`», pasan a ser tres.

**Regla 4**
- Antes: «Las xerófilas (`retama`, `romero`, `tomillo`), el `nopal`, el `junco` y la herbácea **no se talan** en el MVP»
- Después: la misma frase, seguida de «; el `nopal` se puede arrancar con una zona de desbroce»

**Regla 5**
- Antes: «**Cosechar no daña la planta** y no cambia su vigor, su tamaño ni su dispersión»
- Después: «**Cosechar no daña la planta** y no cambia su vigor ni su tamaño, pero la fruta cosechada ya no dispersa semillas (vegetación, regla 16)»

**Decisión 9**
- Antes: «**Decidido por el usuario (2026-11-27): (a).**», es decir, «no: la fruta se repone cada ventana y la dispersión no cambia»
- Después: opción (b), que ya estaba escrita: «cada kilo cosechado reduce los propágulos de la temporada». **Es cambiar una decisión tuya:** pregunta 2.

**Regla 12, F4 y propuestas a generación:** «974» pasa a «1.200» y se rehacen las cuentas de cobertura con pérdidas.

### `agricultura/cultivos`
**Parámetros**
- Antes: «`separacion_m` = 2,5 (≥ 1,5; 1–10)»
- Después: «`separacion_m` = 5 (≥ 1,5; 1–10)»

**Regla 18 y F10**
- Antes: «Una plantación de **1.218 nopales** (7.613 m²)» y «en una malla de 2,5 m: **7.613 m²**»
- Después: «Una plantación de **1.590 nopales** (39.750 m², con despensa)» y «en una malla de 5 m: **39.750 m²**, contando lo que se estropea y se pierde al secar»
- En F10, «Riesgo (D-A1, aceptado, 2026-11-30)» pasa a «D-A1, corregido».

**Decisión 8**
- Antes: «Aplicada: fuera del MVP (dependen de fauna y biodiversidad).»
- Después: «Aplicada: fuera del MVP, salvo la plaga del nopal (vegetación, regla 30).»

### `mundo/generacion-del-mapa`
**Regla 8**
- Antes: «974 nopales = 160 × k»
- Después: «1.200 nopales»

**V23**
- Antes: «974 × 6 = 5.844 ≥ 828 × 6,0875 = 5.040»
- Después: «1.200 × 6 = 7.200 ≥ 828 × 6,0875 = 5.040», con `H_puente` revisado en recolección para contar las pérdidas

**Parámetros:** en la fila `nopalera_plantas_min`, «974» pasa a «1.200»; el rango no cambia. La colocación se midió con 974 en 100 semillas: hay que repetirla con 1.200.

### `partida/inicio-y-fin`, referencias
- Antes: «`nopalera_plantas_min` (974 nopales;»
- Después: «`nopalera_plantas_min` (1.200 nopales;»

### `produccion/zonas`, regla 14
Se añade el tipo de explotación `clearing` (desbroce) a los que declara recolección.

## Lo que se ha descartado
Dar a la tuna su valor real como alimento, muy inferior al del grano. Obligaría a empezar con una nopalera enorme, que parecería una plantación.

## Preguntas abiertas
Por orden de importancia.
1. `[PREGUNTA]` ¿Empezamos con 1.200 nopales en vez de 974? **Recomendada: sí,** para que vivir de la fruta sea posible. La alternativa es dejar 974 y que todo principiante tenga que sembrar un campo el primer año.
2. `[PREGUNTA]` ¿La fruta que nadie coge extiende el nopal? **Recomendada: sí,** aunque cambia tu decisión del 2026-11-27 (cosechar no afectaba a la dispersión). Da un motivo para cosechar o arrancar. La alternativa es que se extienda igual, se coseche o no.
3. `[PREGUNTA]` ¿Añadimos la zona de desbroce para arrancar plantas? **Recomendada: sí.** Sin ella, el jugador no puede responder ni a la expansión ni a la plaga.
4. `[PREGUNTA]` ¿Vale la plaga así: solo en nopalares grandes y únicos, más o menos una vez cada diez años? **Recomendada: sí,** y ajustar los números al probarla.
5. `[PREGUNTA]` ¿Separación de 5 m al plantar? **Recomendada: sí.** Es lo que más corrige la ventaja del nopal.
