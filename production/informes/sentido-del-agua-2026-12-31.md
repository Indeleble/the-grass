# El sentido del agua en las acequias (2026-12-31)

Sesión r1237. Decisión del usuario: «la dirección del agua la da el propio agua, irá donde haya hueco». Leído en el código y los documentos; **no se ha compilado ni ejecutado nada**. **[C]** = deducción propia, sin medir.

## Resumen llano
1. **El agua ya funciona como quieres.** El cálculo no sabe hacia dónde se dibujó la acequia: va del nivel alto al bajo y puede cambiar de sentido.
2. **Quien impone un sentido es la herramienta.** El fondo empieza en el primer punto y solo puede bajar. La misma línea dibujada al revés puede dar otra acequia.
3. **Dos balsas unidas se igualarían** hasta la altura del fondo [C]. No hay ninguna prueba con dos balsas: propongo una.
4. **El arreglo es pequeño:** ordenar el trazo por el terreno antes de mandarlo. No cambian el agua ni el guardado.
5. **Ojo, hay una consecuencia.** Hoy, si dibujas del río a un campo algo más alto, el fondo sale plano desde el río y el agua llega. Si manda siempre el lado alto, el fondo sube con el terreno y **el campo se queda seco**. Lo mismo entre dos balsas con orillas a distinta altura: el agua solo iría en un sentido. Por eso propongo un botón «a nivel» (pregunta 1).

## Qué hace hoy el código
| Pieza | ¿Impone sentido? | Dónde |
|---|---|---|
| Cálculo del agua | **No.** Cuenta la diferencia de nivel entre las dos celdas; el tope de agua es el de la celda que da, sea cual sea | `ChannelFlux.cs:40-53`; en la gráfica, `water_step.glsl:314-338` |
| Fondo por encima de una celda | **No.** El agua cae libre hacia cualquiera de los dos lados | `ChannelFlux.cs:74` |
| Forma del fondo (F1) | **Sí.** Recorre las caras desde la primera y nunca sube | `DitchBed.cs:85` |
| Toma | **Sí.** Es el fondo de la primera cara; la orden no admite otra | `DitchBed.cs:123`, `BuildDitchHandler.cs:182`, `DitchPlanEvaluator.cs:177` |
| Toma al cruzar una zanja | **Sí.** Solo vale para la primera acequia dibujada | `DitchPlanEvaluator.cs:143` |
| Bocas | **No.** Puede haber en las dos puntas. La marca se llama `IsIntake`, pero solo dice qué celda es la de tierra | `BuildDitchHandler.cs:361`, `FaceChannels.cs:100` |
| Compuerta | **No.** Hoy solo hay «cerrada no pasa»; la posición media no está programada | `ChannelFlux.cs:24` |
| Desagüe de los extremos | **No.** Vale para las dos puntas, y si el agua de fuera está más alta, entra | `DitchOpenEnds.cs:23`, `:72`; test `WaterOutsideAboveTheBed_BacksUpIntoTheDitch` |
| Retomar un trazo del plano por el principio | **Sí.** Se invierte, y con él el fondo | `ToolPlan.cs:168`; pregunta abierta de la 015 |
| Cambio de ancho u hondo a medias | **Sí.** La toma de la nueva se pone en el punto del corte | `PlanHistory.cs`, `Do`; 015e |

## ¿Se igualarían dos balsas unidas?
**Sí, por lo que dice el código [C]**, con el fondo plano y las dos superficies por encima de él. Ejemplo: terreno a 10,00 m y hondo 0,5, fondo a 9,50.
- Balsas a 9,90 y 9,60: corre hacia la segunda hasta igualarse. Si luego se llena la segunda, vuelve.
- La segunda a 9,20: recibe agua hasta que las dos se igualan o la primera baja a 9,50. Por debajo de 9,50 no pasa nada.
- **Con el fondo inclinado**, la balsa baja solo devuelve agua si su nivel supera el punto más alto del fondo.

