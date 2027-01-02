---
titulo: Campo de nopales — pencas, fruta y cuánto dejar crecer
sistema: transversal
estado: borrador
fecha: 2027-01-02
relacionados:
  - docs/30-investigacion/cal-con-nopal.md
  - docs/10-sistemas/agricultura/cultivos/especificacion.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/produccion/recoleccion/especificacion.md
---
# Campo de nopales

Primera propuesta, para pensarla con el usuario. Para después del MVP. **No decide ni cambia nada.** Números entre corchetes: fuentes del final. **[E]**: visto solo en un resumen o en el buscador. **[C]**: cálculo propio. **[S]**: suposición mía.

## En corto
1. **Una sola decisión por campo: cuánta planta se deja en pie.** Lo que sobra se corta y son pencas. La fruta se recoge o no, aparte.
2. **La fruta sale de las pencas que ya tienen un año.** Por eso cortar hoy se paga el verano siguiente, sin ninguna penalización inventada.
3. **Cortar mucho da muchas pencas de golpe, pero no más cada año:** la planta que se queda sin pencas rebrota despacio.
4. **Conviene un sistema general de cosecha por partes,** pequeño y en datos, estrenado solo con el nopal.

## Qué está ya decidido
- El campo de nopales existe: una zona `cultivo` con rotación `[nopal]`, plantas cada 5 m, que los agricultores plantan y cosechan solos (cultivos, regla 11).
- Cada adulto da 6 kg de fruta al año, según su tamaño y vigor; por debajo de medio tamaño, nada (vegetación, regla 28). La que nadie coge cae y extiende el nopal (regla 16).
- El nopal puede rebrotar y la tala repetida agota la planta (vegetación, regla 14), pero hoy no se tala: solo se podrá arrancar.
- **No existen** ni la penca como recurso ni el corte parcial, y plantar no gasta nada (cultivos, regla 6).
- El jugador configura zonas; no manda sobre plantas ni colonos sueltos. No hay avisos de lo que podría pasar.

## Qué pasa en la realidad
| Tema | Dato |
|---|---|
| Dónde sale la fruta | Casi toda en pencas de un año; en plantas productivas dan fruta 8 o 9 de cada 10. Las de dos años aportan poco [1] |
| Cuándo se corta | Tras la cosecha de fruta, al acabar la temporada [2]. Podar en verano provoca años buenos y malos alternos [3][E] |
| Cuánto se corta | Se dejan como mucho dos pencas hijas por cada madre. Tras un corte fuerte, la fruta puede tardar dos años en volver [1] |
| Cortar demasiado | En un ensayo de forraje con riego, dejar solo la penca madre dio 21 t de materia seca por hectárea; dejar también las primeras hijas, 38 [4][E] |
| Propagar | Pencas de uno o dos años, medio enterradas, tras las heladas [1]. Antes se secan: 24 horas [1], 8-10 días [5] o dos semanas [2] |

## Cómo lo configura el jugador
| Opción | Cómo es | A favor | En contra |
|---|---|---|---|
| **A. Cuánto se deja en pie (recomendada)** | Una barra con tres marcas: *dejar crecer*, *equilibrio* y *cortar mucho*. Al lado, «recoger fruta»: sí o no | Una decisión que se entiende y se ve en el campo | No pide una cantidad exacta |
| B. Cantidades | «Quiero 300 kg de pencas y toda la fruta» | Directo si hay una obra en marcha | Pedir de más agota el campo sin que se vea por qué |
| C. Por turnos | Cada año se corta una parte del campo y el resto descansa | Muy real y bonito de ver | Más difícil de explicar |

- **El tope lo pone el almacén:** con A, al llegar al límite de pencas guardadas se deja de cortar. Cubre casi todo lo bueno de B.
- **Dos usos, dos campos:** uno para fruta y otro para pencas, sin configurar planta por planta. Así también se puede imitar C.
- **El panel enseña lo que hay** (plantas, tamaño, fruta madura) y un dibujo de cómo quedará la planta cortada. No promete kilos futuros.

## Reglas de crecimiento [S]
1. Las pencas se cortan **después de recoger la fruta**, por las puntas y solo hasta la marca elegida. La planta queda más pequeña: da menos sombra y menos fruta, y gasta menos agua.
2. **Lo que rebrota tras un corte no da fruta hasta haber pasado un año.** Solo vale para el rebrote: el calendario ya aprobado de los nopales recién plantados no cambia.
3. **Cuanto menos se deja, más despacio rebrota.** Cortar casi todo cada año baja el vigor y puede matar la planta, como ya pasa con la tala. Con sequía o suelo pobre también rebrota menos.

