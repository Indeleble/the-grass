# Precierre del grupo A1 (2026-12-26)

Sesión `r855-precierre`, sobre `42b37fe0`. Sin `dotnet` ni partida: se ha comprobado que los tests citados existen y el historial, no que pasen hoy.

**Resultado: 24 LIMPIA y 4 NO.** LIMPIA quiere decir cerrable con la batería y, donde cambie la simulación, el soak de la tanda, más el sí del usuario. No se ha marcado nada como `Hecha`.

## Comprobado en las 28
- `comprobar-historia.ps1`: sin problemas; todas tienen `## Revisión de código`.
- Cada una tiene revisión previa `APROBADA` con 0 hallazgos abiertos (las frases «falta el repaso» de las fichas están superadas).
- Test antes que la implementación en el historial, salvo 033. Sin test por ser refactor, datos o comentarios: 041, 042, 055b.
- `comprobar-deuda.ps1` con los archivos de producción: ninguna deuda EXACTA pagable ahora. Las que salen tienen historia propia, esperan un disparador no cumplido o una decisión del usuario (TD-406, 418, 434, 437, 445, 467, 490, 495, 497, 502).

## Una fila por historia
| Historia | Veredicto | Motivo (y qué lo resuelve, en las NO) |
|---|---|---|
| caminos 033 | **NO** | La implementación (`caea4258`) entró antes que su test (`e24e5faf`); no se puede rehacer: falta que el usuario acepte la excepción. CA-H033-2 pasó a la 036 (sin marcar). |
| caminos 036 | LIMPIA | Criterios marcados hoy. |
| hidrología 050 | LIMPIA | CA-H050-3 (hash igual) se midió después, no en su sesión. |
| hidrología 052 | LIMPIA | Verde del arnés `WaterGpu` según la ficha (con GPU; no lo cubre la batería). |
| hidrología 053 | LIMPIA | Igual que la 052. |
| hidrología 054 | LIMPIA | Igual que la 052. |
| hidrología 057 | LIMPIA | Sin etiqueta `Slow` y fuera de la cuarentena, comprobado. |
| montaje 041 | LIMPIA | `GameSession.cs` tiene hoy 304 líneas (la 030 añadió el publicador); dentro de «unas 300». |
| montaje 042 | LIMPIA | |
| publicación 019 | LIMPIA | |
| publicación 021 | LIMPIA | |
| publicación 022 | LIMPIA | |
| terraformación 047 | LIMPIA | 6 archivos de producción, en el límite y aprobados en la rama. |
| terraformación 050 | LIMPIA | |
| terraformación 050b | LIMPIA | Pasó de 6 archivos (TD-510 y arreglo de la previa), aprobado en la rama. |
| terraformación 050c | LIMPIA | |
| terraformación 050d | LIMPIA | |
| vegetación 007 | LIMPIA | CA-18 deja un 6,5 % donde había hierba: decisión pendiente (triaje, «Hierba 11»). |
| vegetación 027 | LIMPIA | |
| vegetación 028 | LIMPIA | Espera el soak de 10 días. El mismo 6,5 % que la 007. |
| vegetación 029 | **NO** | Criterio sin cumplir: soak `--seed 1 --days 10` dos veces y línea base. Lo resuelve la principal, con el OK del usuario para crear `baseline-s1-d10.json`. |
| vegetación 030 | LIMPIA | Su coste en un cierre con todo cambiando lo arregla la publicación 020, que sigue pendiente de medida (grupo B). |
| vegetación 030b | LIMPIA | |
| vegetación 040 | LIMPIA | |
| herramientas 055b | LIMPIA | Solo comentarios. |
| herramientas 088b3 | **NO** | Tres criterios (contorno de celdas, «lo dibujado es lo excavado», fantasma) ya no se cumplen: la 098 los cambió. Lo resuelve anotarlos como sustituidos por la 098, con el sí del usuario. Además, «una `PlanMark` por trazo» queda sin marcar: el test citado solo usa un trazo; lo resuelve un test que compruebe las marcas de dos trazos. También queda sin marcar el criterio de los textos (M2 de la previa): antes de cerrar hay que añadir `Assert.Contains("{surface, number}", text)` en `TerrainRejectionTextsTests.TheTextOfAnUndugSegment_CarriesItsSurfaceInSquareMetres`. |
| herramientas 104 | LIMPIA | |
| herramientas 119 | **NO** | CA-H119-1 solo vale en llano: en terreno ondulado B puede rechazarse (`ResultChanged`; J2 sigue «Parcial»). Lo cierra la 115 (CA-H115-8). CA-2 a 5 marcados hoy. |

## Para la principal
- Fichas con criterios marcados hoy: 033 (CA-1 y 3), 036 (CA-1 y 2), 088b3 (cuatro) y 119 (CA-2 a 5).
- Las casillas de «Definición de hecho» no se han tocado: las rellena el cierre.
- Las `[PREGUNTA: aplicada la recomendada]` de estas fichas quedan aprobadas con el sí del cierre solo si se le enseñan al usuario (apartado 5 del triaje).
