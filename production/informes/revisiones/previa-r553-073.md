# Revisión previa: sesion/r553-073 (historia 073, la rampa se mide también en los bordes)

> **Revisor**: r554-previa-073 (solo lectura, Opus) · **Fecha**: 2026-12-21
> **Diff**: `main...sesion/r553-073`, 3 commits (`e221476b` test → `4670c308` feat → `9017dc51` docs)

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Rama sesion/r553-073`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r553-073`: EXACTA TD-494 (`RoadPlanRamps.cs`, la paga la 072, ya integrada); 9 CARPETA sin disparador cumplido por este cambio (TD-481 no se toca: `StationAt` solo busca dentro de la pieza de la rampa).
- Último registro de `production/informes/baterias/` es del 2026-12-16, anterior al código: vale la batería rápida de la sesión (Verde final de la ficha). No se ha ejecutado `dotnet`.

## Comprobado sin defecto
- **2 archivos de producción**: `RoadPlanRamps.cs` y `RoadPlanEvaluator.cs` (solo pasa `WidthMm`). Tests: `RoadPlanRampSlopeTests.cs`. `FixedGradeProfileTests.cs` no cambia en el diff.
- **TDD**: el commit `test` invierte `TooSteep_APlatformTiltedAcross_IsReadOnTheAxisOnly` y añade la frontera del borde; la firma `RampLimits.WidthMm` va con él solo para compilar. Fallo inicial por aserción (`Expected: [(3000, 11000)] Actual: []`) en los dos casos que deben fallar. CA-H073-1 a -5 tienen test o comprobación citada.
- **Geometría**: `AxisStation.Beside` desplaza `(−dz, dx)·offset/run`, la perpendicular de la cuerda; ±`WidthMm/2` da los dos bordes (`RoadPlanRamps.cs:200-205`, `:157`). El nivel del borde lo da `Over` con el punto desplazado y la misma distancia a lo largo, igual que `RoadPlanSurface.Strip` pone cada celda (plano en el punto y la distancia más cercana del eje).
- **Cifras del caso de la 072, sacadas de la aritmética**: `RiseSouthPpm = 267 950`, borde a z = −2 000 → `267 950 × 2 000 / 100 000 = 5 359` décimas exactas (`PlatformPlane.HeightAt`). Eje 16 800 / 80 000 = 21 %; borde (16 800 + 5 359) / 80 000 = 27,7 % > 26,8 %. Frontera: perfil `4 × 5 360 − 5 359 = 16 081` → borde 21 440 en 4 celdas = 5 360 por celda, `(5 360 − 1)·10⁶ = 267 950 × 2 000 × 10`, no es mayor → pasa; +4 → 5 361 → se rechaza. Misma tolerancia de 1 décima por par que el eje (`RoundingUnits`, `:149`).
- **Sin inclinación transversal**: la frontera de la 072 (plataforma llana) pasa ahora con 4 m de anchura. El test de seis perfiles con plataforma inclinada a lo largo no es vacío (con ese plano, 0 y 12 000 salen sin fallos y 21 440, 21 444, 25 000 y −25 000 salen con fallos; cálculo del revisor), pero en un tramo por el eje x la igualdad es trivial: los bordes tienen las mismas alturas. En un tramo diagonal el redondeo de `Beside` puede mover un borde ±1 décima y cambiar el resultado justo en la frontera. Es físicamente correcto (el borde se mide de verdad) y no es un hallazgo; solo se anota que CA-H073-3 se cumple «a una décima».
- **Determinismo**: solo enteros (`Int128`, `Exact.Rounded`), sin `double`; las líneas en orden fijo (0, +, −) y `Any` no depende del orden para su resultado.
- **Coste acotado**: `SamplesOf` da `junction_ramp_m / 2 m + 1` = 5 muestras; ahora 15 lecturas del nivel por rampa, con la cuerda buscada una vez por muestra. Sin medir, pero acotado ×3 sobre la 072. Menudencia: `LinesOf` reserva un array por rampa; despreciable.
- **Pasarelas**: `RampFaultsOf` conserva su rama `IsFootbridge` (`RoadPlanEvaluator.cs:223-224`).
- **Sin números de diseño**: anchura del tramo, máximo y largo de la rampa salen de `data/` o del plano.
- **Ficha 072**: la `[PREGUNTA]` queda marcada «resuelta (2026-12-21)» con enlace a la 073 y al test invertido. **Ficha 073**: dice bien la consecuencia (planos antes construibles, hasta ~6,7 puntos con 4 m y 8 m) y la huella de `BuildRoad`/`MoveNode` (`ResultChanged` para órdenes grabadas antes; no hay ninguna en `tests/` ni en `data/`).

