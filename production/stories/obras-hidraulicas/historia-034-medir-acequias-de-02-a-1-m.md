# Historia 034: Medir el agua en acequias de 0,2 a 1 m (gemela)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Núcleo
> **Tipo**: Integración (medida; sin código de producción)
> **Estimación**: M
> **Rama**: sesion/r1144-medir-estrechas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1144: medida; repetida tras la revisión r1146, con el aporte repartido)

## Contexto
**Origen**: el usuario quiere acequias de 0,2 a 1 m de ancho y de hondo (2026-12-29). Por debajo de 0,5 m no hay ninguna medida. Se mide con el código real antes de cambiar nada más; los criterios se fijan aquí, antes de medir. Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §4 y «Aplicación y correcciones».
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2, 3 y 9.
**Pruebas**: CA-55 y CA-57.
**Requisitos**: TR-agua-012, TR-agua-015.
**ADR**: ADR-0020 (aprobado), D1, D4 y nota del 2026-12-29; ADR-0001 (aprobado), D4 y D7.
**Ensamblados**: tests de Simulation · **APIs de Godot**: las del arnés, solo en la última medida

### Qué hay hoy (leído en el código)
- `ChannelTestSolver` y `ChannelFidelityTests` montan una acequia con cualquier ancho y hondo; las referencias son las de S-7c (0,5 m).
- `ChannelFlux` y `SurfaceFlux.Inertial` no cuentan las paredes: la altura saldrá baja. Es el fallo que arregla la 036.
- Con pendiente 0, lo que mueve el agua es la inclinación de su superficie. En una de 0,2 m, un escalón de nivel son 0,25 mm (0,35 mm a 45°).

## Montaje
Secciones 0,2 × 0,2, 0,2 × 1, 0,5 × 0,3, 0,5 × 0,5 y 1 × 1 m; pendientes 0, 0,001, 0,003 y 0,02; a 0° y 45°; 200 m, seca al empezar, aporte en la cabecera y salida libre al final. Caudales del 5, 25 y 80 % de la sección llena. Con pendiente, la sección llena es la de Manning con paredes; **con pendiente 0, el mayor caudal que cabe en 200 m**: 3,1, 45, 23, 56 y 493 L/s `[cálculo]`. Subpasos, los del planificador de la 010.
Duración: 2 h con pendiente. Con pendiente 0, hasta que el caudal a 150 m cambie menos del 1 % en 30 min, con tope de 12 h (la de 0,2 × 0,2 al 5 % tarda 2–3 h solo en llenarse).

## Criterios de aceptación
- [x] (revisión de la 010) Acequia cerrada de 60 caras de 1,41 m, 1 m de ancho, 1,2 m de hondo y 1 m de agua: Courant ≤ 1 en 120 pasos y 0 unidades fuera de la zanja. Anotar también el caso de un aporte grande de golpe en la cabecera (llegó a Courant 3,9 sin el factor).
  - **Cumple la acequia cerrada**: Courant 0,68 (llana) y 0,80 (caída de 2 mm por cara), 0 L fuera. **El aporte de golpe (anotado)**: 0,06 m³/s una vez cada 60 s → Courant 3,73 (llana) y 5,47, con 7,2 y 9,9 m³ fuera. — `AShutDitch_…`, `ABigGushAtTheHead_IsNoted`.
Cada criterio es un test con sus casos; el informe da la medida de todos, cumplan o no.
- [ ] **Temblor en llano, lo primero** (es el caso por defecto): en los 300 últimos pasos, la superficie a 50, 100 y 150 m se mueve ≤ 2 mm o ≤ 5 % de la altura, lo mayor.
  - **NO CUMPLEN 2 de 120, los dos a 45°.** 0,2 × 0,2 llana al 5 %: 2,7 mm a 50 m con 34 mm de altura (límite 2 mm); con ×4 subpasos, 0,35. 1 × 1 a 0,003 al 80 %: 32 mm; con el doble de subpasos, 0,4. — `TheSheet_DoesNotTremble`; los 2, saltados en `TheSheetOfTheKnownFailures_…`.
