# Historia 034: Medir el agua en acequias de 0,2 a 1 m (gemela)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Estado**: Implementada
> **Capa**: Núcleo
> **Tipo**: Integración (medida; sin código de producción)
> **Estimación**: M
> **Rama**: sesion/r1144-medir-estrechas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1144: medida)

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
  - **NO CUMPLE: 5 de 120 casos, todos a 45°.** 0,2 × 0,2 llana al 5 %: 3,36 mm a 50 m con 35,5 mm de altura (límite 2 mm); con 4 veces más subpasos, 0,52. 0,2 × 1 al 80 %: 113 mm (llana) y 25 mm (0,003). 1 × 1 al 80 %: 133 mm (llana) y 61 mm (0,001). — `TheSheet_DoesNotTremble`; los 5, saltados en `TheSheetOfTheKnownFailures_…`.
- [ ] Caudal de régimen a 50, 100 y 150 m: el aporte ± 5 %. Un caso de pendiente 0 que llegue al tope de 12 h sin régimen es un fallo, no un caso omitido.
  - **NO CUMPLE: 6 de 120, todos al 80 %.** 0,2 × 1 llana 45°: +47 %; 1 × 1 45°: −35 % (llana), +19 % (0,001); a 0,02: 1 × 1 −15 % (0°) y −9 % (45°), 0,5 × 0,3 45° −9 %. Ningún caso llano llega al tope de 12 h (máximo 5 h). — `TheDischarge_IsTheInflow`.
- [x] Altura de régimen: a 50, 100 y 150 m, con todas las pendientes, ± 10 % de la curva de remanso con fondo y paredes, calculada desde la salida; `Skip` hasta la 036, anotando cuánto falla. El cálculo de la curva tiene su propio test: pendiente 0, 0,5 m y 0,03 m³/s: 0,29 ± 0,01 m con 100 m y 0,24 ± 0,01 con 50.
  - Curva de referencia con su test (`ChannelNarrowBackwaterTests`). Comparación **saltada hasta la 036** (`TheLevel_IsThatOfTheBackwaterCurve`); cuánto falla, en la tabla.
  CA-57 pide la curva de remanso (decisión del usuario, 2026-12-29): la fórmula de Manning sola no se cumple en 200 m aunque el modelo sea exacto (1 × 1 al 80 %: −21 % a 150 m).
- [ ] Llegada a 150 m (primer paso en que el caudal a 150 m alcanza la mitad del aporte): ± 15 % frente a la misma prueba con 8 veces más subpasos.
  - **NO CUMPLE: 28 de 120**, 26 de los 30 a 0,02 y 2 de 1 × 1 al 80 % a 0,003: llega hasta un 144 % tarde (1 × 1 a 0,02: 2,2 min frente a 0,9). Pasa con todos los anchos. — `TheWater_ArrivesAsWithMoreSubsteps`; la lista, en `ChannelNarrowFailures.Arrival`.
- [x] Balance de masa exacto a la unidad, 0 celdas negativas y mismo hash con 1 y 16 hilos (un caso por sección).
  - **Cumple** en los 120: descuadre 0, ninguna celda negativa; mismo estado con 1 y 16 hilos en las 5 secciones. — `TheMass_IsExact_…`, `TheWater_IsTheSameWithOneAndSixteenThreads`.
- [ ] Courant ≤ 1 en todas las caras con el N de la 010.
  - **NO CUMPLE: 61 de 120**, hasta 1,64 (tabla), casi todos al 80 % o a 45°. — `TheCourantNumber_IsUnderOne`; la lista, en `ChannelNarrowFailures.Courant`.
- [x] Pendiente 0,02 con 0,2 m: se anota si el tope de un cuarto del agua de la celda frena el caudal (dato; si el caudal baja más del 5 %, falla el segundo criterio).
  - **Dato: el tope de un cuarto actúa** (hasta en el 99 % de los movimientos, 0,2 × 1 al 5 % a 0°) **pero el caudal de régimen no baja** (peor, +1,7 %): sube la altura y retrasa la llegada. 0,2 × 0,2 al 25 % a 45°: 75 mm, y 42 mm con 4 veces más subpasos. — `ADitchOf20Cm_AtTwoInAHundred_LosesNoDischarge`.
- [ ] **GPU, en el valle** (tras la 012a; si no está, queda pendiente en esta ficha): con 200 m de acequia de 1 × 1 llena, el agua cuesta ≤ 4 ms por fotograma (`gpu_budget_ms_per_frame`).
  - **PENDIENTE**: la 012a está `Bloqueada (048)`.

