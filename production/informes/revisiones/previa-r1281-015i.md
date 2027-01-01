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
> Primer repaso: `r1293-revision-015i`, `a3c03fc18`..`45dfa1d03`, 1 hallazgo nuevo (el 4).
> Segundo repaso: `r1296-revision-015i`, solo lectura, solo el arreglo del 4, `5ee6269c5`..`95f907a64`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Los cuatro hallazgos están arreglados y el arreglo del 4 no trae ninguno nuevo.

## Hallazgos cerrados
1. **[MEDIO] Los botones «toma» partían de un valor falso**: arreglado en `56fe44c7a`, test antes en `1d9892713`.
2. **[MENOR] Dos decisiones sin test**: arreglado en `0419f3d01`.
3. **[MENOR] Comentario atrasado en `Downhill`**: arreglado en `16e9f217e`.
4. **[MEDIO] Con las dos puntas igual de altas, tocar la toma podía aplicarla en la otra punta**: arreglado en `04c981a43`, test antes en `5ee6269c5`.
   - **Qué hace**: si el trazo continúa a otra acequia y las puntas empatan, `Downhill` (`src/Simulation/Preview/DitchDirection.cs`) conserva con la toma elegida la dirección que tendría sin tocarla. Lo demás se decide igual que antes.
   - **Comprobado que el test lo detecta**: con el código anterior fallan 3 de sus 6 casos, como dice la ficha.

## Pruebas del segundo repaso
Sobre una fusión de prueba con `main` (`650546242`), sin conflictos y ya descartada:
- `DitchPlanEvaluatorTests` y `HydraulicWorks`: 362 en verde.
- Prueba al azar de usar y tirar: 1.000 trazos con las puntas a la misma altura, terreno irregular en medio, unión en una punta o en las dos (154), pendiente de 0 a 1 % y tres toques por trazo (3.000 casos).

  | Comprobación | Con el arreglo | Sin él |
  |---|---|---|
  | La toma elegida cambia de punta | 0 | 1.305 |
  | El fondo no queda a la toma elegida | 0 | 0 |
  | Depende del sentido en que se dibuja | 0 | 0 |
  | Cambia la toma de la unión que se enseña | 0 | 0 |
  | Plano rechazado | 0 | 0 |

  Además, la orden del tercer toque se envió al gestor del comando en los 1.000 trazos y ninguna se rechazó.
- `comprobar-premisas.ps1`, `comprobar-deuda.ps1` (sobre `DitchDirection.cs`) y `comprobar-historia.ps1`: nada.
- **No repetidos**, los cita la ficha tras el arreglo: todas las rápidas y el hash con río (12:00 `535b9d6f9013378b`, sin cambios). `comprobar-antes-de-revisar.ps1` no se ha pasado en este repaso. Nada probado en el juego.

## Mirado y descartado
- **Llamada recursiva de `Downhill`**: se hace sin toma elegida, así que no vuelve a entrar en esa rama.
- **Unión que no se puede igualar** (7 trazos de la prueba): no hay toma de la unión, los botones parten del hondo y la dirección también se conserva.
- **«A nivel» elegido con una toma guardada**: no entra en la rama nueva; manda «a nivel», como antes.
- **Trazo partido por un hueco**: solo una acequia recibe la toma elegida; las demás van sin ella y no cambian.
- **Del primer repaso**: «a nivel» en una unión enseña la toma de la unión, que no se usa (como en la 015h; el botón llega con la 016e); la toma del trazo anterior dura hasta la respuesta; una unión más honda que el máximo no sube más, con test.

## Pendiente, no son hallazgos
- **Para el usuario**: las diez `[PREGUNTA: aplicada la recomendada]` de la ficha (cinco en «Preguntas abiertas» y cinco decisiones propias).
- **Para la principal**: si se acepta la decisión propia 1, la regla 3 aprobada («en empate, la que menos excave») necesita una nota, que incluya que la toma elegida conserva la dirección. Al integrar, quitar de la ficha «Pendiente el repaso de ese arreglo».