**Por qué hacen falta la 2 y la 3:** con las fórmulas de hoy, un nopal cortado a dos tercios crecería tanto en un año que daría 5,8 de sus 6 kg [C]. Cortar saldría casi gratis.

**Ejemplo por planta adulta** (unos 18 kg de pencas [S]; buen suelo, cortando cada año):

| Marca | Queda en pie | Primer corte | Cada año después | Fruta al año |
|---|---|---|---|---|
| Dejar crecer | Todo | 0 kg | 0 kg | 6 kg |
| Equilibrio | Dos tercios | 6 kg [C] | unos 5 kg [C] | unos 4 kg [C] |
| Cortar mucho | Un tercio | 12 kg [C] | unos 3 kg [S] | 0 kg [C] |

Es un punto de partida: en la realidad la fruta puede bajar más, porque las puntas son justo las pencas que fructifican. **Ojo con la abundancia:** revocar una casa pide unos 175 kg (`cal-con-nopal.md`), el primer corte de 30 plantas, y un campo para 12 personas tiene 1.590. Sin más usos sobrarán pencas.

## Para qué sirven las pencas, y propagación [S]
- **Usos:** plantar más nopales; baba para la cal; forraje, cuando haya ganado; verdura si son tiernas; cubrir el suelo o hacer compost. **La mejor despensa es la propia planta:** una reserva viva para un año seco.
- **Una planta nueva gasta una penca** de cerca de 1 kg. Plantar 1.590 pide unos 1.600 kg: 1,3 kg por cada uno de los 1.200 nopales silvestres del principio [C]. Se puede, pero se nota.
- **Se corta en primavera, justo para plantar,** aunque el corte grande sea tras el verano. El secado puede ser una espera corta que se ve, con las pencas a la sombra.
- **El primer campo sale de los nopales silvestres,** así que hay que poder cortar también en ellos.

## Qué se ve
- **El campo cuenta su manejo:** plantas altas y cargadas de fruta, o bajas y recortadas. Se ven agricultores con cestas, montones de pencas y filas recién plantadas.
- **Corte reciente:** cicatriz clara en el borde. **Rebrote:** pencas pequeñas de verde claro. **Agotada:** pocas pencas, finas y apagadas.
- El nopal se genera por procedimiento, así que cada corte podría quitar pencas de verdad. Falta medir cuánto cuesta dibujarlo con miles de plantas.

## ¿Un sistema general de cosecha por partes?
**Sí, pero pequeño.** Cada especie diría en `data/` qué partes da, en qué época, cuánto hay que dejar y qué pierde la planta. Encajarían las varas de sauce, el junco, los frutales y la poda que la visión pide dejar en el suelo. Talar sería el caso extremo: cortarlo todo. **El riesgo** es diseñar menús para plantas que aún no existen: propongo añadir cada planta solo cuando tenga un uso. **Habría que cambiar, con permiso del usuario** (documentos aprobados): cultivos (reglas 6 y 11), vegetación (reglas 5, 14 y 28), recolección (regla 5) y recursos (la penca).

## Preguntas abiertas
1. `[PREGUNTA]` ¿Cómo se configura el campo? **A (recomendada):** cuánto se deja en pie, más fruta sí o no. B: cantidades. C: por turnos.
2. `[PREGUNTA]` ¿Cuándo se paga haber cortado? **A (recomendada):** el verano siguiente, porque lo rebrotado tarda un año en dar fruta. B: solo mientras la planta es pequeña; más simple, pero casi gratis.
3. `[PREGUNTA]` ¿Plantar un nopal gasta una penca? **A (recomendada):** sí. B: no, como hoy.
4. `[PREGUNTA]` ¿Se cortan pencas también de los nopales silvestres? **A (recomendada):** sí, con la misma barra en su zona de recolección. B: solo en campos; el primero se planta gratis.
5. `[PREGUNTA]` ¿Vale para otras plantas? **A (recomendada):** regla general, estrenada solo con el nopal. B: solo nopal. C: varias plantas desde el principio.

**Sin confirmar:** cuánta fruta se pierde según lo cortado, cuántos kilos de pencas tiene un adulto en secano, cuántas horas cuesta cortar y cuánto dura una penca cortada. Se ajustaría jugando.

