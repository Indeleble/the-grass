# Revisión previa: r822-veg-040 (`main...sesion/r822-veg-040`, `0a7354eb`)

> **Fecha**: 2026-12-25 · **Sesión**: r823 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 1.ª
> **Historia**: vegetación 040, la hierba nota el agua que tiene cerca

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `src/Simulation/Vegetation` de la rama: sin hallazgos.
- `comprobar-historia.ps1 -Rama`: 1 historia, sin problemas.
- Árbol limpio y 5 archivos de producción, los de la ficha.
- Tests: no los he repetido. Valen los de la ficha (rápidas 12.229 en verde, lentas de 4 carpetas 439 en verde, 76 de la historia en Release).

## Comprobado leyendo el código
**Regla F1.** 60 % hasta 4 m, recta hasta 10 % a 12 m y 10 % más allá, de centro a centro. Agua = `Wet` o `Flooded`: el `>= Wet` de `WaterProximityMoisture.cs:164` es correcto con el orden de `CellWaterState`.

**Algoritmo** (`WaterProximityMoisture.cs`), seguido a mano:
- La ventana de filas (`:124-148`) siempre tiene 2 × alcance + 1 filas seguidas, sin choques en el módulo. Las filas de fuera del mapa quedan a cero.
- `SpreadLeft` (`:181`) puede parar en la primera celda más cercana a otra agua: las siguientes hacia esa agua también lo están.
- `Nearest` (`:222`) corta cuando las filas solas ya están más lejos que lo encontrado: no pierde ninguna.
- La lectura de 8 en 8 (`:210`) no se sale de la fila; el resto se mide celda a celda.
- Cabe en un byte: 15² = 225 y la marca es 255. El esquema (30 m) y el constructor ponen el mismo tope.
- Un alcance que no es múltiplo de la celda usa el cuadrado sin redondear antes (`:54`), con test.

**Determinismo.** Las bandas salen del alto del mapa, cada una escribe solo sus filas y su trozo de `_closeness`, y solo leen `CellWaterStates`. Sin `float`; raíz con `DetMath`. No añade hash ni guardado.

**Datos.**
- Esquema 1 → 2 con migración y test. Los valores de la migración están congelados en el código con su motivo, como en `TerrainViewBinding`.
- Los dos rangos al revés se rechazan nombrando la clave, con test de igualdad y de exceso.
- Los cuatro valores entran en la huella del contenido, con un test por campo.

**Tests.**
- La comparación con la búsqueda directa cubre mapas alargados en los dos sentidos, más estrechos que el alcance, de 1 × 1 y con más de una banda.
- El suelo húmedo del doble (`DampGround`) descarta que `Damp` cuente como agua.
- El commit `test` va antes que el `feat`, con firmas que compilan y fallos por aserción.
- El `feat` retoca el banco: añade calentamiento y deja sin límite el mapa disperso. Está declarado en la ficha (6,3 ms frente a 5) y no rebaja el criterio, que con un río da 2,2 ms.

**Integración.** No está montada en la partida (es la 029), así que el hash no cambia: `85950f9b58720786` el día 1 12:00, según la ficha.

## Hallazgos
Ninguno.

## Lo que queda apuntado
| Qué | Por qué no se puede ahora | Destino |
|---|---|---|
| TD-406 (EXACTA): un mod no puede dar fertilidad a un sustrato de suelo nuevo | Los mods no cambian archivos de parámetros; lo resuelve el sistema de suelo, que no existe. La 040 no la agrava | Disparador de su fila: primer mod o contenido con un sustrato de suelo. Ver abajo |

Las CARPETA de `src/Content/` no se disparan: la rama no toca los archivos que nombran.

## Para la principal (no es de la rama)
- `production/epics/vegetacion.md:71`: la 040 sigue en `Lista`; pasa a `Implementada` al integrar. Con ella, a la 029 solo le falta la 028.
- ADR-0008 D9: anotar la capa de cercanía, 4 MB (1 byte por celda), en la tabla de memoria. Es un documento aprobado: pide OK del usuario.
- TD-406: el triaje del 2026-12-24 ya proponía darle una fila en una épica aplazada de suelo.
