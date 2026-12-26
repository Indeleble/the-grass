# Revisión previa: sesion/r845-hidro-057 (hidrología 057, solo test)

> 2026-12-26 · sesión r846-previa-r845 · solo lectura · repaso de `44dc240a..000cd988` · sin `dotnet` ni filtro de premisas (solo cambian tests y documentos).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2 (m3 y m4)

## Hallazgos anteriores: cerrados
- **M1** (un solo reloj para cinco ventanas): cerrado. `BytesOfFrames` crea y calienta un reloj por ventana. `BytesOfFrames_AReservationMadeOncePerGame_IsReported` cubre el escenario; `test` 8375c5c4 va antes que `fix` 38f174bf.
- **m1** (los dos «observados»): cerrado. La bomba usa `AllocationWindows` con una instancia nueva por ventana, en los dos tests; `SourceSelectionTests` usa `AllocationProbe` y conserva las comprobaciones de `CostQueries`.
- **m2** (línea en blanco): desaparece con la sección «Observados».

## ¿Sigue detectando una reserva real?
Sí, por lectura del código y por las evidencias de la ficha (aquí no se ha ejecutado nada):
- se ve lo que se reserva en cada fotograma o paso, y lo que se reserva una vez por reloj o por bomba tras el calentamiento;
- no se ve lo que se reserva una sola vez por proceso (caché estática): solo sale en la primera ventana y no se distingue del ruido;
- `SourceSelectionTests` mide ahora el régimen estable (200 pasos sin medir): una reserva de una vez en los primeros pasos ya no cuenta. Es lo que hace la sonda común del proyecto y lo que pide el test; no es hallazgo.

## Hallazgos abiertos

### m3 · menor · `suite-de-regresion.md` se queda sin salto de línea final
`tests/suite-de-regresion.md:28`. El diff marca `\ No newline at end of file`; antes lo tenía y `.editorconfig` pide `insert_final_newline = true`.
**Arreglo:** reponerlo.

### m4 · menor · la ficha atribuye al arreglo actual una medida del anterior
Ficha 057, «Causa», viñeta «Arreglo». Las cifras «1474 medidas… 124… 0» ya estaban antes de M1, con un reloj compartido por las cinco ventanas; ahora siguen a «cada ventana usa un reloj nuevo» y no consta que se repitiera la sonda.
**Arreglo:** decir que se midieron con el reloj compartido (o repetir la medida, si se quiere la cifra actual).

## Los demás tests con una sola medida: otra historia (ya creada)
- Van en la **historia 058** de hidrología (`Lista`, en `main`, 3cc4bf5b), no en esta rama.
- Motivo: la rama no los introduce ni los toca, ninguno de los archivos que toca conserva una medida única, no se les ha registrado aquí ningún fallo, y son unos 50 archivos.
- La regla «el tamaño no lo convierte en deuda» podría leerse en contra; la leo aplicada a lo que la rama introduce, toca o ve fallar. Tienen destino seguro y no cuentan como deuda pendiente de la rama.

## Para la principal (no es de la rama)
- TD-520 (`production/informes/deuda-tecnica.md:526`): cerrarla al integrar.
- La tabla de la épica sigue con la 057 en `Lista`.
