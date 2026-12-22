# Historia 077: Dónde van los nodos de un trazo con curvas (geometría)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (diseñada por r588; pendiente de P1-P3 del informe, de `qa-tester` por ser núcleo y de /story-readiness)
> **Capa**: Núcleo (`Simulation.Geometry`, sin Godot)
> **Tipo**: Lógica
> **Estimación**: M (Opus)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: decisión del usuario del 2026-12-21 (C1 de `production/informes/cambios-de-diseno/impacto-2026-12-21-curvas-automaticas-y-union-de-extremos.md`, con los puntos 2 a 5 de su revisión técnica y P8/P9 resueltas). Hoy `StraightStroke.Round` (`src/Simulation/Geometry/StraightStroke.cs:46`) devuelve un solo `Stroke` por lado del trazo y el plano lo manda como un único tramo: los arcos no tienen nodos. Esta historia es la función pura que dice dónde se parte un `Stroke` canónico; no cambia nada de lo que hoy se construye (nadie la llama hasta la 079).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11, «Cada clic añade un nodo…» (`especificacion.md:249`); `pruebas.md` CU-05 (fila «Nodos de la curva generada») y CU-11 (fila «El mismo lazo»).
**Requisitos**: TR-cam-008, TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 «D3, nodos de curva» (cuerda en enteros `c² < s²`, punto medio del arco, recto corto fundido, los nodos van en el trazo que lleva el comando) y D2 (decisiones discretas en enteros, puntos derivados con `GeoRound`).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Diseño
Una función pública nueva, nombre provisional `StrokeNodes.Split(Stroke trazo, int separacionMm, CurveLimits limites)`, devuelve la lista ordenada de `Stroke` (uno por tramo entre dos nodos) cuya unión es el trazo de entrada. Vale para cualquier trazo canónico: el recto ya redondeado (039), el del modo curva (050/051) y el ajustado del libre (P9: también curva y libre). Reglas, todas con enteros (`long`/`Int128`), `s = separacion_nodos_min_m`:
1. **Candidatos.** Los extremos del trazo son nodos siempre. Todo punto interior donde empieza o acaba un arco es candidato a nodo.
2. **Cuerda corta.** Si la cuerda de un arco cumple `c² < s²`, sus dos extremos dejan de ser candidatos y el candidato es el **punto medio del arco**: el arco se parte en dos mitades (primitivas nuevas con el punto medio redondeado con `GeoRound` y la flecha de cada mitad redondeada hacia la recta, para que ninguna mitad baje del radio mínimo). Con `c² = s²` exacto hay dos nodos.
3. **Recto corto fundido (regla única).** Un candidato generado que queda a menos de `s` (distancia recta, `d² < s²`) del candidato o nodo vecino a lo largo del trazo no se coloca. Si el vecino es un extremo del trazo (un nodo de clic), solo se quita el generado; si los dos son generados (recto corto entre dos curvas), se quitan los dos `[PREGUNTA P2: aplicada la recomendada — lectura literal de «no lleva nodo propio»; las dos curvas y su recto quedan en un mismo tramo]`. Se decide sobre el conjunto de candidatos de una vez (no en orden de recorrido), para que un trazo y su inverso den los mismos nodos.
4. **Quiebro sin arco.** Un punto entre dos rectas que `StraightStroke.Classify` da como `Kink` o `TooSharp` nunca es punto de corte: debe seguir dentro de un tramo para que el evaluador lo rechace (`min_radius`, `junction_angle`; CA-H039-3 y 4).
5. **Clics que siguen en el eje** (alineados o de giro suave, `Aligned`/`Gentle`): son nodos `[PREGUNTA P1: aplicada la recomendada — la regla 11 dice «cada clic añade un nodo»; hoy no lo son]`. Cuentan como nodos de clic en la regla 3.

Ejemplos con el camino de tierra de `data/` (radio 3 m, `s` = 2 m): quiebro de 90° → cuerda ≈ 4,24 m, dos nodos; 45° → ≈ 2,30 m, dos nodos; 30° → ≈ 1,55 m, un nodo en el punto medio; 20° → ≈ 1,04 m, un nodo. La frontera está en un desvío de ≈ 38,9°. Los tests leen los valores de `data/`, no los escriben.