## Hallazgos

### m1 (menor) — La nota de curvas de la ficha no dice lo que puede fallar y su cota no está justificada
`historia-073-…md`, «Revisión de código», «Menor, aceptado». `RoadPlanRamps.cs:144-150` mide cada línea con la distancia **del eje** entre muestras. Eso es lo correcto en recta. En curva el borde interior es más corto: `(R − w)/R` del eje. Con `min_curve_radius_m: 3` (`data/logistics/roads/types.jsonc:12`) y un camino de 4 m (w = 2 m), el borde interior recorre 1/3 de lo que recorre el eje. Si la curva empieza dentro de los 3 + 8 m de un cruce, su pendiente real puede ser hasta ×3 la que se calcula, así que **se acepta en falso**. Eso pasa también con plataforma llana y ya pasaba en la 072 con solo el eje. Aparte, cerca de un vértice, el punto perpendicular a la cuerda del lado interior puede quedar más cerca de la cuerda vecina. Entonces `Over` lo lee con una distancia a lo largo distinta de la que `RoadPlanSurface.Strip` da a esa celda. El error es de unos `rampa × w·sin θ`: con θ = 30°, unas 2 700 décimas frente al límite de 5 360 por celda. Eso da **rechazos o aceptaciones falsas** en curvas cerradas. La bisectriz no lo arregla (el punto de esquina tiene la misma distancia a lo largo y alturas parecidas): lo que cuenta es la longitud del borde y la distancia más cercana. La ficha dice «la diferencia… debería ser pequeña frente a la celda de 2 m» sin medirlo, y no menciona la longitud del borde.
**Basta dejarlo anotado** (es la misma convención de pendiente por estaciones del eje que usa el perfil, y medir sobre la longitud del borde se sale del alcance de la 073), pero bien anotado. **Arreglo en la rama (solo texto de la ficha)**:
1. Sustituir la nota por el escenario y la cota de arriba (pendiente leída por estaciones del eje; en curvas de radio R el borde interior puede ir hasta `R/(R − w)` más empinado de lo medido; cerca de vértices cerrados, ± `rampa × w·sin θ`).
2. En «Para la principal», proponer la deuda EXACTA `RoadPlanRamps.cs` (`IsSteeper`, `AxisStation.Beside`). Consecuencia: rampa de unión en curva cerrada aceptada o rechazada en falso por el borde interior. Disparador: cuando se juegue o se pruebe un cruce con curva automática a menos de `junction_ramp_m` + corte, o cuando se pida medir la pendiente sobre la longitud del borde.

### Repaso de m1 (2026-12-21, commit `af0f2419`, solo la ficha 073): cerrado
- La nota «Menor, aceptado» pasa a «Límite conocido de la medición en curvas». Ya no dice «debería ser pequeña» sin medir. Deja claro que no es un defecto de la historia, que cumple la decisión del usuario en recta, y que sigue la misma convención de pendiente por estaciones del eje que el perfil.
- Las cifras coinciden con el código y con `data/` en `af0f2419`:
  - `min_curve_radius_m: 3` (`types.jsonc:12`), `max_slope_deg: 15` (`:11`) y `junction_ramp_m: 8` (`junctions.jsonc:19`).
  - Con R = 3 y w = 2, `R/(R − w)` da ×3.
  - En el vértice, `w·sin 30°` = 1 000 mm, y `1 000 × tan 15°` = 267,95 mm, es decir ≈ 2 680 décimas, frente al límite de 5 360 por celda de 2 m.
  - Los nombres citados existen: `IsSteeper` (`RoadPlanRamps.cs:139`), `Beside` (`:200`) y `Over` (`:68`).
- La deuda queda propuesta a la principal: EXACTA en `RoadPlanRamps.cs`, esfuerzo M. La escribe la principal.

## Resumen
Código correcto y bien probado en recta, que es el caso de la decisión del usuario. El único defecto era de documentación (m1) y quedó corregido en `af0f2419`.

Veredicto: APROBADA
Hallazgos abiertos: 0
