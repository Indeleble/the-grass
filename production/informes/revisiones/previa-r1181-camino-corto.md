---
titulo: Revisión previa de r1181-camino-corto
sistema: produccion
estado: borrador
fecha: 2026-12-30
relacionados:
  - production/stories/caminos/historia-042c-motivo-del-camino-corto-para-bajar.md
---
# Revisión previa: r1181-camino-corto (caminos 042c)

> Revisión independiente de solo lectura, sesión `r1184-revisar-042c`, 2026-12-30 · Diff `main...sesion/r1181-camino-corto`, commits `894db9b0f`..`b0b5f092d` (5 archivos de producción).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-30, `e8b033998`..`0e5759aaa`): el hallazgo 4 está cerrado (presentación y textos, test antes).

> Tras el repaso del 2026-12-30 (al final): 1, 2 y 3 cerrados; queda abierto el 4, medio. Lo que sigue hasta el repaso es la primera revisión, sin cambios.

Serios 0 · medios 2 · menores 1. En llano y en pendiente uniforme el motivo y las dos longitudes son correctos. Los dos medios son el mismo fallo: se dice «alárgalo» a un camino que no se arregla alargándolo. Ninguno cambia qué es construible, solo el motivo. La deuda pendiente es el hallazgo 3.

## Hallazgos

### 1. Medio: con un talud al final, dice que es corto un camino que ya mide más de lo que «necesita»
`src/Simulation/Roads/RoadPlanElevation.cs`, `NamingShortAccess`.

- **Causa:** la rampa también cubre el camino entero cuando **cruza** el suelo justo en la última muestra (H1 de la 042). El último paso sube del final de la rampa al talud y es empinado, pero la rampa sí ha llegado al suelo. El código no distingue ese caso del que se queda corto.
- **Medido:** extremo a 1,00 m, llano y un talud entre los 3 y los 5 m del nodo:

| Talud | Camino | Resultado | Debería ser |
|---|---|---|---|
| 0,8 m | 3,7 m | `access_too_short(3700, 2911)` | `slope_too_steep` |
| 0,8 m | 4,0 m | `slope_too_steep(3500, 4000)` | igual |
| 2 m | 3,5 m | `access_too_short(3500, 2435)` | `slope_too_steep` |
| 2 m | 3,7 m | `slope_too_steep(3238, 3700)` | igual |

- En un barrido de 1.476 casos (extremo a 0,5, 1,0 y 1,5 m; taludes de 0,5 a 4 m; caminos de 2 a 6 m), 34 de los 246 `access_too_short` son así. En 4, el «necesita» es 0. Alargarlo no sirve: el motivo cambia a `slope_too_steep`.
- Pasa en los dos sentidos del trazo.
- **Arreglo:** dar el motivo solo si el último paso va hacia el mismo lado que la rampa (la rampa baja y el suelo sigue debajo, o al revés). Tomar `side` de la rampa y no de `deck - ahead`: con un talud más alto que el tablero, ese signo sale cambiado.
- **Test antes:** los casos de 0,8 m con 3,7 m y de 2 m con 3,5 m, en los dos sentidos, piden `slope_too_steep`. Y una propiedad: el «necesita» es 0 o mayor que la longitud.

### 2. Medio: lo dice también cuando el camino sigue en otro tramo del mismo plano
`src/Simulation/Roads/RoadPlanElevation.cs`, `FreeEndedAccessOf`.

