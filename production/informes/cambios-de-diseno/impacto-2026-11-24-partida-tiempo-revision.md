# Impacto del cambio de diseño: partida/tiempo (revisión del 2026-11-24)

Origen: `docs/10-sistemas/partida/tiempo/especificacion.md` y `pruebas.md` (cambios sin commit de la revisión de diseño de hoy, ver `revisiones.md`) · Fecha: 2026-11-24 · Destino pedido: `agua/hidrologia` · Modo: especificación en borrador (`git diff HEAD`: 235 líneas añadidas, 137 quitadas)

Este informe sustituye en lo que choque al de la primera propagación (`impacto-2026-11-24-partida-tiempo.md`), que sigue siendo válido como registro de aquel momento. Cambia sobre todo el texto propuesto para la descripción del juego (ahora 1x, 5x y 50x).

## Resumen del cambio
- **Regla 4:** de dos relojes a tres clases de procesos: reloj del día; tasas lentas por día natural × `factor_calendario` (incluido el volumen del río); y eventos en días de juego sin escalar (tormentas y pico de crecida). Invariante: el total de una estación no cambia más de `tolerancia_balance_frac` (2 %) con `dias_por_estacion`.
- **Velocidades:** 1·5·25 pasan a 1·5·50, con franjas solo a 1x.
- **`dias_por_estacion`:** mínimo 10 (antes 5).
- **Inicio:** la partida sale del asentamiento En pausa, con un primer día parcial.
- **Caso 13:** hidrología cuenta sus días de asentamiento y dice en qué reloj.
- **Órdenes:** registradas con su paso; las dadas en pausa se aplican en el primer paso tras reanudar.

## Alcance revisado
No existen `docs/20-arquitectura/` (0 requisitos TR), ADRs, `data/`, épicas ni historias; el único test (`ReferenciasProhibidasTests`) no depende de tiempo. No se consultó al technical-director porque no hay ADRs afectados. Revisados: 6 especificaciones, 1 `pruebas.md`, `mapa-de-sistemas`, la descripción y 3 READMEs. 8 afectados: 5 por referencia explícita y 3 solo por texto.

## Sin efecto
- `mundo/generacion-del-mapa` y `mundo/terraformacion`: sus días son de generación o de trabajo de colonos.
- `interfaz/herramientas-de-trazado`: su regla 8 es compatible con la de tiempo. Nota para el ADR: el pendiente "en qué tick se aplican los comandos en pausa" tiene ya respuesta de diseño (primer paso tras reanudar, en orden de emisión).
- `partida/tiempo/README.md`.

## Resolución elegida (usuario, 2026-11-24)

| Caso | Opción | Hecho |
|---|---|---|
| `agua/hidrologia` (especificación) | Mecánico + 3 [PREGUNTA] | Reglas 2, 3, 4, 12, 16 y 17; F0, F1, F2, F3 y F5; casos límite; dependencias; parámetros (`dias_por_estacion` 10–90); referencias cruzadas; pendiente de arquitectura. La pregunta abierta 1 se sustituye por tres |
| `agua/hidrologia/pruebas.md` | Actualizar ahora | Convención de reloj (`factor_calendario` = 1 inyectado); CA-11 y CA-12 pasan a "30 días naturales"; criterios nuevos CA-28 (invariante), CA-29 (tormenta sin escalar) y CA-30 (volumen del río por día de juego) |
| `logistica/caminos` | Actualizar ahora | En su [PREGUNTA] de la línea 541, "3,2 min a 25x" pasa a "1,6 min a 50x". La pregunta sigue abierta |
| `mapa-de-sistemas` | Actualizar ahora | Tamaño de `partida/tiempo`: de S a L |
| `interfaz/camara-y-controles` (aprobada) y descripción del juego (del usuario) | Redactar en el informe | Texto abajo; no se edita nada |

## Preguntas abiertas nuevas en hidrología
1. **Reloj del asentamiento y primer día parcial** (regla 16; F0).
2. **Caudal y pico con el factor** (reglas 2 y 3; F1, F6 y rellano de generación). El verano normal pasa de 0,03 a unos 0,18 m³/s en tiempo de mundo, y el pico de 3 días de juego × 4 llevaría unas 6 veces el volumen de uno de 3 días naturales.
3. **Reloj de `dias_franja_barro`**, junto con el de `decaimiento_uso_dia` y `dias_secado_barro` de caminos.

## Cambios propuestos en documentos que no edito

### `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (aprobada), línea 491
- Texto antiguo: "las teclas de velocidad (dependen de cuántas velocidades defina `partida/tiempo`)"
- Texto nuevo: quitar esa mención de la lista de lo provisional. `partida/tiempo` define exactamente 3 velocidades (1·5·50), una por tecla (1, 2 y 3).
- Pendiente opcional, de este documento: `partida/tiempo` define las órdenes Pausar, Reanudar y Elegir velocidad. La cámara reserva Espacio para "pausa" sin decir si alterna con reanudar; conviene que su asignación de acciones lo diga.

### `docs/00-vision/descripcion-del-juego.md` (del usuario)
**§5, Tiempo.**
- Texto antiguo: "Estaciones, años, generaciones. La duración del día y del año y las velocidades se deciden con un prototipo (D18). [PREGUNTA 1]"
- Texto nuevo: "Estaciones, años, generaciones. Un día de juego dura 4 minutos reales a velocidad 1, con la noche acelerada y el trabajo algo reducido; una estación tiene 15 días y un año, 60. Hay pausa y tres velocidades (1x, 5x y 50x). La edad avanza con el calendario. El detalle está en `partida/tiempo`."

**§10, pregunta 1.**
- Texto antiguo: "1. **[PREGUNTA 1] Tiempo.** Duración del día y del año, y velocidades de simulación. Se decide con un prototipo (D18)."
- Texto nuevo: "1. Cerrada el 2026-11-24 por el prototipo de D18 (PROCEED): ver §5."

## Pendiente
- **Hidrología, preguntas abiertas 1 a 3** (arriba). La 2 se decide con el spike R-04.
- **Caminos, pregunta abierta** sobre el reloj de `decaimiento_uso_dia` y `dias_secado_barro`: depende de la 3 de hidrología.
- **Tiempo, preguntas abiertas 1 a 3:** ocio en franja de trabajo, agua que mueven los colonos frente a la demanda de las plantas, y objetivo de coste (hasta el spike).
- **No cambiado, por decidir:** el mínimo de 10 días por estación no impide que 7 tormentas de otoño ocupen el 70 % de una estación de 10 días. Opción: limitar `tormentas_por_estacion` a la mitad de `dias_por_estacion`.
- Regenerar los bloques de índice con `/indexar-docs`.
- Revisión independiente de `partida/tiempo` con `/design-review` en una sesión nueva.
- Los cambios de esta sesión (tiempo, hidrología, caminos, mapa y este informe) no están en un commit.