Lo más parecido ya probado es una zanja que llena una acequia seca por su punta final (`ATrenchAboveTheBed_FillsADryDitchFromItsEnd`). En agua quieta queda un vaivén medido de ±7 mm. Falta medir cuánto tardan dos balsas en igualarse.

## Regla propuesta
**Con el terreno** (lo decidido):
- El fondo parte de la punta con la orilla más alta y baja hacia la otra; nunca sube en esa dirección.
- Si las puntas empatan, parte de la que obligue a excavar menos y, si aún empatan, de la celda de menor índice.
- Dibujar A→B o B→A da la misma acequia.

**A nivel** (pregunta 1): todo el fondo a una sola altura, la del punto más bajo del terreno menos el hondo. Si algún punto pasa de 1,5 m de corte, no se puede trazar, como hoy.

| Caso | Con el terreno | A nivel |
|---|---|---|
| Del río (orilla a 10,00) a un campo a 10,50, hondo 0,5 | Fondo 10,00 en el campo y 9,50 en el río: con el río a 9,60 **no llega** | Fondo 9,50 entero, 1 m de corte en el campo: llega |
| Lomo en medio | El fondo lo atraviesa sin subir. Si el corte pasa de 1,5 m, no se puede: se rodea, o se trazan dos acequias desde lo alto | Igual, con el corte medido desde el fondo único |
| Hondonada en medio, a 9,40 | Baja a 8,90 y sigue ahí hasta la otra punta: **el fondo queda desigual y manda un sentido** | 8,90 entero: vale en los dos sentidos, con más tierra. En ambos casos rebosa si el agua pasa de 9,40, salvo con pared |
| Puntas iguales y terreno llano | Fondo plano: dos sentidos | Lo mismo |

- **Toma:** pasa a ser el **hondo del lado alto**. Subida, deja un umbral en esa punta; bajada, hunde toda la acequia. Con «a nivel» no se usa. El nombre «toma» confunde, porque el agua puede entrar por la otra punta.
- **Pendiente:** baja desde el lado alto. En terreno casi llano, unos centímetros deciden cuál es; quien quiera dos sentidos la deja en 0.
- **«Invertir sentido» y la flecha:** sobran. No están programados.

## Textos aprobados que habría que cambiar
OH = `agua/obras-hidraulicas/especificacion.md`; EXT = `interfaz/herramientas-de-trazado/extension.md`. **No he editado ninguno.** Lo de «a nivel» depende de la pregunta 1.

| Dónde | Actual | Propuesto |
|---|---|---|
| OH, regla 3 | «parte de la celda de arranque, baja con la pendiente elegida por metro de trazo y nunca sube (F1)» | «parte de la punta con el terreno más alto (en empate, la que menos excave; después, la de menor índice), baja hacia la otra y nunca sube en esa dirección. No depende de por dónde se empezó a dibujar. **A nivel**, todo el fondo queda a la cota más baja. El agua corre hacia donde su superficie baja, en cualquiera de los dos sentidos» |
| OH, regla 3, toma | «sube o baja solo la solera de la primera cara» | «sube o baja solo la solera de la cara del lado alto» |
| OH, regla 3 y F1, cambio de tamaño | «no empieza más alta que el final de la anterior» | «en el punto que comparten, no queda más alta que la anterior» |
| OH, F1 | `solera_0 = cota_terreno_0 − profundidad_acequia` | Añadir: «la cara 0 es la del lado alto»; a nivel, `solera_i = mín(cota_terreno) − profundidad_acequia` |
| OH, reglas 6 y 13; casos 7 y 20 | «aguas arriba», «aguas abajo», «a la salida» | Añadir una vez en la regla 6: «aguas arriba es el lado con el agua más alta en ese momento» |
| OH, reglas 3 y 8 (shaduf) | «celda de arranque de una acequia» | «celda de una punta de la acequia» |
| EXT, regla 32, sentido | «El sentido es el del trazado: el primer punto es el arranque (aguas arriba)… Una flecha lo muestra. Invertir sentido vuelve a calcular la solera» | «La acequia no tiene sentido: el fondo lo decide el terreno y el agua va hacia donde haya hueco. Se puede retomar por cualquier punta sin que cambie esta regla» |
| EXT, regla 32, toma y boca | «la primera cara»; «vale solo para la primera» | «la cara del lado alto»; «vale solo para la que tiene la punta alta del trazo» |
| EXT, regla 32, solera fijada | «no puede subir respecto al punto anterior» | «respecto al punto vecino del lado alto» |
| EXT, regla 28, requisitos visuales, y cámara y controles | «Invertir sentido»; «flecha de sentido» | Se quitan; entra «A nivel» |
| EXT, regla 36 | «superficie del agua de hoy en el punto de arranque» | «en las dos puntas» |

