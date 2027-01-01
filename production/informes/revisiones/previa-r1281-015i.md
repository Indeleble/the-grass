---
titulo: Revisión previa de r1281-015i
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-015i-continuar-una-acequia-construida.md
---
# Revisión previa: r1281-015i (obras 015i, continuar una acequia construida)

> Sesión independiente `r1286-revision-015i`, solo lectura · diff `main...sesion/r1281-015i` (`d65350ee3`..`a3c03fc18`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3 (los tres hallazgos)

El cálculo de la unión, el motivo del rechazo y la orden que se envía están bien. Falla el encaje con los botones «toma», que todavía no están en el juego, y faltan dos tests y un comentario.

## Filtro
- `comprobar-antes-de-revisar.ps1`, 0 avisos; `comprobar-historia.ps1` y `comprobar-deuda.ps1`, nada; `git merge-tree` con `main`, sin conflictos. Test antes que implementación, con aserciones que fallan: sí. Producción: 4 archivos.
- Repetidos sobre `a3c03fc18`: rápidas de Presentation, 4.015 en verde; `DitchPlanEvaluatorTests` y `HydraulicWorks`, 341 en verde.
- No repetidos, los cita la ficha: el resto de rápidas de Simulation y el hash con río (sin cambios). Nada probado en el juego.

## Hallazgos
1. **[MEDIO] Con una unión, los botones «toma» parten de un valor falso y no pueden elegir el hondo.**
   - **Dónde**: `src/Presentation/Tools/DitchOptions.cs:77` y `:133-137`. Una toma igual al hondo se guarda como nula, que significa «sin tocar». Antes daba lo mismo; con esta rama, nula es «iguala la unión».
   - **Escenario**: terreno a 10,00, acequia vieja a 9,50, se continúa con hondo 0,3. La unión queda a 9,50 (toma real, 0,5), pero `IntakeDepth` dice 0,3. «Más honda» elige 0,35 y el fondo **sube** de 9,50 a 9,65. «Menos honda» después da 0,30, que se guarda como nula, y el fondo salta otra vez a 9,50. El valor 0,30 no se puede elegir.
   - **Incumple** el criterio «si el jugador ha tocado la toma, manda la toma». Visto en el código, no ejecutado. Ningún botón llama aún a estos métodos: los pone la 016d, que está `Lista`.
   - **Arreglo** recomendado: con una unión igualada, los botones parten de la toma real (la primera cara de la vista previa, que `DitchPlanController` ya tiene), ese es el valor que se enseña, y «sin tocar» es volver a esa toma, no al hondo. Test antes. Toca `DitchOptions.cs` y `DitchPlanController.cs`: serían 6 archivos. Si no se quiere pasar de 5, historia de arreglo en la misma rama, antes de la 016d. La 015e tendrá el mismo caso.
2. **[MENOR] Las dos decisiones propias de la ficha no tienen test.**
   - **Dónde**: `MissesJoint` en `CostOf` (`DitchDirection.cs:64-66`) y el paso a la unión del lado bajo cuando la del alto no se puede igualar (`DitchJoint.cs`, `FirstBedOf`).
   - **Comprobado**: quitadas las dos a la vez, `DitchPlanEvaluatorTests` sigue en verde (147).
   - **Arreglo**: un test para cada una. Para la primera: puntas igual de altas, hondonada en medio y hondo menor que el de la vieja, donde la dirección que deja escalón excava menos. Para la segunda: una vieja a menos de 5 cm del terreno en el lado alto y otra en el bajo. Conviene añadir «a nivel» pulsado en una que continúa a otra, que tampoco tiene test.
3. **[MENOR] Comentario atrasado en `DitchDirection.cs:47-48`** (`Downhill`): dice que, con las puntas igual de altas, gana la que menos excava. Ahora gana antes la que no deja escalón.

## Comprobado con una prueba de usar y tirar
1.500 terrenos al azar (±0,3 m), por las dos puntas, hondos de 0,2 a 1 m y pendientes de 0 a 0,003:
- Igualan la unión 1.088. En 411 la nueva queda más baja, siempre con la unión en su lado bajo. Una se rechaza, con `ditch_too_deep`. Ninguna queda más alta que la vieja.
- El resultado no depende del sentido del dibujo, y el manejador acepta todas las órdenes.

## Mirado y descartado
- **Caras fuera del mapa** en `FacesOf`: la cara este de la última columna y la sur de la última fila nunca tienen canal; no lanza.
- **Desbordamiento de `end + fall`**: solo se calcula si F1 ya ha dado un fondo dentro del tope.
- **Igualar el lado bajo con una toma menor que la mínima**: no puede pasar, porque solo se baja desde un hondo mayor que ella.
- **Trazo anterior del mismo plano**: solo cuenta si se puede construir; una punta ya continuada pasa a ser unión para las siguientes.
- **Canal en un trozo de mapa vecino**: la captura lleva todas las acequias, no solo las de la región.

## Pendiente, no son hallazgos
- **Para el usuario**: las siete `[PREGUNTA: aplicada la recomendada]` de la ficha. La primera (nueva más honda que la vieja, cuesta arriba: queda escalón) no es rara: basta un centímetro de subida. Son los 411 casos de arriba.
- **Para la principal**: si se acepta la decisión propia 1, la regla 3 aprobada («en empate, la que menos excave») necesita una nota.
- Tras los arreglos: repaso de lo cambiado, y el hash con río solo si se toca `src/Simulation` más allá del comentario.