- [ ] Caudal de régimen a 50, 100 y 150 m: el aporte ± 5 %. Un caso de pendiente 0 que llegue al tope de 12 h sin régimen es un fallo, no un caso omitido.
  - **NO CUMPLEN 7 de 120.** Seis desbordan, todos al 80 % a 0,02: 0,5 × 0,3 (−4 % a 0°, −9 % a 45°), 0,5 × 0,5 (0 % y −4 %) y 1 × 1 (−14 % y −15 %, hasta 300 m³ fuera). El séptimo, 0,2 × 0,2 llana al 5 % a 45°, −10 %: no se asienta. El test exige también que **no quede agua fuera de la zanja** al final de ningún paso. Ningún caso llano llega al tope de 12 h (máximo 5 h). — `TheDischarge_IsTheInflow`.
- [x] Altura de régimen: a 50, 100 y 150 m, con todas las pendientes, ± 10 % de la curva de remanso con fondo y paredes, calculada desde la salida; `Skip` hasta la 036, anotando cuánto falla. El cálculo de la curva tiene su propio test: pendiente 0, 0,5 m y 0,03 m³/s: 0,29 ± 0,01 m con 100 m y 0,24 ± 0,01 con 50.
  - Curva de referencia con su test (`ChannelNarrowBackwaterTests`). **Cumplen 31 de 120**, en verde en `TheLevel_IsThatOfTheBackwaterCurve`; los otros 89, saltados: 67 por debajo de 0,02 hasta la 036 y 22 a 0,02 hasta la 050. Cuánto falla, en la tabla.
  CA-57 pide la curva de remanso (decisión del usuario, 2026-12-29): la fórmula de Manning sola no se cumple en 200 m aunque el modelo sea exacto (1 × 1 al 80 %: −21 % a 150 m).
- [ ] Llegada a 150 m (primer paso en que el caudal a 150 m alcanza la mitad del aporte): ± 15 % frente a la misma prueba con 8 veces más subpasos.
  - **NO CUMPLEN 28 de 120**: 25 de los 30 a 0,02 y 3 al 80 % a 0,003 (0,2 × 1 a 45° y 1 × 1 a 0° y 45°). Hasta un 126 % tarde (1 × 1 a 0,02, 25 %, 45°: 2,9 min frente a 1,3), con todos los anchos. — `TheWater_ArrivesAsWithMoreSubsteps`; la lista, en `ChannelNarrowFailures.Arrival`.
- [x] Balance de masa exacto a la unidad, 0 celdas negativas y mismo hash con 1 y 16 hilos (un caso por sección).
  - **Cumple** en los 120: descuadre 0, ninguna celda negativa; mismo estado con 1 y 16 hilos en las 5 secciones. — `TheMass_IsExact_…`, `TheWater_IsTheSameWithOneAndSixteenThreads`.
- [ ] Courant ≤ 1 en todas las caras con el N de la 010.
  - **NO CUMPLEN 44 de 120**, hasta 2,87 (1 × 1 a 0,02, 80 %, 45°), en la cabecera (según la revisión r1148, en 2 casos llega a la segunda cara) y en los 10 primeros segundos: la zanja está seca y el planificador cuenta con la altura del paso anterior. **Desde entonces, los 120 cumplen en todas las caras** (`TheCourantNumber_OnceTheHeadIsWet_IsUnderOne`). — `TheCourantNumber_IsUnderOne`; la lista, en `ChannelNarrowFailures.Courant`.
- [x] Pendiente 0,02 con 0,2 m: se anota si el tope de un cuarto del agua de la celda frena el caudal (dato; si el caudal baja más del 5 %, falla el segundo criterio).
  - **Dato: el tope de un cuarto actúa** (hasta en el 100 % de los movimientos en 0,2 × 1 y el 88 % en 0,2 × 0,2) **pero el caudal de régimen no baja** (peor, ±0,1 %) ni desborda: sube la altura (hasta +31 % sobre la curva) y retrasa la llegada. — `ADitchOf20Cm_AtTwoInAHundred_LosesNoDischarge`.