## Fuentes (consultadas el 2027-01-02)
[1] Ochoa y Liguori, *Good Agricultural Practices in Cactus Pear Crop*, 2016: https://mel.cgiar.org/reporting/downloadmelspace/hash/37ed8f6e1e78952663861d5589aff16c/v/924078674d78d9b95c81adc5ada162a2 · [2] FAO, *Cactus (Opuntia spp.) as forage*, México: https://www.fao.org/4/Y2808E/y2808e0g.htm · [3] Inglese y otros, *Acta Horticulturae* 581: https://ishs.org/ishs-article/581_19/ · [4] *Opuntia stricta*, intensidades de corte: https://agris.fao.org/search/ar/records/6474784bbf943c8c79848e79 · [5] SIAP, México, ficha de la tuna: https://www.gob.mx/cms/uploads/attachment/file/874038/Tuna_monografia_2023.pdf

## Qué pasa en la realidad: el corte y la fruta
Amplía la tabla del principio para responder a la pregunta 2. **[E]**: visto solo en un resumen o citado por otro trabajo. **[C]**: deducción mía.

- **Cuándo se nota: en la cosecha siguiente.** El 90 % de la fruta sale de pencas de un año, casi todas en las puntas [6]. Si se cortan en otoño, falta su fruta el verano siguiente [C].
- **Cuánto tarda una penca nueva: un año.** Brota en primavera, florece la primavera siguiente y da fruta ese verano [1][6]. Un nopal recién plantado empieza a los 2-3 años y llega al máximo a los 6-8 [6].

| Corte | Qué pasa con la fruta |
|---|---|
| Ligero, cada año (pencas sombreadas, enfermas o de más) | No baja la cosecha [7]; quitar sombra hasta la mejora [6] |
| Normal: entre el 20 y el 50 % de las pencas de las puntas | Es lo que se recomienda en huertos de fruta; mantiene la planta productiva [6] |
| Excesivo | Menos fruta, y al año siguiente la planta se dedica a echar pencas [6] |
| Casi todo: dejarla a medio metro del suelo | Vuelve a dar fruta a los 2-3 años, gracias a sus raíces ya grandes [6]; otra guía de la FAO dice «al menos un año» [7] |

- **No hay una tabla exacta de «corto tanto, pierdo tanto».** Lo más parecido: recortar un 25, 50 o 75 % de cada penca de un año bajó la fruta un 32, 67 y 93 % [8][E]. Es recortar pencas, no quitarlas enteras.
- **La época importa.** Lo mejor es tras recoger la fruta y, como tarde, dos meses antes de que broten las flores [6]. Quitar en primavera todas las pencas nuevas ayuda a la fruta de ese año, pero deja pocas para el siguiente: años buenos y malos alternos [3][E][6]. Quitar en primavera pencas nuevas y flores retrasó la cosecha 45 días y la bajó un 65 % ese mismo año (un solo ensayo, con riego) [9].
- **Fruta y pencas a la vez: sí, es lo habitual.** La poda de los huertos de fruta da muchas pencas para el ganado [6], unas 10 t de materia seca por hectárea al año [6]. Pero compiten: pencas nuevas y frutos se reparten las reservas [6]. Para sacar muchas pencas tiernas hay campos aparte, muy densos y cortados sin parar [6]. No encontré ningún ensayo que mida cuánta fruta cuesta cada kilo de pencas.

**¿Se mantiene la recomendada de la pregunta 2? Sí, la A:** el corte se paga el verano siguiente porque lo rebrotado tarda un año en dar fruta. Dos matices para cuando se fijen los números: un corte ligero debería salir casi gratis, y uno casi total debería costar 2 o 3 veranos, no uno.

**Fuentes:** [6] FAO e ICARDA, *Crop ecology, cultivation and uses of cactus pear*, 2017: https://mel.cgiar.org/reporting/downloadmelspace/hash/BG2lt4H1/v/f88f611ec8803b2a706a226a15f1f6d4 · [7] FAO, manual del nopal para Eritrea: https://www.fao.org/4/y5182e/y5182e0b.htm · [8] Martínez y otros, 2001, citado en *Rev. Mex. Cienc. Agríc.* 11(3), 2020: https://dialnet.unirioja.es/descarga/articulo/7407108.pdf · [9] Zegbe y Mena (INIFAP), *Rev. Chapingo* 14(1), 2008: https://www.scielo.org.mx/pdf/rcsh/v14n1/v14n1a12.pdf

## Decisiones del usuario (2027-01-02)
- Plantar un nopal gasta una penca (pregunta 3: A).
- La cosecha por partes es una regla general, estrenada con el nopal (pregunta 5: A).
- Pregunta 2: antes hay que investigar cómo ocurre en el mundo real.
- Pregunta 1: el usuario pregunta si puede esperar al diseño de agricultura. Sí: queda aparcada hasta entonces.
- Pregunta 2 (2027-01-02): como en la realidad. Un corte ligero no quita fruta, uno fuerte se nota el verano siguiente y dejar la planta casi pelada cuesta 2 o 3 veranos.