## Si un criterio no se cumple
No se ajusta la tolerancia. Si 0,2 m falla en temblor o llegada, la sesión para: se propone subir el mínimo a 0,3 m y **decide el usuario**.

## Archivos
Producción: 0 (≤ 5).
Tests, en `tests/Simulation.Tests/Water/` (nombres pedidos por el prompt, en lugar de `DitchSizeTests.cs` y `BackwaterCurve.cs`): `ChannelNarrowTests.cs` y `ChannelNarrowShutTests.cs` (`Slow`), `ChannelNarrowDitch.cs` (montaje), `ChannelNarrowMatrix.cs`, `ChannelNarrowFailures.cs` (casos que no cumplen) y `ChannelNarrowBackwater.cs` (curva y su test).

## Fuera de alcance
- El roce de las paredes ([036](historia-036-roce-de-las-paredes.md)), la boca ([037](historia-037-la-boca-en-f1-y-en-la-gemela.md)), las uniones ([032](historia-032-uniones-de-acequias-con-agua.md)).

## Deuda
- El `Skip` de la altura se quita en la 036, que lo tiene como criterio.
- Los otros cuatro `Skip` (temblor, caudal, llegada, Courant) esperan la decisión de abajo: la historia que salga de ella los quita.

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 010.
- Desbloquea: 036.