## Criterios de aceptación
- [ ] CA-H077-1 (CU-05): con un quiebro de 90° y con uno de 45° redondeados por `StraightStroke.Round`, `Split` da tres tramos (recta, arco, recta); los puntos de corte son exactamente el inicio y el fin del arco y la concatenación de los tramos tiene los mismos puntos y primitivas que la entrada.
- [ ] CA-H077-2 (CU-05, cuerda corta): con un quiebro de 30° da dos tramos que se unen en el punto medio del arco. El punto medio dista ≤ 1 mm del arco original, cada mitad cumple `ArcRadius.IsAtLeast` con el radio mínimo, y el eje muestreado de las dos mitades no se aparta del original más de `tolerancia_geometrica_m` + 1 mm. Frontera en enteros: un arco con `c² = s²` da dos nodos; con `c² = s² − 1`, uno.
- [ ] CA-H077-3 (recto corto junto a un nodo de clic): con el inicio del arco a `s − 1` mm del extremo del trazo, ese inicio no es nodo y el primer tramo es recta + arco; a `s` mm exactos sí lo es.
- [ ] CA-H077-4 (recto corto entre dos curvas): dos arcos de cuerda ≥ `s` con `s − 1` mm de recta entre ellos quedan en un solo tramo (arco, recta, arco) entre el inicio del primero y el fin del segundo; con `s` mm, cinco tramos. Dos arcos que se tocan (recta de 0 mm) comparten un único nodo.
- [ ] CA-H077-5 (simetría): para 400 trazos generados con semilla fija (rejilla y ángulos de `StraightStrokeTests.GridStrokes…`), los nodos de `Split(trazo)` y los de `Split(inverso)` son los mismos puntos.
- [ ] CA-H077-6 (lo que no se parte): un quiebro sin arco (`Kink` sin sitio, `TooSharp`) queda dentro de un tramo; un trazo de una sola primitiva vuelve tal cual; puntos repetidos o un trazo de longitud 0 no lanzan (I1).
- [ ] CA-H077-7 (P1): un clic alineado y uno de giro suave son nodo; el generado que quede a menos de `s` de ellos se quita.
- [ ] CA-H077-8 (propiedad, misma semilla): en cada trazo, dos nodos consecutivos distan ≥ `s`, salvo cuando los dos son nodos de clic; ningún arco de salida baja del radio mínimo; ninguna recta de salida queda marcada como ajustada.
- [ ] CA-H077-9 (**vectores dorados**, ADR-0016 criterio 3): un archivo de test con entradas fijas (90°, 45°, 30° y 20° con radio 3 m; recto corto a los dos lados de la frontera; dos curvas seguidas) y, por cada una, los puntos y flechas exactos de salida en milímetros. Se generan una vez, se revisan a mano contra los ejemplos de arriba y no se regeneran sin decirlo en la ficha.
- [ ] CA-H077-10: sin trascendentes ni `float`; el test de arquitectura de `Simulation.Geometry` sigue en verde; `tools/comprobar-premisas.ps1` sin hallazgos.

## Archivos
Producción: 2, contados contra `main` `ca494cb0`. Tests: `tests/Simulation.Tests/Geometry/StrokeNodesTests.cs` y `StrokeNodesGoldenVectors.cs` (nuevos).
- src/Simulation/Geometry/StrokeNodes.cs (nuevo: candidatos, cuerda corta, regla del recto corto)
- src/Simulation/Geometry/ArcSampling.cs (punto medio de un arco y flecha de cada mitad como función con nombre; hoy el punto medio solo existe dentro del muestreo). Al tocarlo se cumple el disparador de **TD-155** (S, mismo archivo y `Stroke.cs`): se paga en un commit `refactor` aparte si cabe, o se dice en el informe.

`StraightStroke.cs` no se toca: `Classify` ya es pública.

## Fuera de alcance
Que el plano mande esos tramos (079); lo que la red y las piezas hacen con un nodo de dos ramas (078); la esquina interior recta (pregunta 19 de la especificación); la Acequia (pregunta 20: solo caminos); los nodos generados cerca de un nodo de la red (P3, en la 079).

## Qué cambia en el hash, la huella, los vectores y el soak
- **Hash de la partida y soak**: nada. Función nueva sin llamadores; nada se monta en la raíz. Basta el punto del día 1 12:00 (`b8dd4e089ab7259d`).
- **Huella de `BuildRoad`/`MoveNode`**: nada todavía.
- **Vectores dorados**: los nuevos de CA-H077-9. Los de `ArcSamplingTests` y `StrokeFittingTests` no cambian (se comprueba en el verde final).

## Dependencias
- Depende de: 039 (integrada), geometría 003 y 004 (Hechas).
- Desbloquea: 078 y 079.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No se monta en la raíz: punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
