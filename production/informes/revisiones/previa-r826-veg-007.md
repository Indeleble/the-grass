# Revisión previa: r826-veg-007 (`main...sesion/r826-veg-007`, `3404d974`)

> **Fecha**: 2026-12-25 · **Sesión**: r828 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 1.ª
> **Historia**: vegetación 007, la hierba crece y se agosta en una celda

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

Los dos hallazgos son menores y las dos deudas son esos mismos hallazgos. La fórmula es correcta: no hay ningún resultado equivocado.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `src/Simulation/Vegetation` de la rama: sin hallazgos.
- `comprobar-historia.ps1 -Rama`: 1 historia, sin problemas.
- `comprobar-deuda.ps1 -Rama`: no toca archivos ni carpetas con deuda abierta.
- Árbol limpio. 1 archivo de producción, el de la ficha.
- Tests: no los he repetido. Valen los de la ficha (rápidas: Presentation 2492 y Simulation 9772 en verde).

## Hallazgos

### 1. Menor · La exponencial se calcula en cada celda
`src/Simulation/Vegetation/HerbaceousGrowth.cs:36`

- `Next` llama a `DetMath.Exp(-rate * elapsedDays)`. En un paso diario solo hay dos valores posibles, el de crecer y el de agostarse, iguales para todo el mapa.
- **Escenario:** la 028 recorre 2.048 × 2.048 celdas al día con un límite de 15 ms. Con esta firma hace unos 4,2 millones de exponenciales donde bastan 2. No he medido cuánto cuesta.
- El módulo ya lo resuelve en `EffectiveMoisture.CatchUp`, separado de `Next` «so that it is computed once a day and not once a cell».
- La 028 no tiene `HerbaceousGrowth.cs` entre sus archivos, así que conviene cambiar la firma ahora, cuando nadie la usa.
- **Arreglo:** calcular aparte lo que queda tras el paso (`e^(−r_crec × Δ)` y `e^(−r_agost × Δ)`) y pasárselo a `Next`. Decir en ese cálculo que Δ son días naturales. Los tests actuales cubren el resultado.

### 2. Menor · Ningún test distingue el mínimo del producto cuando limita la humedad
`tests/Simulation.Tests/Vegetation/HerbaceousGrowthTests.cs:118-132`

- F8 y CA-59 piden el mínimo de los tres factores, «no el producto».
- **Escenario:** si `Target` devolviera `moisture * Math.Min(soil, light)`, pasarían todos los tests. Los que bajan la humedad (12, 10 y 0) tienen fertilidad 25 y ninguna sombra, así que los otros dos factores valen 1. Deducido leyendo los tests, sin ejecutar la mutación.
- Entre suelo y luz sí se distingue: grava con tablero 0,6 da 0,125 y el producto daría 0,0875.
- **Arreglo:** un caso con H_ef = 12 (0,4) y copa 0,6 (0,7), que debe dar 0,4 y no 0,28.

## Comprobado leyendo el código
**F8, término a término.**
- Objetivo: `libre × mín(f_H, máx(f_suelo_min, f_suelo), f_luz)`. El mínimo de suelo se aplica solo al suelo, como en la especificación.
- Luz: unión de copa y tablero, y `1 − sombra × (1 − tolerancia)`.
- Paso: con `h_obj ≥ h` usa la tasa de crecer; si no, la de agostarse. La masa seca es `(h − h_nueva) × biomasa`, y 0 si sube o no cambia.
- `f_H` y `f_suelo` son `SiteFactors` (F2 y F3), con los parámetros de la hierba.

**Números**, recalculados aparte con Δ = 6,0875:

| Criterio | Pide | Sale |
|---|---|---|
| CA-17, un paso y cinco | 0,26 y 0,78 | 0,262 y 0,782 |
| CA-17, H_ef = 12 | 0,716 ± 0,005 y 0,019 kg/m² | 0,718 y 0,0191 |
| CA-18, desde h = 1 | 0,065 y 0,281 kg/m² | 0,0646 y 0,2806 |

CA-47, CA-59 y CA-70 cuadran a mano, incluidos 0,58 y 0,125.

**Límites.**
- El exponente no se sale del dominio de `DetMath.Exp` (−37): con los topes de los esquemas (0,5 por día y estaciones de 10 días) llega a −4,6.
- 200.000 pares al azar en `double`: h nueva siempre queda entre h y su objetivo.
- Desde h = 0 con objetivo 0 sale 0 exacto.

**Reglas.** Sin `float`, Godot ni valores de diseño en el código. No está montada en la partida, así que el hash no cambia. El commit `test` va antes que el `feat`, con firmas que compilan y fallos por aserción; el `feat` no toca los tests.

## Lo que queda apuntado
| Qué | Por qué no se puede ahora | Destino |
|---|---|---|
| CA-18 pide 0 tras el verano y donde había hierba queda el 6,5 % | Es una decisión del usuario | Pregunta 11 de la épica; criterio de la 028 |
| Valor de `sombra_pasarela` | Se fija al hacer las pasarelas | Pregunta 33 de la especificación |

## Para la principal (no es de la rama)
- `production/epics/vegetacion.md:69`: la 007 sigue en `Lista`; pasa a `Implementada` al integrar y desbloquea la 027.
