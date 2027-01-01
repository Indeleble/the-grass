# Revisión previa: r826-veg-007 (`main...sesion/r826-veg-007`, `897af418`)

> **Fecha**: 2026-12-26 · **Sesión**: r828 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 2.ª (la 1.ª, sobre `3404d974`, el 2026-12-25)
> **Historia**: vegetación 007, la hierba crece y se agosta en una celda

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Los dos hallazgos menores de la 1.ª pasada están cerrados. La fórmula coincide con F8.

## Filtro sin modelo (repetido sobre `897af418`)
- `comprobar-premisas.ps1`: sin hallazgos.
- `comprobar-historia.ps1 -Ruta` (ficha 007): sin problemas.
- `comprobar-deuda.ps1 -Rama`: no toca archivos ni carpetas con deuda abierta.
- Árbol limpio. 1 archivo de producción, el de la ficha.
- Tests: no los he repetido. Valen los de la ficha sobre `810bafeb`, el último commit con código (rápidas: Presentation 2492; Simulation 9774 y 1 omitido; 0 fallan).

## Hallazgos de la 1.ª pasada
| # | Hallazgo | Estado | Cómo se comprobó |
|---|---|---|---|
| 1 | Menor: la exponencial se calculaba en cada celda | Cerrado (`c6122df1`, `810bafeb`) | `HerbDecay.Over` calcula las dos una vez y `Next` las recibe; el nombre `elapsedNaturalDays` dice la unidad. Referencias del test recalculadas a mano: 0,737584 y 0,833080 |
| 2 | Menor: ningún test distinguía el mínimo del producto con la humedad | Cerrado (`b7bc7a6c`) | H_ef = 12 y copa 0,6 esperan 0,4; el producto daría 0,28. La ficha anota la mutación ejecutada |

Los arreglos no traen hallazgos nuevos en `src/` ni en `tests/`. El cambio de firma no tiene otros consumidores.

## Comprobado contra F8
- Objetivo: `libre × mín(f_H, máx(f_suelo_min, f_suelo), f_luz)`; el mínimo de suelo se aplica solo al suelo.
- Luz: `sombra = 1 − (1 − c_leñ) × (1 − c_tablero)` y `f_luz = 1 − sombra × (1 − tolerancia)`.
- Paso: con `h_obj ≥ h`, tasa de crecer; si no, de agostarse. Masa seca `(h − h_nueva) × biomasa`, y 0 si sube o no cambia.
- CA-17 (0,262; 0,782; 0,718 y 0,0191 kg/m²) y CA-18 (0,0646 y 0,2806 kg/m²) caen dentro de tolerancia (calculados en la 1.ª pasada; la fórmula no ha cambiado). CA-47, CA-59 y CA-70 cuadran.
- Dominio de `DetMath.Exp`: con 0,5 por día y estaciones de 10 días (Δ = 9,13) el exponente llega a −4,6, dentro de −37.
- Sin `float`, Godot ni valores de diseño en el código. La clase no está montada, así que el hash no cambia.

## Lo que queda apuntado (no es deuda de la rama)
| Qué | Por qué no se puede ahora | Destino |
|---|---|---|
| CA-18 pide 0 tras el verano y donde había hierba queda el 6,5 % | Es una decisión del usuario | Pregunta 11 de la épica; criterio de la 028 |
| Valor de `sombra_pasarela` | Se fija al hacer las pasarelas | Pregunta 33 de la especificación |

## Para la principal
- La ficha 007 conserva `Última actualización: 2026-12-24` aunque se implementó el 25 y se arregló el 26. Descartado como hallazgo: es un dato de cabecera sin efecto en código ni comprobaciones, y las fechas reales están en `Estado`, en las evidencias y en git. Se puede corregir al tocar la ficha.
- La ficha 028 no nombra `HerbDecay`; la nota está en la ficha 007 («Notas de implementación») y la firma de `Next` obliga a usarlo.
- `production/epics/vegetacion.md:69`: la 007 sigue en `Lista`; pasa a `Implementada` al integrar y desbloquea la 027.
