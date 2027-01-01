---
titulo: Revisión previa de r1303-045a
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-045-el-terreno-talla-acequias-estrechas.md
---
# Revisión previa: r1303-045a (obras 045a, datos del dibujo de las acequias estrechas)

> Primera revisión: `r1305-revision-045a`, independiente y de solo lectura, `c87cef11f`..`17cb9ab53`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal (2027-01-01, vía corta):** leído el diff de `src/` y `data/` de `sesion/r1303-045a` tras el arreglo: los tres hallazgos están corregidos (máximo 0,5 con su test, `Real`, ficha). `Content.TerrainView*` 178/178 según la sesión.

Los datos, el esquema y la migración funcionan, y el dibujo no cambia. Los tres hallazgos son menores y caben en la vía corta.

## Hallazgos
1. **[MENOR] El esquema admite un pie del talud que pasa del eje.**
   - **Dónde**: `data/game/terrain_view/terrain_view.schema.json:28`, `ditch_toe_inset_width_fraction` con máximo 1. El pie entra por los dos lados: con más de 0,5 los taludes se cruzan.
   - **Escenario** (calculado con la fórmula del prototipo, `ditch_profile`): un mod pone 1. En una acequia de 0,2 m el pie es mín(0,15; 0,2) = 0,15 m y el eje está a 0,1 m: el fondo se dibujaría un tercio del hondo más alto que el real. Hoy no se ve, porque nada lee el valor; se vería con la 045.
   - **Arreglo**: máximo 0,5 solo para el pie, con sus casos de test (0,5 vale; 0,51 no). El criterio de la ficha dice (0; 1]: hay que ajustarlo para el pie. El avance del rayo puede seguir en 1.
2. **[MENOR] `Fraction` lee también la pendiente, que no es una fracción.** `src/Content/DitchView.cs:34` y `:39`: `ditch_bank_slope_ratio` vale 2 y admite hasta 10. Arreglo: llamarla `Real`.
3. **[MENOR] La ficha dice que la 045 retira los parámetros actuales, y uno hace falta.** Tercer criterio de la 045a. El pie es `mín(0,15 m, 0,3 × ancho)` (ADR-0017, nota del 2027-01-01; AM5) y ese 0,15 es `ditch_toe_inset_mm`. Siguiendo la ficha, la 045 lo borraría. Arreglo: decir que la 045 retira `ditch_bank_slope_ratio` (AM4) y `ditch_ray_advance_max_mm` (AM5), y conserva `ditch_toe_inset_mm`.

## Pruebas
- `Content.TerrainView*` de Simulation, en Debug: 178 en verde.
- `TerrainBuildSource` y `DitchAxis*` de Presentation, en Debug: 47 en verde y 1 en rojo, `Update_OfATileWithAHundredMetresOfDitch_TakesUnderTwoMilliseconds` (4,97 ms, límite 2). Es una medida `Slow`, que va en Release; ahí pasa. La rama no toca ese código.
- `comprobar-premisas`, `comprobar-historia` y `validar-docs`: nada. `comprobar-deuda`: ninguna EXACTA; 18 CARPETA, de otros archivos de `src/Content`.
- La fusión con `main` no da conflictos; no la he compilado.
- **No repetido**, lo cita la ficha: todas las rápidas, las lentas de `Content` y `dotnet format`. Tampoco he pasado `comprobar-antes-de-revisar.ps1`.

## Mirado y descartado
- **Valores**: 0,3 y 0,25 son los del prototipo (AM5) y los del ADR. La migración de 7 a 8 escribe los mismos, y tiene test desde las versiones 5, 6 y 7.
- **Hash**: son datos de presentación, fuera del hash del contenido. No hacen falta el hash con río ni el soak.
- **TDD**: los tests van antes, y el fallo inicial es de aserción.
- **Valores que aún no lee nadie**: es lo que pide la partición; los lee la 045.
