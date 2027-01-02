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
- [ ] CA-H042d-2, también en ladera del 10, 20 y 26 % y en los dos extremos: ninguna pareja de caminos que se construya deja tierra sobre el tablero. De partida, en el alto hasta 0,050 m al 10 %, 0,100 m al 20 % y 0,153 m al 26 %; en el bajo, hasta 0,019, 0,008 y 0,013 m. Recuento por caída en la tabla de «Lo que queda» de la 043.
- [ ] CA-H042d-6: en ladera del 20 y 26 %, y en el extremo bajo también del 10 %, un segundo camino en el mismo extremo es construible en cualquier orden (recto, oblicuo o de lado), con la primera obra sin empezar o hecha, o se rechaza con un motivo propio. Hoy salen `ramp_too_steep`, `earthworks_rejected 4` y `slope_too_steep` (misma tabla). Subir el límite de la rampa a 0,25 m no vale: deja tierra sobre el tablero, hasta 0,184 m (medido por la revisión previa). Un camino en cada extremo ya se construye siempre en la 043 si la ladera cae solo a lo largo del tablero.
  Además, sin poder rechazarlas con ningún motivo, **vuelven a construirse las 49 parejas que `ca8bc53bf` construía bien** y la 043 dejó de construir: extremo bajo, primera obra hecha, 28 al 20 % y 21 al 26 %. «Bien»: los dos extremos a 0,05 m o menos del suelo y nada de tierra sobre el tablero, y así tienen que quedar. Salen de las 320 parejas por caída de la tabla de la 043 (nodos (25000, 33000), (24000, 33000), (24000, 32000) y (24300, 33900); tablero de 8 m al este, al sur, a 30° y a 45°; cada par ordenado de caminos recto, en oblicuo a los dos lados y de lado a los dos lados). El test incluye al menos dos: nodo (24000, 32000), tablero al este, los dos caminos de lado, al 20 % y al 26 %.
- [ ] CA-H042d-8: en ladera que también cae un 10 % de través, el suelo queda a 0,05 m o menos del extremo, o la historia demuestra con cifras que el talud no lo permite. De partida, con un camino en cada extremo (768 casos al 10, 20 y 26 % a lo largo), 288 de los 762 que se construyen pasan de 0,05 m, hasta 0,088 m; sin obra ya son 0,076 m, porque el borde alto del tablero es el que toca el suelo. Con el 5 % de través no lo pasa ninguno. Además, al 26 % a lo largo y con la primera obra sin empezar, 14 de 256 segundos caminos se rechazan con `earthworks_rejected 4`. Nada de eso puede dejar tierra sobre el tablero (`Hillside_ThatFallsAcrossTheDeckToo_*`); al cerrarlo, `SideFallTolerance` de esos tests baja a 0,05 m.

- [ ] CA-H042d-9 (PJ-11; pérdida aceptada por el usuario el 2027-01-01 hasta esta historia): los criterios 2 y 6 se prueban también con los extremos a la altura de `default_footbridge_end_height_m` (0,5 m), y el 6 también en el extremo alto al 10 %. De partida, dos caminos en el extremo alto a 0,5 m con la primera obra hecha (320 parejas por caída), construidas antes → tras la 043: 183 → 145 (10 %), 147 → 69 (20 %), 126 → 31 (26 %, tierra máxima 0,217 → 0,259 m). Vuelven a construirse las 46 parejas buenas perdidas (29 al 10 %, 17 al 20 %). Ejemplo al 10 %: nodo (24000, 33000), tablero a 30°, un camino recto hacia atrás (180°) y el segundo a 135°. Con un solo camino al 26 % queda un escalón de 0,076 m.

- [ ] CA-H042d-10 (de la 046): vuelven a construirse los segundos caminos en el mismo extremo que la 046 dejó de construir, sin volver al escalón en los bordes. De partida, con la primera obra hecha, 360 casos con el segundo camino a 45° o 90° (tableros de 4, 6 y 8 m): antes de la 046 se construían 174 y ahora 169; se pierden 23 y se ganan 18. Ejemplo: tablero de 4 m, extremo en (25000, 33000), dirección (866, 500), caída del 10 %, segundo camino a 45°. Medido en `production/informes/revisiones/previa-r1372-pasarelas-046.md` (N3).
- [ ] CA-H042d-11 (de la 046; decisión del usuario, 2027-01-02): en el extremo alto en ladera no asoma el canto del tablero (hoy unos 5 cm en el borde del lado hacia el que cae). Hay un arreglo probado y retirado en el historial (test `ef7d79f0b`, arreglo `00fbb6c0d`); solo vale si no deja de construirse ningún segundo camino. Captura revisada por el usuario.
  **El canto del extremo alto** (propuesta; depende de la respuesta del usuario en la 046): el arreglo que deja el tablero a ras (test `ef7d79f0b`, arreglo `00fbb6c0d`, revertidos en `sesion/r1372-pasarelas-046`) entra con esta historia, sin perder ninguna de las 486 parejas de 1440 que hoy se construyen en el extremo alto; por sí solo deja 339. Cifras en «El canto del extremo alto» de la 046.

El CA-H042d-7 (tierra sobre el borde del tablero a 30° con un camino por extremo) se retira: lo ha cerrado la 043.

## Fallo esperado
CA-H042d-1: `Expected: Buildable  Actual: NotBuildable`, con `terrain_adjustment (0, 0)`, el de la plataforma.

## Archivos (2 de producción, recontar al desbloquear)
`src/Simulation/Roads/RoadPlanJunctions.cs`, `src/Simulation/Roads/RoadPlanElevation.cs` (nace en la 042). **Deuda que toca:** TD-497 (EXACTA, M), con historia herramientas-de-trazado 090.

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