**Pruebas:** CA-04, CA-20, CA-38, CA-56, CA-62 (sin pared) y CE-16, CE-17, CE-18, CE-26, CE-40 y CE-102 se reescriben con el lado alto; CE-20 (invertir) se retira; CA-53d y CA-60 de cámara y controles pierden «invertir sentido». **Nuevas:** A→B igual que B→A; dos balsas en los dos sentidos; río a campo más alto, a nivel. **ADR-0020:** nota corta en D2 (la «primera cara» de la orden es la del lado alto).

## Historias
| Historia | Qué | Archivos de producción (estimados) |
|---|---|---|
| **Nueva 1. El fondo lo decide el terreno** | El evaluador compara las dos orillas y, si hace falta, da la vuelta al trazo antes de armar la orden. La simulación, el guardado y el hash no deberían cambiar [C] | 2: `DitchPlanEvaluator.cs`, `BuildDitchHandler.cs` (que diga también la orilla final) |
| **Nueva 2. A nivel** | Botón, textos y cálculo del fondo único, enviado como toma con pendiente 0 (la orden ya lo admite) | 4-5, por contar |
| **031** (Lista) | Añadir las dos balsas: se igualan y luego se invierte el sentido | 0 (tests) |
| **015e** (Bloqueada) | Reescribirla: hablar del punto compartido, no de «arranque» y «final». Si ese punto es el lado bajo de la nueva, la orden de hoy no sabe fijarlo | Volver a contar |
| **016** | Añadir «a nivel» y quitar la duda de reabrir por el arranque. Espera a las nuevas 1 y 2 | Los previstos, más el botón |

**La 015 y la 015d ya hechas no están rotas; no hace falta reabrirlas.**
- **015:** la nueva 1 sustituye su criterio «el comando lleva el trazo en el sentido en que se dibujó» y cambia el test `Confirm_SendsOneCommandForThePlan_InTheDirectionDrawn`. Su pregunta sobre reabrir por el arranque queda resuelta: da igual por dónde se retome.
- **015d:** los botones valen. Cambian los comentarios que dicen «primera cara» y, con la nueva 2, se añade una opción.

## Preguntas para el usuario
1. **[PREGUNTA] Si una punta está más alta que la otra, ¿cómo se pide un fondo plano para que el agua llegue al lado alto o vaya en los dos sentidos?**
   - **A (recomendada):** un botón «a nivel». Sale ya puesto si la acequia solo se abre a un río o zanja por su punta baja, que es el caso de regar desde el río; el jugador lo cambia cuando quiera.
   - B: el mismo botón, siempre apagado al empezar. Más simple, pero la primera acequia desde el río puede salir seca.
   - C: sin botón; se ahonda a mano el lado alto.
2. **[PREGUNTA] Al continuar por una punta una acequia ya construida, ¿la nueva iguala su fondo con el de la vieja en la unión?**
   - **A (recomendada):** sí, para que no quede un escalón que corte el paso en un sentido. Una rama a media acequia sigue con su propio hondo.
   - B: no; cada una lleva su hondo, como está escrito hoy.
