# Historia 042d: Varios caminos salen del mismo extremo de pasarela

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Bloqueada (042b; `RoadPlanJunctions.cs` lo tiene reclamado `r1021-056`)
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: M · **Cambia la simulación**: sí
> **Versión del manifiesto**: 2026-12-12b · **Última actualización**: 2026-12-30
> **Especificación**: `logistica/caminos` (aprobada), reglas 1 (uniones y plataforma) y 9 («Extremos») · **ADR**: ADR-0016 (aprobado) D4

## Contexto
Con dos caminos en el mismo extremo, el nodo es una unión de tres ramas y lleva plataforma. `RoadPlanJunctions.LayPlatform` (líneas 663-673) solo la libra del límite de 0,5 m si todas sus ramas son de rasante fija, y los caminos de la 042 siguen el terreno: volvería a salir «Demasiado lejos del suelo».

## Criterios de aceptación
- [ ] CA-H042d-1: con el extremo a 1,00 m en llano y un camino ya construido, un segundo camino a 90° del primero es construible y cada uno baja con su rampa.
- [ ] CA-H042d-2: la plataforma está a la cota del tablero y no lo sobrepasa en ningún punto.
- [ ] CA-H042d-3: una unión en T sobre una rampa ya construida toma la cota de la rampa en ese punto y es construible.
- [ ] CA-H042d-4: una unión sin pasarela conserva el límite de 0,5 m (CA-13b).
- [ ] CA-H042d-5: los límites de ángulo y de ramas de la unión siguen valiendo y cuentan el tablero como rama.

Añadidos por la revisión previa de la 043 (`production/informes/revisiones/previa-r1330-escalon.md`, con las cifras de partida):
- [ ] CA-H042d-2, también en ladera del 10, 20 y 26 %: ninguna pareja de caminos que se construya deja tierra sobre el tablero. De partida, con el nodo en el centro de una celda, el oblicuo ya hecho y después uno de lado: 0,050 m al 10 % y 0,100 m al 20 %; con el nodo fuera de la rejilla al 26 %, de lado y después recto: hasta 0,055 m.
- [ ] CA-H042d-6: en ladera del 20 y 26 %, un segundo camino es construible en cualquier orden (recto, oblicuo o de lado), con la primera obra sin empezar o hecha, o se rechaza con un motivo propio. Hoy salen `ramp_too_steep`, `earthworks_rejected 4` y `slope_too_steep`. Subir el límite de la rampa a 0,25 m no vale: deja tierra sobre el tablero, hasta 0,184 m. Incluye el acceso al otro extremo al 26 % con el tablero en oblicuo y el primero sin empezar: `earthworks_rejected 4` con el nodo en (25000, 33000) a 45° y en (24000, 32000) a 30° (medido en la 043).
- [ ] CA-H042d-7: con el tablero a 30°, el terreno no pasa del borde del tablero en ninguno de los dos extremos. De partida, en el bajo 0,022 m al 10 %, 0,044 m al 20 % y 0,057 m al 26 %; en el alto, de 0,001 a 0,009 m. `Hillside_TheHigherEndMeetsARoadAtAnyAngle` deja de saltarse los 30°. Dejar las celdas en la línea del tablero, como en el extremo alto, ya se ha probado y no lo arregla.

## Fallo esperado
CA-H042d-1: `Expected: Buildable  Actual: NotBuildable`, con `terrain_adjustment (0, 0)`, el de la plataforma.

## Archivos (2 de producción, recontar al desbloquear)
`src/Simulation/Roads/RoadPlanJunctions.cs`, `src/Simulation/Roads/RoadPlanElevation.cs` (nace en la 042). El CA-H042d-7 puede sumar `src/Simulation/Roads/AccessRamp.cs`. **Deuda que toca:** TD-497 (EXACTA, M), con historia herramientas-de-trazado 090.

## Dependencias
042b.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
