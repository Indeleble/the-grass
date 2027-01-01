---
titulo: Revisión previa de r1281-015i
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-015i-continuar-una-acequia-construida.md
---
# Revisión previa: r1281-015i (obras 015i, continuar una acequia construida)

> Primera revisión: `r1286-revision-015i`, `d65350ee3`..`a3c03fc18`, 3 hallazgos.
> Repaso: `r1293-revision-015i`, solo lectura, lo cambiado en `a3c03fc18`..`45dfa1d03` sin lo que trae `main`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1 (el hallazgo 4)

Los tres hallazgos de la primera revisión están arreglados. Queda uno nuevo, del mismo tipo que el 1: si las dos puntas están a la misma altura, tocar la toma puede cambiarla de punta.

## Hallazgo abierto
4. **[MEDIO] Con las dos puntas igual de altas, el primer toque a la toma puede aplicarla en la otra punta.**
   - **Dónde**: `src/Simulation/Preview/DitchDirection.cs`, `Downhill` y `CostOf`. Sin tocar la toma, el empate lo gana la dirección que no deja escalón en la unión. Con una toma elegida, `MissesJoint` siempre es falso y deciden la excavación y el índice de celda. El botón parte de la toma medida en una punta y el valor nuevo se aplica en la otra.
   - **Escenario** (ejecutado, pendiente 0, la de por defecto): terreno llano, acequia vieja a 0,30 m de hondo, continuada hacia el oeste con hondo 0,65. El panel enseña toma 0,30 y la unión queda a 0,30. «Menos honda» pone 0,25 en la punta **lejana**, y la unión **baja** de 0,30 a 0,65. «Más honda» pone 0,35 en la lejana, y la unión baja también a 0,65.
   - **Con pendiente**, además, se invierte la caída del fondo (vieja a 0,55, hondo 0,6, 1 %: la punta lejana pasa de 0,64 a 0,60 con «más honda»).
   - **Alcance**: hace falta la misma cota exacta en las dos puntas, lo normal en terreno allanado con la herramienta. En la prueba al azar con puntas a distinta altura, ningún caso.
   - **Arreglo** recomendado: si el trazo continúa a otra y las puntas empatan, con la toma elegida se conserva la dirección que tendría sin tocarla (`JointIntakeOf` ya la calcula). Test antes, por las dos puntas, con pendiente 0 y mayor que 0: la toma elegida va a la misma cara que la de la unión. Cabe en `DitchDirection.cs`.

## Hallazgos cerrados
1. **[MEDIO] Los botones «toma» partían de un valor falso**: arreglado en `56fe44c7a`, test antes en `1d9892713`. Parten de la toma de la unión, el hondo se puede elegir y volver a la toma de la unión la deja «sin tocar». El panel y el cursor la enseñan al llegar la respuesta.
2. **[MENOR] Dos decisiones sin test**: arreglado en `0419f3d01`. Comprobado: anuladas las dos en el código, fallan los cuatro casos de sus dos tests. «A nivel» sobre una unión también tiene test.
3. **[MENOR] Comentario atrasado en `Downhill`**: arreglado en `16e9f217e`.

## Pruebas
Sobre una fusión de prueba con `main` (`dc285d323`), sin conflictos y ya descartada:
- Rápidas de Presentation: 4.078 en verde. `DitchPlanEvaluatorTests` y `HydraulicWorks`: 356 en verde.
- `comprobar-premisas.ps1`, `comprobar-deuda.ps1` y `comprobar-historia.ps1`: nada.
- Prueba de usar y tirar: 1.500 trazos con pendiente de 0 a 1 % y 600 con pendiente 0, un toque arriba y otro abajo desde la toma de la unión. La toma de la unión que dice la vista previa no cambia al elegir otra.
- **No repetidos**, los cita la ficha: el resto de rápidas de Simulation y el hash con río (12:00 `535b9d6f9013378b`, sin cambios). `comprobar-antes-de-revisar.ps1` no se ha pasado en este repaso. Nada probado en el juego.

## Mirado y descartado
- **«A nivel» en una unión enseña la toma de la unión, que no se usa**: igual que ya pasaba con una toma elegida (015h); es la que vuelve al quitarlo. El botón llega con la 016e.
- **Toma de un trazo anterior mientras se calcula**: dura hasta la respuesta, y con un solo punto puesto se borra.
- **Trazo partido por un hueco**: solo dice la toma la acequia que recibe la elegida.
- **Unión más honda que el máximo**: no sube más, y «menos honda» vuelve al máximo. Con test.
- **Coste por fotograma**: la consulta se guarda por versión y respuesta; un test comprueba que no reserva memoria.

## Pendiente, no son hallazgos
- **Para el usuario**: las `[PREGUNTA: aplicada la recomendada]` de la ficha, que ahora son diez (cinco en «Preguntas abiertas» y cinco decisiones propias).
- **Para la principal**: si se acepta la decisión propia 1, la regla 3 aprobada («en empate, la que menos excave») necesita una nota; el arreglo del hallazgo 4 entra en la misma nota.
- Tras el arreglo: repaso de lo cambiado y, al tocar `src/Simulation`, el hash con río una vez.