- [ ] **GPU, en el valle** (tras la 012a; si no está, queda pendiente en esta ficha): con 200 m de acequia de 1 × 1 llena, el agua cuesta ≤ 4 ms por fotograma (`gpu_budget_ms_per_frame`).
  - **PENDIENTE**: la 012a está `Bloqueada (048)`.

## Si un criterio no se cumple
No se ajusta la tolerancia. Si 0,2 m falla en temblor o llegada, la sesión para: se propone subir el mínimo a 0,3 m y **decide el usuario**.

## Archivos
Producción: 0 (≤ 5).
Tests, en `tests/Simulation.Tests/Water/` (nombres pedidos por el prompt, en lugar de `DitchSizeTests.cs` y `BackwaterCurve.cs`): `ChannelNarrowTests.cs` y `ChannelNarrowShutTests.cs` (`Slow`), `ChannelNarrowDitch.cs` (montaje), `ChannelNarrowDitchTests.cs` (el montaje mide bien la altura), `ChannelNarrowMatrix.cs`, `ChannelNarrowFailures.cs` (casos que no cumplen) y `ChannelNarrowBackwater.cs` (curva y su test).

## Fuera de alcance
- El roce de las paredes ([036](historia-036-roce-de-las-paredes.md)), la boca ([037](historia-037-la-boca-en-f1-y-en-la-gemela.md)), las uniones ([032](historia-032-uniones-de-acequias-con-agua.md)).

## Deuda
Los casos saltados tienen destino. `TheKnownFailures_StillFail` falla en cuanto uno pasa: así se sabe cuándo sacarlo de su lista.

| Lista | Casos | Quién los quita |
|---|---|---|
| Altura, por debajo de 0,02 | 67 | 036 |
| Altura a 0,02 | 22 | 050 |
| Llegada | 28 (25 a 0,02; 3 a 0,003) | 050 |
| Caudal, los que desbordan a 0,02 | 6 | 050 |
| Temblor, 1 × 1 a 0,003, 80 %, 45° | 1 | 050 (el tope frena un tercio de las caras) |
| Temblor y caudal, 0,2 × 0,2 llana, 5 %, 45° | 1 | 036 (según la revisión, con paredes no tiembla ninguno) |
| Courant, 10 primeros segundos | 44 | 037, con la boca real |

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 010.
- Desbloquea: 036.

