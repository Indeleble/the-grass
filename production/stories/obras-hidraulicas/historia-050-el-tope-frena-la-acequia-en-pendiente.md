# Historia 050: El tope de un cuarto no frena la acequia en pendiente

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: `sesion/r1238-031-032` (por la 054)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (medida tras la 054); 2026-12-30 (revisión r1146)

## Contexto
El tope que deja salir un cuarto del agua de una celda limita la velocidad a 0,37 veces la de la onda; a pendiente 0,02 la acequia necesita más: llega tarde, sube y desborda. Medidas en `production/informes/revisiones/previa-r1144-medir-estrechas.md`. Con paredes y el doble de subpasos, las llegadas tarde bajan de 24 a 1 de 60; subir el tope sin más deja celdas en negativo.
**ADR**: ADR-0001 y ADR-0020 (aprobados), D4.

## Criterios de aceptación
- [ ] Test antes: los casos de la 034 a 0,02 (llegada ± 15 %, caudal ± 5 %, altura ± 10 %, nada fuera) sin `Skip`. — **casi**: quedan 6 fallos de los 44, todos en la de 1 × 1
- [x] Balance exacto y ninguna celda negativa. — 054
- [x] Se mide el coste en la gemela y en la GPU, y se busca algo más barato que doblar los subpasos de todo el mapa. Si cambia un ADR o el hash sin acequias, se propone y se para.

## Tras la 054
El reparto del agua entre las caras con canal, sin subpasos nuevos ni coste medible, deja:

| Criterio a 0,02 | Fallaban | Fallan | Cuáles |
|---|---|---|---|
| Altura | 20 | 0 | |
| Caudal y nada fuera | 6 | 2 | 1 × 1 al 80 %: el caudal es exacto, pero salpican 10 y 98 L en los primeros segundos (1,5 m³/s de golpe en una celda seca); con 4 veces más subpasos también |
| Llegada | 18 | 4 | 1 × 1 al 25 y 80 %: 1,2 a 1,8 min frente a 1,0 a 1,5 |

**También queda aquí la pendiente 0,05**, que viene del segundo criterio de la [054](historia-054-los-subpasos-y-la-velocidad-del-agua.md) (revisión previa, m1):
- Si la acequia es la única agua honda del mapa, el planificador da de 27 a 60 subpasos por paso y va entre un 28 y un 41 % más llena de lo correcto.
- Con los 170 subpasos que pide la charca del valle al empezar la partida, cumple ± 5 %.
- En el peor caso, una de 1 × 0,5 con 60 L/s pasaría de unos 6 cm de agua a 9, en 50 de hondo: no rebosa `[cálculo de la revisión]`.
- Medido solo a 0°. **A 45° no se ha medido**: sus caras son más cortas y piden más subpasos, así que puede ir peor.

**Decisión (usuario, 2026-12-31): A.** Se cierra así y las dos cosas quedan como límite conocido: a 0,02, la acequia más grande llega menos de medio minuto tarde; a 0,05, la que está sola en el mapa va unos centímetros más llena. Arreglarlo pedía subpasos en todo el mapa, descartado en la 054.

## Archivos
Ninguno propio: los de la 054.

## Dependencias
- Depende de: 036 (hecha) y 054.

## Evidencias
**Fallo inicial** (`5eec28d88`, en la 054, que es quien la implementa): alturas a 0,01, 0,02 y 0,05, `Assert.All() 6 out of 6 items … did not pass`; reparto, `Assert.Equal() Expected: 2000 Actual: 1000`.
**Verde final**: el de la 054. Los 6 casos que quedan van en `ChannelNarrowFailures`, y `TheKnownFailures_StillFail` avisa si dejan de fallar.

## Revisión de código
Sin código propio: es el de la 054. Revisión independiente: `previa-r1238-031-032.md` (r1257), que recomienda cerrar así lo de 0,02 y sumar lo de 0,05 a la pregunta.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
