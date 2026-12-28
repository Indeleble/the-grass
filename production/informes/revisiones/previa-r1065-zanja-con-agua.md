# Revisión previa: `sesion/r1065-zanja-con-agua` (hidrología 059)

Revisión independiente de solo lectura (r1087), 2026-12-28. Primera pasada: `94e0a5843..40bb8e48b`. Repaso: `40bb8e48b..49cbcaa81`, sin lo que trae la fusión de `main`.
Leído, no ejecutado: ni compilación ni pruebas. Las medidas son las de la rama.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal:** H9 corregido en la ficha 059 (commit «el paso 39 con 33 filas cumple»). De las 17 filas no se anotó el paso y la ficha lo dice. Lo que sigue es el repaso anterior.

## Abierto

### H9 (menor): la ficha da por incumplido un paso que cumple
Ficha 059, «El margen de `twin-013` es estrecho…»
- Dice que con 33 filas «**no cumple** en dos: 0,99667 en el 39 […] y 0,97737 en el 30». En el paso 39 el muro está puesto (pasos 30 a 49) y el umbral es 0,99 (`CoreCases.cs`, `Twin013`): 0,99667 cumple. Solo falla el 30.
- Con 17 filas no se dice en qué paso sale 0,99516. Si fuera del 30 al 49, también cumpliría.
- Importa porque es lo que se le va a contar al usuario sobre su decisión de «más de 350». Se me pasó en la primera pasada.
- Arreglo: corregir la frase del 39 y poner el paso de las 17 filas con su umbral. El límite de 667 no cambia: sale de la simetría del valle, no de estas medidas.

## Hallazgos de la primera pasada

| | Gravedad | Resultado |
|---|---|---|
| H1 | medio | **Cerrado.** `WidestAtLeast` es 667 y hay límite por casilla en el mapa grande hasta el paso 29. Textos propuestos corregidos |
| H2 | medio | **Cerrado aquí.** Historia 060 de hidrología, `Lista`: mide con R = 8 la tormenta en seco, el muro y la energía de los depósitos |
| H3 | medio | **Cerrado aquí.** Historia 045 de render, `Lista`: confirma la causa antes de elegir remedio |
| H4 | menor | **Cerrado.** El paso 2 del mapa pequeño va con el doble de subpasos y límite 10; películas finales, 100 y 50, con su motivo |
| H5 | menor | **Cerrado**, con otra causa que la que propuse (abajo) |
| H6 | menor | **Cerrado.** Fila en `prototypes/indice.md` |
| H7 | menor | **Cerrado.** Cita CA-H059-4 |
| H8 | menor | **Cerrado.** Esquema, `SurfaceFlux.cs`, texto de ADR-0001 y ficha render 025 |

### H1: las 20 unidades valen
- Las 10 eran una propuesta mía sin medir. Se midieron 11 en los pasos 22 y 23, y la ficha lo dice.
- 20 unidades son 0,5 mm, el 1 % del umbral de 5 cm. La comprobación es nueva y se suma a la IoU de 0,997, que no baja. Cubre todos los pasos hasta el 29, que es lo que faltaba: ya no basta con que ninguna casilla caiga justo en el umbral.
- La causa de la unidad de más no se ha buscado. Con esa magnitud no hace falta.

### H4: el doble de subpasos no esconde nada
Las dos versiones corren los mismos subpasos. El paso 2 con los planificados se sigue juzgando en el mapa grande por su IoU, y que se queden cortos lo recoge la historia 060.

### H5: la causa de la rama es la correcta
- `WaterPublication` guarda una sola lámina en vuelo. Si hay otra pedida, la petición del montón espera y sale más tarde que el paso que comprobó `IsClearOfDayCloses`; así puede pisar el cierre. La mía (petición del test sobre el cierre) no lo explicaba.
- En `src/` solo piden láminas los montones y el cierre del día, así que **la partida no está afectada**, como dice la ficha.
- El test lee ahora el solver con `ExportState`, que devuelve una copia y no altera la partida. Sigue exigiendo lo mismo: agua visible en el extremo en un día.

## Comprobaciones del repaso
- Producción: solo un comentario, un `using` sin uso en `SurfaceFlux.cs` y la descripción de un esquema. No cambia código que se ejecute, así que el hash anotado sigue valiendo.
- `comprobar-historia -Rama` y `validar-docs`: limpios. `comprobar-deuda`: EXACTA solo TD-535, ajena. Se fusiona con `main` sin conflictos.

## Se mantiene de la primera pasada
- **K2 es correcta:** conserva la masa, es determinista y es igual en CPU y GPU. Coste: CPU +3 a +15 %, GPU sin diferencia (medida solo en el embalse).
- El dibujo desde 1 cm es correcto y queda fuera del hash.

## Pendiente que no es hallazgo
- **Contar al usuario** que su «más de 350» ha pasado a 667 y por qué, con los caudales de 17 y 33 filas (tras corregir H9).
- Usuario: captura de la crecida de cerca y de lejos, límites por casilla (siguen como `[PREGUNTA]`; ADR-0001 no fija ninguno) y renovar las líneas base del soak.
- Principal: soak, batería, textos de ADR-0001, `agua-nucleo.md` e hidrología, y decidir si el cambio de umbral del `.gdshader` necesita al especialista. En `hallazgos-abiertos.md`, J4 aún da la 059 por bloqueada.

## Deuda apuntada, con destino
- Subpasos que llegan tarde y energía de los depósitos: anterior a la rama; historia 060, que espera a que la 059 esté integrada.
- Río cortado de lejos: anterior a la rama; historia 045 de render, con la misma espera.