- **Causa:** el extremo cuenta como libre si no tiene cota. Un nodo nuevo compartido con otro tramo del plano tampoco la tiene.
- **Medido:** plano de dos tramos, de 0 a 3 m y de 3 a 20 m, extremo a 1,00 m, llano: `access_too_short(3000, 3733)` en el primero. Con el corte a 4 m, es construible.
- **Cómo se llega jugando** (por lectura, no probado en el juego): `RoadPlanAssembler.Assemble` hace un tramo entre cada dos nodos, también donde empieza una curva. Salir recto 3 m y seguir en curva da ese plano, y la marca une los motivos del trazo: a un camino de 20 m le dice «alárgalo».
- **Arreglo:** el extremo es libre solo si ningún otro tramo del plano tiene esa parada (`RoadStop.Identity` contra `_topology`). Si la tiene, se queda `slope_too_steep`, como con un nodo de la red (decisión propia 2 de la ficha).
- **Test antes:** el plano de dos tramos, con el de la pasarela primero y segundo, y un camino que acaba en T sobre otro del plano.

### 3. Menor, deuda de esta rama: `RoadPlanElevation.cs` se separa ya
El archivo pasa de 294 a 361 líneas (no 380) y cruza el umbral de 300 por esta historia. **Se arregla en la rama.** Con el archivo nuevo son 6 de producción: `CLAUDE.md` manda parar con **más** de 6, así que cabe. La propia sesión lo da por fuera de su límite; con esta revisión deja de estarlo.

- **Por dónde:** archivo nuevo `src/Simulation/Roads/ShortAccess.cs`, puro, con lo que no depende del plano:
  - el registro `FreeEndedAccess`;
  - `NamingShortAccess`, que recibe el acceso, el perfil, las faltas y la longitud;
  - `LengthNeededBy`, que recibe además `GroundSurface`.
- **Se queda** en `RoadPlanElevation` `FreeEndedAccessOf`, porque pregunta por tableros y cotas del plano. El archivo baja a unas 310 líneas y la clase queda por debajo de 300.
- **Orden:** `refactor(...)` aparte y antes de los arreglos 1 y 2, con los tests en verde. Hay que reclamar `ShortAccess.cs`.

## Casos parecidos buscados
- **Límite exacto en llano:** 3.731 y 3.732 mm dan «necesita 3.733»; 3.733 mm ya es construible.
- **Pendiente uniforme:** cayendo al 24 y 26 % pide 35,8 y 125,8 m; al 27 y 28 %, 0. Coherente con el máximo de 26,8 %.
- **Suelo irregular:** con un escalón que baja o un bulto, el «necesita» es una estimación en línea recta. Con el escalón pasa de 9,9 a 14,7 m según dónde acabe el camino, siempre más de lo que mide. Es la decisión propia 1, escrita en la ficha; no es hallazgo.
- **Límite de pendiente del jugador:** por lectura, `LengthNeededBy` usa `MaxRiseOf`, así que lo respeta.
- **Entre dos pasarelas, o hasta un nodo o camino de la red:** siguen con `slope_too_steep`. Correcto: esos no se pueden alargar.
- **Reutilización de caminos:** se filtra antes de nombrar el motivo, así que no lo resucita.
- **Desbordamiento:** el producto va en `Int128` y el resultado se recorta a `int.MaxValue`, que es lo que admite `ClassedReason`.
- **Textos:** `PlanMarkBuilder` y los dos idiomas tienen la clave; el resto del juego no lee los parámetros de este motivo.

## Comprobado
- **Filtro sin modelo:** `comprobar-antes-de-revisar.ps1` completo, 0 avisos; `validar-docs`, 0 errores. Deuda: 10 coincidencias, todas de CARPETA.
- **Tests** en r1181 (Debug): accesos y perfiles, 269 de 269; marcas y textos de motivos, 116 de 116.
- **Medidas:** contra las DLL ya compiladas de r1181, sin escribir fuentes.
- **Historial:** el test va antes que la implementación, con fallo de aserción, y la limpieza va aparte. El commit de implementación corrige además el terreno de un test (`TooShort.cs`): ahora cae desde antes del extremo, y es correcto.
- **No repetido:** rápidas enteras, lentas ni SimCli. Los de la ficha son de este código, pero hay que pasarlos otra vez tras los arreglos.