## Evidencias
**Tipo**: Integración · **Exigido**: tabla de medidas y tests en verde. Sin implementación: se rompe el código a propósito (caudal de canal a la mitad; escalón de nivel de 5 mm) y se anota qué aserción cae. Las roturas no se dejan en ningún commit.
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ChannelNarrowBackwater`, con la curva solo como firma): 3 con error, `System.NotImplementedException` en `TheCurveOfAFlatDitch_IsThatOfTheStory` (50 y 100 m) y `TheCurveOfAFallingDitch_EndsAtTheUniformDepth`.
**Fallo inicial de los arreglos de la revisión** (`ChannelNarrowDitchTests`, 5 cm de agua en toda la zanja): 3 de 4 con `Assert.InRange() Failure`, rango 0,0495–0,0505 y valor 0,030 (0,02 a 0°), 0,0359 (0,02 a 45°) y 0,047 (0,003).
**Roturas** (hechas en el montaje del test, no en `src/`, y sin commit: el prompt prohíbe tocar `src/` `[PREGUNTA: aplicada la recomendada]`):
- Caudal medido del canal a la mitad: cae `TheDischarge_IsTheInflow` (`Q 0,15 L/s -> 0,075/0,075/0,075`).
- Altura redondeada a escalones de 5 mm: cae `TheSheet_DoesNotTremble` (0,5 × 0,3 llana, 45°, 25 %: `swing mm 0/0/5`).
- Un caso que cumple, añadido a la lista de temblor: cae `TheKnownFailures_StillFail` (`Tremor: out of the list, they pass: 0,2x0,2 S=0 0deg 80%`).

**Fallo inicial del primer paso** (repaso r1148; `TheCourantNumber_IsMeasuredFromTheFirstStep`, 1 × 1 a 0,02, 45°, 80 %): `Assert.InRange() Failure`, rango 2,8–2,95 y valor 1,08.

**Verde final** (2026-12-30, `ChannelNarrow*` en Release): 70 casos, 65 pasan, 5 saltados (los «known failures»), 0 fallan; unos 5 min.

### Tabla de medidas (pasos de 2 s, aporte en cada subpaso; cada fila, 0° y 45° y los tres caudales)
| Sección | Pendiente | Altura frente a la curva | Temblor máx. (mm) | Caudal, peor | Fuera, máx. (m³) | Llegada, peor frente a ×8 | Courant máx. (10 primeros s) |
|---|---|---|---|---|---|---|---|
| 0,2 × 0,2 | 0 | −23 % a −8 % | **2,66** | **−9,8 %** | 0 | −4 % | 0,80 |
| 0,2 × 0,2 | 0,001 | −31 % a −8 % | 1,07 | 0,0 % | 0 | 0 % | 0,90 |
| 0,2 × 0,2 | 0,003 | −33 % a −7 % | 1,07 | 0,0 % | 0 | 0 % | 0,99 |
| 0,2 × 0,2 | 0,02 | −8 % a +31 % | 0,75 | +0,1 % | 0 | **+107 %** | 1,06 |
| 0,2 × 1 | 0 | −45 % a −19 % | 2,66 | 0,0 % | 0 | −1 % | 1,30 |
| 0,2 × 1 | 0,001 | −47 % a −19 % | 2,49 | 0,0 % | 0 | −1 % | 1,20 |
| 0,2 × 1 | 0,003 | −54 % a −21 % | 1,26 | 0,0 % | 0 | **+18 %** | 1,49 |
| 0,2 × 1 | 0,02 | −24 % a +13 % | 0,54 | +0,1 % | 0 | **+118 %** | 2,25 |
| 0,5 × 0,3 | 0 | −17 % a −6 % | 0,86 | −0,3 % | 0 | −2 % | 0,98 |
| 0,5 × 0,3 | 0,001 | −22 % a −5 % | 0,64 | 0,0 % | 0 | 0 % | 1,06 |
| 0,5 × 0,3 | 0,003 | −24 % a −5 % | 0,64 | 0,0 % | 0 | +4 % | 1,23 |
| 0,5 × 0,3 | 0,02 | −6 % a +46 % | 0,10 | **−8,6 %** | **81** | **+112 %** | 1,50 |
| 0,5 × 0,5 | 0 | −23 % a −8 % | 1,34 | 0,0 % | 0 | −1 % | 1,18 |
| 0,5 × 0,5 | 0,001 | −27 % a −8 % | 0,64 | 0,0 % | 0 | 0 % | 1,07 |
| 0,5 × 0,5 | 0,003 | −31 % a −8 % | 0,79 | 0,0 % | 0 | +3 % | 1,33 |
| 0,5 × 0,5 | 0,02 | +5 % a +50 % | 0,07 | −4,2 % | **76** | **+110 %** | 1,89 |
| 1 × 1 | 0 | −21 % a −8 % | 0,59 | 0,0 % | 0 | −1 % | 1,80 |
| 1 × 1 | 0,001 | −22 % a −7 % | 0,67 | 0,0 % | 0 | −1 % | 1,71 |
| 1 × 1 | 0,003 | −25 % a −8 % | **31,86** | +0,1 % | 0 | **+65 %** | 2,17 |
| 1 × 1 | 0,02 | +24 % a +59 % | 0,10 | **−15,3 %** | **300** | **+126 %** | 2,87 |

Altura, temblor y caudal: a 50, 100 y 150 m. En negrita, lo que incumple (la altura y el Courant, sin marcar). El límite de temblor es el mayor de 2 mm y el 5 % de la altura: 0,2 × 1 llana cumple con 2,66.

### Los dos casos que aún tiemblan
- **1 × 1 a 0,003, 80 %, 45°**: el tope de un cuarto frena un tercio de las caras de forma irregular. Con el doble de subpasos tiembla 0,4 mm.
- **0,2 × 0,2 llana, 5 %, 45°**: aquí el tope no actúa. Con los 2 subpasos mínimos (1 s cada uno), el caudal vaga entre 133 y 165 mL/s (aporte, 150) aunque se alargue a 12 h; la parada a las 3,5 h lo pilla en −10 %. Con ×4 se queda en 150,0.

### Con 4 veces más subpasos (los 120, medido una vez; `TheFailuresWithMoreSubsteps_AreNoted` repite los que fallan en temblor o caudal)
Courant ≤ 0,43 sin contar el primer paso (que va con los subpasos mínimos, sin multiplicar), y todos los casos por debajo de 0,02 cumplen temblor y caudal. **A 0,02, sin paredes, tiemblan de 132 a 880 mm 13 de los 30** (al 25 y 80 %) y rebosan 13: el tope frena el frente y a la vez amortigua esas ondas. La 050 va por eso después de la 036.

### Con el paso de 60 s del mundo (llanas; `TheFlatDitchWithTheStepOfTheWorld_IsNoted`)
Con el aporte repartido, **ninguna de las 30 tiembla** y el caudal queda a ≤ 0,1 %. Sí rebosan 18 al llenarse en seco, 15 de ellas menos de 0,6 m³ y hasta 9 m³ en 1 × 1 al 80 %: el planificador parte de 2 subpasos de 30 s. Es el llenado en seco de OH12, que se mide con la boca (037).

### El aporte de golpe (anotado; `AGushEveryStep_IsNoted`)
Si el aporte de cada paso de 2 s entra entero al empezar, tiemblan estos cinco casos a 45°, y es cosa del montaje: 0,2 × 0,2 llana 5 %, 3,4 mm; 0,2 × 1 al 80 %, 113 (llana) y 25 (0,003); 1 × 1 al 80 %, 133 (llana) y 61 (0,001). Repartido, los cuatro últimos cumplen. Ninguna toma real vierte así.

### Decisiones propias
- **Pasos de 2 s** (los de `ChannelFidelityTests`) con los subpasos de `Plan` `[PREGUNTA: aplicada la recomendada]`. El aporte se reparte entre los subpasos, como entrará por una boca.
- Terreno que solo cae a lo largo del trazo; a 45°, escalera de caras de 141 cm. Salida libre en la última celda.
- Altura: media de las dos celdas de la cara, cada una sobre el fondo de su propia zanja (punto medio de la oscilación). Temblor: máximo menos mínimo en todos los subpasos de los 300 últimos pasos (10 min; con pasos de 60 s, los mismos 10 min). Caudal: media de todos los subpasos de esa ventana.
- Courant: en cada subpaso de todo el recorrido, desde el primero, con la altura de antes del subpaso. Para eso la zanja se pone antes, en un paso 0 sin agua.
- Curva de remanso sin término advectivo (el esquema no lo tiene), desde el calado crítico en la salida.

### `[PREGUNTA]` para el usuario: ¿sube el mínimo a 0,3 m?
La ficha lo propone si 0,2 m falla en temblor o llegada, y **falla en los dos**. **Recomendada (no aplicada: decide el usuario): no subirlo.**
- **Llegada**: llega tarde a 0,02 con todos los anchos, también 0,5 y 1 m. Subir el mínimo no lo arregla; lo arregla la 050.
- **Temblor**: 1 caso de 48 con 0,2 m, 2,7 mm (límite 2) con 0,15 L/s en llano a 45°. Se va con más subpasos y, según la revisión, con las paredes de la 036.
- **A favor de 0,2 m**: a 0,02 ni pierde caudal ni desborda, al contrario que 0,5 y 1 m. Y 0,3 m no está medido.
- Si tras la 036 ese caso sigue temblando, se vuelve a preguntar.

**Sesión sin comprobar**: GPU (arriba).

## Revisión de código
Revisión independiente r1146 (`production/informes/revisiones/previa-r1144-medir-estrechas.md`, en `main`): CON DEFECTOS, 6 hallazgos, los 6 corregidos en esta rama. Falta el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
