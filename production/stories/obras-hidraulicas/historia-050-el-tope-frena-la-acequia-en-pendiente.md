# Historia 050: El tope de un cuarto no frena la acequia en pendiente

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Bloqueada (decisión del usuario: ver «Tras la 054»)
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

`[PREGUNTA: recomendada: cerrarla así. Lo que queda es la acequia más grande a la mayor pendiente, llega menos de medio minuto tarde y arreglarlo pide subpasos en todo el mapa, que el usuario ha descartado en la 054]`

## Archivos
Contar antes de empezar (práctica 1 de épica).

## Dependencias
- Depende de: 036 (hecha) y 054.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