## Para la principal
- La ficha debe corregir las «unas 380» líneas, añadir el sexto archivo y ampliar la decisión 2 con los tramos del mismo plano.
- **Para el usuario, no es hallazgo:** cuando el «necesita» es 0, el texto sigue diciendo «alárgalo», aunque ninguna longitud sirva. Lo piden así CA-H042c-3 y CA-H042c-4. Recomiendo un texto propio para ese caso.

## Repaso de los arreglos (sesión `r1186-repaso-042c`, 2026-12-30)
Solo lectura, commits `17fa66303`..`08aee6ff0` (refactor, test, arreglo y ficha).

| Hallazgo | Estado | Por qué |
|---|---|---|
| 1, talud | Cerrado | `ShortAccess.Naming` exige que el último paso vaya hacia el mismo lado que la rampa, medido en el perfil. Tests en los dos sentidos del trazo, también con rampa que sube, y la propiedad del «necesita». |
| 2, tramos del plano | Cerrado | `IsShared` compara `RoadStop.Identity` con todas las paradas del plano. Tests con el orden de tramos cambiado, en T y en cruce. |
| 3, tamaño del archivo | Cerrado | `ShortAccess.cs` existe; `RoadPlanElevation.cs` queda en 322 líneas. |

- **El refactor (`17fa66303`) no cambia comportamiento** (por lectura): mismas condiciones y mismo cálculo. La longitud llega ahora de la última parada, que es el último vértice del eje.
- **Orden:** refactor, test y arreglo, en commits separados. La ficha recoge los 6 archivos y la decisión 2 ampliada.
- **Tests** en r1181 (Debug): `FootbridgeAccessTests` y perfiles, 282 de 282. No repetidos: rápidas enteras, lentas y SimCli; los de la ficha son sobre `0f8dc3da9`, el último commit de código. Las lentas de `Session` y `SimCli` no se han pasado tras los arreglos: las cubre la batería de la principal.

### 4. Medio: con «necesita 0», el texto manda alargar un camino que no se arregla alargándolo
`src/Presentation/Tools/PlanMarkBuilder.cs`, `ReasonKeys`. La primera revisión lo dejó como nota para el usuario; pasa a hallazgo.

- **Causa:** el evaluador ya distingue el caso (segundo parámetro 0), pero la marca elige el texto solo por el código.
- **Escenario:** extremo a 1,00 m y suelo que baja al 30 %. Con 3 m dice «alárgalo»; el jugador lo alarga a 20 m y dice lo mismo. Los dos casos están en `Road_OverGroundThatFallsAsFastAsTheRamp_NeedsNoLengthThatWouldDo`.
- **Se puede dar en el juego** (por los datos, no probado jugando): la rampa baja como mucho a 15° (26,8 %) y el mapa admite laderas de hasta 20° (`max_natural_slope_deg`). Con un límite de pendiente más bajo puesto por el jugador basta una ladera más suave.
- **Por qué es medio:** es el mismo consejo falso de los hallazgos 1 y 2. No cambia qué es construible.
- **Arreglo:** en `MarkOfParts`, si el código es `access_too_short` y su segundo parámetro es 0, usar otra clave, `tools.reason.access_off_ground`. Textos propuestos, que valen para bajar y para subir:
  - es: «El camino no llega al suelo por aquí, por la pendiente del terreno: llévalo por otro lado»
  - en: «The road cannot meet the ground this way, the terrain is too steep: take it another way»
- **No decir que es imposible:** el 0 supone que el suelo sigue en línea recta, y la ladera puede suavizarse más allá.
- **Alcance:** `PlanMarkBuilder.cs` y los dos `tools.po`, ya en la lista de la ficha. La simulación, el código del motivo y el hash no cambian. CA-H042c-4 debe añadir el segundo texto.
- **Test antes** (Presentation): la marca con parámetros (3000, 0) da la clave nueva y con (3000, 3733) la de siempre; la clave nueva tiene texto en los dos idiomas.
- Cabe en la vía corta de arreglos pequeños: el repaso lo puede hacer la principal leyendo el diff.