## Evidencias
**Tipo**: Integración · **Exigido**: tabla de medidas y tests en verde. Sin implementación: se rompe el código a propósito (caudal de canal a la mitad; escalón de nivel de 5 mm) y se anota qué aserción cae. Las roturas no se dejan en ningún commit.
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ChannelNarrowBackwater`, con la curva solo como firma): 3 con error, `System.NotImplementedException` en `TheCurveOfAFlatDitch_IsThatOfTheStory` (50 y 100 m) y `TheCurveOfAFallingDitch_EndsAtTheUniformDepth`.
**Roturas** (hechas en el montaje del test, no en `src/`, y sin commit: el prompt prohíbe tocar `src/` `[PREGUNTA: aplicada la recomendada]`):
- Caudal medido del canal a la mitad: cae `TheDischarge_IsTheInflow` en las 5 secciones (`Q 0,15 L/s -> 0,075/0,074/0,074`).
- Altura redondeada a escalones de 5 mm: cae `TheSheet_DoesNotTremble` (0,5 × 0,5 S=0,001 45° 5 %: `swing mm 5/5/0`).

**Verde final** (2026-12-30, `ChannelNarrow*` en Release): 49 casos, 44 pasan, 5 saltados (altura y los cuatro «known failures»), 0 fallan; unos 7 min.

### Tabla de medidas (pasos de 2 s; cada fila, 0° y 45° y los tres caudales)
| Sección | Pendiente | Altura frente a la curva | Temblor máx. (mm) | Caudal, peor | Llegada, peor frente a ×8 | Courant máx. |
|---|---|---|---|---|---|---|
| 0,2 × 0,2 | 0 | -23 % a -4 % | 3,36 | -3,3 % | -5 % | 0,80 |
| 0,2 × 0,2 | 0,001 | -32 % a -12 % | 1,25 | +0,1 % | -1 % | 0,97 |
| 0,2 × 0,2 | 0,003 | -34 % a -18 % | 0,90 | +0,1 % | +0 % | 1,09 |
| 0,2 × 0,2 | 0,02 | -93 % a +12 % | 0,70 | +1,7 % | +124 % | 1,31 |
| 0,2 × 1 | 0 | -47 % a -19 % | 113,30 | +47,4 % | +2 % | 1,25 |
| 0,2 × 1 | 0,001 | -48 % a -20 % | 2,48 | -0,1 % | +0 % | 1,20 |
| 0,2 × 1 | 0,003 | -55 % a -24 % | 25,16 | +0,4 % | +10 % | 1,36 |
| 0,2 × 1 | 0,02 | -26 % a -3 % | 0,71 | +0,8 % | +127 % | 1,33 |
| 0,5 × 0,3 | 0 | -17 % a -6 % | 0,92 | -0,3 % | -1 % | 1,07 |
| 0,5 × 0,3 | 0,001 | -22 % a -7 % | 0,73 | -0,1 % | +0 % | 1,17 |
| 0,5 × 0,3 | 0,003 | -25 % a -11 % | 0,58 | +0,0 % | +2 % | 1,32 |
| 0,5 × 0,3 | 0,02 | -57 % a +28 % | 0,10 | -8,7 % | +112 % | 1,26 |
| 0,5 × 0,5 | 0 | -23 % a -8 % | 1,06 | -0,0 % | -1 % | 1,29 |
| 0,5 × 0,5 | 0,001 | -27 % a -9 % | 0,79 | +0,0 % | +2 % | 1,35 |
| 0,5 × 0,5 | 0,003 | -32 % a -12 % | 0,79 | -0,0 % | +3 % | 1,27 |
| 0,5 × 0,5 | 0,02 | -29 % a +25 % | 0,20 | -4,3 % | +123 % | 1,24 |
| 1 × 1 | 0 | -26 % a -8 % | 132,98 | -35,2 % | +3 % | 1,32 |
| 1 × 1 | 0,001 | -26 % a -8 % | 60,99 | +18,8 % | +0 % | 1,35 |
| 1 × 1 | 0,003 | -27 % a -10 % | 0,39 | -0,1 % | +109 % | 1,30 |
| 1 × 1 | 0,02 | +18 % a +55 % | 0,15 | -15,0 % | +144 % | 1,64 |

Altura, temblor y caudal: a 50, 100 y 150 m. «Fuera de la zanja»: rebosa en casos al 80 % a 0,02 (hasta 317 m³ en 2 h, 1 × 1), porque la altura llena la sección.

### Con 4 veces más subpasos (`TheFailuresWithMoreSubsteps_AreNoted`)
| Caso (45° salvo el indicado) | Temblor ×1 → ×4 (mm, a 50 m) | Lectura |
|---|---|---|
| 0,2 × 0,2 llana 5 % | 3,36 → 0,52 | son los subpasos |
| 0,2 × 1 S=0,003 80 % | 25 → 1,1 | son los subpasos |
| 0,2 × 1 llana 80 % | 113 → 98 (×16, medido una vez: 83) | no se va |
| 1 × 1 llana 80 % | 133 → 469 | **empeora** |
| 1 × 1 S=0,001 80 % | 61 → 339 | **empeora** |
| 0,5 × 0,3 S=0,02 80 % | 0,06 → 325 (a 150 m) | **aparece** al quitar el tope |
| 1 × 1 S=0,02 80 %, 0° | 0,06 → 8,8 (×16, medido una vez: 1.249) | **aparece** |

El Courant de todos baja de 1 con ×4. El tope de un cuarto frena el frente y, a la vez, amortigua oscilaciones: **subir subpasos solo no arregla el 80 %**.

### Con el paso de 60 s del mundo (llanas; `TheFlatDitchWithTheStepOfTheWorld_IsNoted`)
El aporte entra de golpe una vez por paso. **Las 30 tiemblan** (de 3 mm en 0,2 × 0,2 al 5 % a 279 mm en 1 × 1 al 80 %, a 50 m), Courant de 1,5 a 10,5, y rebosan los caudales grandes. No separa el golpe del paso: la toma real es continua y se mide con la boca (037).

### Decisiones propias
- **Pasos de 2 s** (los de `ChannelFidelityTests`) con los subpasos de `Plan`: con 60 s el aporte es un golpe que la acequia real no recibe `[PREGUNTA: aplicada la recomendada]`.
- Terreno que solo cae a lo largo del trazo; a 45°, escalera de caras de 141 cm. Salida libre en la última celda.
- Altura: media de las superficies de las dos celdas sobre el fondo de la cara (punto medio de la oscilación). Temblor: máximo menos mínimo en todos los subpasos de los 300 últimos pasos. Caudal: media de los 300 últimos pasos, al final de cada paso.
- Courant: en cada subpaso de todo el recorrido, con la altura de antes del subpaso.
- Curva de remanso sin término advectivo (el esquema no lo tiene), desde el calado crítico en la salida.

### `[PREGUNTA]` para el usuario: ¿sube el mínimo a 0,3 m?
La ficha lo propone si 0,2 m falla en temblor o llegada, y **falla en los dos**. **Recomendada (no aplicada: decide el usuario): no subirlo.** La llegada tarde y el temblor al 80 % salen igual con 0,5 y 1 m; lo único propio de 0,2 × 0,2 es un temblor de 3,4 mm (límite 2) a 45° con 0,15 L/s, que desaparece con más subpasos; y 0,3 m no está medido. En su lugar: una historia sobre subpasos y tope de un cuarto en las caras de canal (con la escalera de 45°), antes de dar por buena la 036, y volver a pasar estos tests.

**Sesión sin comprobar**: GPU (arriba).

## Revisión de código
Pendiente: la principal (rama de solo tests).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
