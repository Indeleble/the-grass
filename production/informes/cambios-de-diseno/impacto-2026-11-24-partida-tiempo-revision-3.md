# Impacto del cambio de diseño: partida/tiempo (tercera revisión del 2026-11-24)

Origen: `docs/10-sistemas/partida/tiempo/especificacion.md` y `pruebas.md`, corregidos tras la tercera revisión (sesión independiente, NEEDS REVISION, ver `revisiones.md`) · Fecha: 2026-11-24 · Modo: especificaciones en borrador

Se suma a `impacto-2026-11-24-partida-tiempo-revision-2.md`, que sigue valiendo como registro de su momento.

## Decisiones del usuario (2026-11-24)
- **Referencia del invariante:** la solución convergida (subpasos tan finos que partirlos a la mitad cambia el total menos de `tolerancia_balance_frac` / 10). Las tormentas del forzamiento caen en el día ⌊f × días⌋ + 1.
- **Pico de crecida:** nunca empieza el día 1 (primer día parcial). Hidrología lo sortea desde el día 2 y valida `dias_pico_crecida` ≤ `dias_por_estacion` − 1.
- **Sol:** su dirección sigue a la de su hora con una velocidad angular máxima; bajo el horizonte no hay tope.
- **Guarda tras la pausa automática:** 500 ms en que el teclado no reanuda (`guarda_reanudar_tras_pausa_auto_ms`).

## Aplicado con la opción recomendada por la revisión
Velocidad real en tiempo de mundo continuo; `filtro_luz_s` = 0,3; registro de órdenes solo con las del jugador, selladas con el próximo paso, y pausa y velocidad fuera; validaciones de tormentas y días del pico solo en hidrología; enfriamiento por aviso, con frontera exacta y sin guardarse; "en cola" frente a "pendiente".

## Documentos tocados
| Documento | Cambio |
|---|---|
| `partida/tiempo/especificacion.md` y `pruebas.md` | Los seis bloqueos y las recomendaciones (tabla en la sesión; resumen en `revisiones.md`) |
| `agua/hidrologia/especificacion.md` | Regla 3 (pico desde el día 2); regla 17 (referencia convergida y nota de recalibración); Fórmulas y Parámetros (restos de "el pico con ese factor"; `dias_pico_crecida` 1–14 y ≤ días − 1); pregunta 2 (ambigüedad del factor; la opción b no es viable con menos de ~23 días por estación); pregunta 4 (piso de 5 mm en el CA-40 de tiempo) |
| `agua/hidrologia/pruebas.md` | CA-05a (ningún pico el día 1); CA-28 (referencia convergida, valor absoluto, ≤ 5 tormentas); CA-28b (≤ 5 tormentas); CA-33 (dueña de las validaciones, casos de `dias_pico_crecida`) |
| `interfaz/herramientas-de-trazado/especificacion.md` y `pruebas.md` | Regla 8 y Requisitos visuales: "en cola" y "confirmado, sin empezar" en lugar de "confirmado, pendiente"; nueva pregunta abierta 2 (retirar una orden en cola); CA-25 |

## Consecuencia para la calibración
Los parámetros de hidrología se calibraron con un cubo diario explícito. Frente a la referencia convergida, la percolación de la grava puede salir la mitad (10 mm frente a 4,78 mm por tormenta en el doble de CA-40). Se recalibran tras el spike R-04.

## Pendiente
- **`interfaz/camara-y-controles` (aprobada):** aplicar en modo admin, con `/propagate-design-change`, Espacio alterna (línea 163) y quitar de lo provisional las teclas de velocidad (línea 491). Texto propuesto en el informe de la segunda revisión.
- **`interfaz/herramientas-de-trazado`:** pregunta abierta 2 (retirar órdenes en cola).
- **`agua/hidrologia`:** preguntas 2 (qué significa `factor_pico_crecida` y si la crecida necesita más carácter) y 5 (clase de la lámina permanente y de la evaporación libre), que el usuario puede decidir antes del spike; 1 y 3 (relojes del asentamiento y del barro); 4 (piso) y calibración, en el spike R-04.
- **`partida/guardado`** (sin especificación): la propuesta de guardar las órdenes en cola.
- **`interfaz/avisos`** (sin especificación): histéresis de los avisos críticos y su identificador estable.
- **Re-revisión independiente** de `partida/tiempo` con `/design-review` en una sesión nueva.
