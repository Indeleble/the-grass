---
titulo: Revisión previa de r1299-015e
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-015e-el-tramo-nuevo-no-empieza-mas-alto.md
---
# Revisión previa: r1299-015e (obras 015e, la acequia que nace de un corte)

> Primera revisión: `r1302-revision-015e`, `5333f1f7b`..`bedd02ac9`: CON DEFECTOS, 3 hallazgos medios.
> Repaso: `r1310-repaso-015e`, independiente, solo lo cambiado después: `8c64bef6d`..`b8360b8f1`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Los tres hallazgos están corregidos, con su test antes. Para la principal quedan dos textos de fichas y una pregunta para el usuario; nada de eso bloquea la integración.

## Hallazgos de la primera revisión
1. **[MEDIO] Reabrir y alargar la cortada, o la nueva, dejaba el límite en la punta equivocada. Cerrado.** El límite es ahora el fondo más bajo de la cortada en la casilla del punto compartido (`DitchJoint.cs`, `LimitAt`), y se aplica en la cara más alta que la nueva tiene en esa casilla (`UnderTheLimit`). También vale para un anillo.
2. **[MEDIO] Un corte dentro del agua quitaba el «a nivel» automático. Cerrado.** El techo solo cuenta como continuación si esa punta no es una boca (`DitchCeiling.IsJoint`). Los hondos 0,5 y 0,8 tienen test.
3. **[MEDIO] Un corte en una raya entre casillas dejaba una cara sin excavar. Cerrado.** `ToolPlan.Placed` mueve el punto 1 mm, y la curva y el fantasma usan el punto ya movido.

## Los dos efectos del milímetro
### CE-21 en la ficha 015: es correcto; hay que cambiar el texto
La especificación (`pruebas-extension.md`, CE-21) habla de «los dos puntos en la misma celda» y se sigue cumpliendo. Solo queda desfasado el criterio de la ficha 015, línea 36. La principal debe sustituirlo entero por:

> - [x] Un trazo recto de un punto o sin ninguna cara se descarta al terminarlo sin preguntar (CE-21), también si va a la celda de al lado y vuelve. Un punto justo en la raya entre dos celdas es de la de índice mayor (015e): si el otro punto está en esa misma celda, el trazo se descarta; si está en la de índice menor, cruza una cara y se queda. · Test: `FinishStroke_WithBothPointsInTheSameCell_DropsIt`, `FinishStroke_FromOrToTheEdgeOfItsCell_DropsIt`, `FinishStroke_JustPastTheEdge_KeepsAStrokeThatCanBeDug`, `FinishStroke_ThatGoesToTheNextCellAndBack_DropsIt`

### Dos clics justo a la distancia mínima: no es un defecto
- **En el juego el mínimo es de 2 m, no de 1 m** (`min_terrain_point_spacing_m`); 1 m es el valor de los tests. Como 2 m es también el lado de la casilla, en horizontal o vertical se mueven los dos puntos a la vez y la distancia no cambia. Probado con mínimo de 2 m desde x = 50,00: a 52,00 y a 48,00 se coloca.
- **Solo falla en diagonal**: de (50, 41) a (51,2, 42,6), 2,000 m exactos, el segundo no se coloca. Hace falta un punto en la raya y el otro a esa distancia al milímetro; la acequia no tiene imán que lleve ahí el cursor.
- **Consecuencia**: el clic no hace nada, igual que otro a 1,999 m, y basta con alejarse 1 mm. No se pierde ni se construye nada mal. Una tolerancia añadiría código sin que se note al jugar.
- Conviene que la principal corrija la última frase de «Decisiones propias» de la 015e: «Dos clics justo a la distancia mínima (2 m en el juego) pueden quedar 1 mm más cerca si van en diagonal y uno cae en una raya; el segundo no se coloca».

## Los 9 archivos de producción: no sobra ninguno
- Los seis primeros son la historia. De los tres de la raya, `ToolPlan.cs` mueve el punto y `RoadToolInput.cs` ajusta la curva a él, para no romper la tangencia.
- `DitchToolFeed.cs` es el único prescindible: en el juego `PartsTo` siempre está puesto (`DitchToolNode.cs:114`) y esa rama no se usa. Mantiene igual el camino de reserva, que usan los tests; quitarlo no gana nada.
- Pasa del tope de 6 de `CLAUDE.md` por el arreglo de la raya, que la ficha anota como orden de la principal. Caminos y terreno no cambian: solo la acequia tiene `NeedsAFace`.

## Apuntado: una vuelta muy cerrada separa las dos acequias
- **Qué pasa**: si se reabre la cortada y se sigue doblando casi sobre sí misma, pierde su última casilla y ya no toca a la nueva. El plano sale construible y sin aviso. Probado con la herramienta: con 10, 20, 30 y 40° entre la ida y la vuelta se separan; de 50 a 90° se tocan.
- **No es de la rama**: `ChannelWalker.cs:111` quita a propósito las idas y vueltas por la misma cara, y la rama no toca ese archivo.
- **Por qué no se arregla ahora**: es la regla común del recorrido, la misma con la que el comando recalcula las caras. Cambiarla, o avisar, lo decide el usuario.
- **Destino**: la principal añade a la 016g (jugar las acequias), en «Preguntas para el usuario»: «Reabrir una acequia cortada y doblarla a menos de 45° sobre sí misma la separa de la que nació del corte, sin aviso. ¿Se acepta?». Si no se acepta, historia de arreglo. También una fila en `hallazgos-abiertos.md`.

## Pruebas del repaso
- **Al azar** (temporal, ya borrada): 3.000 planes en seco, terreno llano o irregular, 1.095 construibles, 698 de ellos con la cortada o la nueva alargadas por el corte. En los 602 en que las dos tocan la casilla compartida, la nueva nunca queda más alta. Depende del sentido del trazo: 0. Rechazados por el gestor: 0. En los otros 493, alguna de las alargadas pierde la punta por lo apuntado arriba.
- **Cortes en raya y esquina con la herramienta** (temporal, ya borrada): 168 combinaciones de llegada y salida; 138 se tocan y 30 se rechazan con motivo (`ditch_face_has_channel`, giros de 45° que repiten cara). Huecos sin aviso: 0.
- Tests de la rama: `Preview.Ditch*` de Simulation, 201 en verde; `Tools` de Presentation, 1.848 en verde.
- `comprobar-premisas.ps1`, `comprobar-deuda.ps1` y `comprobar-historia.ps1`: nada. La fusión con `main` no da conflictos; no la he compilado.
- **No repetido**, lo cita la ficha: todas las rápidas, el formato y el hash con río (`535b9d6f9013378b`). No he pasado `comprobar-antes-de-revisar.ps1` ni he probado en el juego.
