# Revisión previa: r830-veg-027 (`main...sesion/r830-veg-027`, `787a223c`)

> **Fecha**: 2026-12-26 · **Sesión**: r831 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 1.ª
> **Historia**: vegetación 027, la hierba de cada celda

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `src/Simulation/Vegetation` de la rama: sin hallazgos.
- `comprobar-historia.ps1 -Rama`: 1 historia, sin problemas (el commit de test va antes que el de implementación).
- `comprobar-deuda.ps1 -Rama`: no toca archivos ni carpetas con deuda abierta.
- Árbol limpio, `git diff --check` limpio. 2 archivos de producción, los de la ficha.
- Tests: **no los he ejecutado**. Valen los de la ficha sobre `534f4c10`, el último commit con código: 20 de la clase; rápidas, Presentation 2492 y Simulation 9794 con 1 omitido, 0 fallan; hash del día 1 12:00 igual que la referencia. Los 20 casos cuadran con el archivo de test.

## Comprobado leyendo el código
| Criterio | Resultado |
|---|---|
| Tres capas densas `uint16`, a 0 al empezar | Cumple; tres arreglos con `CellCount` celdas, como la fila de la hierba en la tabla D9 de ADR-0008 |
| Unidad común de 1/3.000 y conservación | Cumple; `Wither` resta n de la verde y reparte n entre seca y sobrante, en enteros. El test compara con una cuenta aparte y exige haber agostado más de una cobertura |
| Tope de la seca | Cumple; `kept` se limita al hueco antes de convertir a `ushort`: 63.000 + 2.535 = 65.535 y devuelve 465. Con la seca llena devuelve todo |
| 25.165.824 bytes a 4 km | Cumple; el test mide la memoria reservada, no repite la multiplicación |
| Hash con las tres capas | Cumple; el test de la seca deja la verde como estaba, así que solo la seca lo distingue |

Además:
- **Errores de quien llama:** `Grow` y `Wither` comprueban antes de escribir; tras un rechazo la celda queda igual (con test). La humedad rechaza NaN y lo que sale de 0–100, el rango de F1.
- **Hash:** `WriteBlock<ushort>` tiene forma canónica. Un solo recuento delante basta: las tres capas miden lo mismo. El identificador `vegetation.herbaceous` no choca con ningún otro `SystemId`.
- **Hilos:** cada operación escribe solo su celda, así que la afirmación del comentario es correcta y sirve a la 028.
- **Constantes:** 3.000 y 600 son técnicas y llevan su porqué. El redondeo de la cobertura es como mucho 1/6.000 = 0,00017, menor que el 0,0002 que dice el comentario.
- **Sin** Godot, `float`, fechas ni azar en `src/`. La clase no está montada, así que no hace falta soak.

## Hallazgos
Ninguno.

## Lo que queda apuntado (no es deuda de la rama)
| Qué | Por qué no se puede ahora | Destino |
|---|---|---|
| Unidades 1/3.000 (cobertura) y 1/600 de punto (humedad) | Son `[PREGUNTA: aplicada la recomendada]`: decide el usuario | Cierre de la 027 |
| Guardado de las capas | La capa no está en la partida | Criterio de CA-35 de la 029 |
| Vaciar una celda por una obra | Es alcance de la 028, que ya lista `HerbaceousLayer.cs` | Criterio de CA-33 de la 028 |

## Para la principal
- **Aviso para la 028, al convertir la fórmula en unidades.** Si redondea cada día al entero más cercano, la hierba se para cuando lo que falta hasta el objetivo cambia menos de media unidad. Calculado con los datos actuales (Δ ≈ 6,08 días naturales; 0,05 y 0,03 por día), se queda a unas 2 unidades al crecer y 3 al agostarse, un 0,1 %, dentro de los ± 0,2 puntos de su criterio de CA-18. Con la tasa mínima que admite el esquema (0,001) se quedaría a unas 82 unidades, un 2,7 %. No es un defecto de la capa: conviene que la 028 lo compruebe con un test o elija otro redondeo.
- `production/epics/vegetacion.md`: la 027 pasa a `Implementada` al integrar y desbloquea la 028.
