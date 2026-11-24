# Impacto del cambio de diseño: partida/tiempo

Origen: `docs/10-sistemas/partida/tiempo/especificacion.md` (commit `f298adf`, especificación nueva en borrador a partir del prototipo de D18) · Fecha: 2026-11-24 · Modo: especificación en borrador (sin diff previo: se compara contra lo que los demás documentos suponían de ella)

## Resumen del cambio
Tiempo cierra la pregunta de D18 y fija el contrato que otros documentos tenían como provisional:
- **Calendario:** día de 4 min reales a 1x, estaciones de 15 días y año de 60 días; la partida empieza en primavera, a las 6:00.
- **Franjas del día:** noche acelerada y trabajo al 60 % de su duración, fijas por hora.
- **Velocidades:** 1x, 5x y 25x (las teclas 1, 2 y 3), con pausa y pausa automática configurable.
- **Dos relojes (regla 4):** el del día (lo que hacen los colonos) y el natural (procesos lentos), unidos por `factor_calendario` ≈ 6,09 (F2). Edad acoplada al calendario.
- **Determinismo:** el resultado no depende de la velocidad ni de las pausas (regla 10).
- **Calendario detenido** durante el asentamiento del agua (regla 3).

## Alcance revisado
No existen `docs/20-arquitectura/` (0 requisitos TR), ADRs, `data/` ni historias, y no hay tests que dependan de tiempo. Revisados: 7 especificaciones, 1 `pruebas.md`, 3 documentos de nivel superior y los READMEs de `partida/`. 8 afectados: 4 por referencia explícita y 4 solo por texto. No se consultó al technical-director porque no hay ADRs afectados.

## Sin efecto
- `interfaz/camara-y-controles` (aprobado): reserva Espacio para la pausa y 1, 2 y 3 para las velocidades "que define `partida/tiempo`", y la cámara funciona en pausa. Tiempo define exactamente 3 velocidades.
- `mundo/terraformacion`: sus días son de trabajo de colonos (`dias_atasco_aviso`, días-colono de 8 horas) y siguen el reloj del día.
- `mundo/generacion-del-mapa`: se hace antes de la partida y no cuenta días.

## Revisar (4)
1. `logistica/caminos`: faltaba `partida/tiempo` en Dependencias, y `decaimiento_uso_dia` y `dias_secado_barro` no declaran su reloj.
2. `interfaz/herramientas-de-trazado`: faltaba `partida/tiempo` en Dependencias (trazar en pausa).
3. `partida/tiempo/README.md` y `partida/README.md`: texto manual desactualizado (el bloque de índice lo regenera `/indexar-docs`).
4. `agua/hidrologia/pruebas.md`: CA-11 y CA-12 usan "30 días" (30 días de juego son 183 naturales). Sin tocar; recogido en la pregunta abierta 1 de hidrología.

## Probablemente obsoleto (3)
1. `agua/hidrologia`: `dias_por_estacion` = 90 provisional y suyo; la regla 17 ("todas las tasas son por día de juego"); la nota de calibración para estaciones de 90 días; y la pregunta abierta sobre la duración de las estaciones.
2. `docs/00-vision/descripcion-del-juego.md` (del usuario): §5 Tiempo y §10 [PREGUNTA 1] siguen abiertas.
3. `docs/10-sistemas/mapa-de-sistemas.md`: estado de `partida/tiempo`, resumen y pregunta abierta 3.

## Resolución elegida (usuario, 2026-11-24)

| Caso | Opción | Hecho en esta sesión |
|---|---|---|
| Hidrología | Mecánico + [PREGUNTA] | `dias_por_estacion` pasa a enlazarse desde tiempo (15) y se quitan los textos provisionales. Regla 17 y nota de Fórmulas reescritas con los dos relojes. Añadido `partida/tiempo` a `relacionados`. Pregunta abierta 1: reloj de cada parámetro |
| Caminos y trazado | Dependencias + [PREGUNTA] | Fila de `partida/tiempo` en Dependencias de ambas y en sus `relacionados`. Caminos: [PREGUNTA] sobre el reloj de `decaimiento_uso_dia` y `dias_secado_barro` |
| Mapa de sistemas y READMEs | Actualizar ahora | Fila de `partida/tiempo` a borrador, resumen, pregunta 3 cerrada (número conservado por las referencias a la 4) y README de tiempo |
| Descripción del juego | Solo propuesta (documento del usuario) | Nada editado; texto propuesto abajo |

## Cambios propuestos en documentos que no edito

### `docs/00-vision/descripcion-del-juego.md` (del usuario)
**§5, Tiempo.**
- Texto antiguo: "Estaciones, años, generaciones. La duración del día y del año y las velocidades se deciden con un prototipo (D18). [PREGUNTA 1]"
- Texto nuevo: "Estaciones, años, generaciones. Un día de juego dura 4 minutos reales a velocidad 1, con la noche acelerada y el trabajo algo reducido; una estación tiene 15 días y un año, 60. Hay pausa y tres velocidades (1x, 5x y 25x). La edad avanza con el calendario. El detalle está en `partida/tiempo`."

**§10, pregunta 1.**
- Texto antiguo: "1. **[PREGUNTA 1] Tiempo.** Duración del día y del año, y velocidades de simulación. Se decide con un prototipo (D18)."
- Texto nuevo: "1. Cerrada el 2026-11-24 por el prototipo de D18 (PROCEED): ver §5."

**Resto (opcional):** dejar constancia de la decisión en la lista de D# como una nueva entrada.

## Pendiente
- **Hidrología, pregunta abierta 1:** reloj de cada parámetro (`caudal_entrada_m3s`, `et0_mm_dia`, `k_percolacion_mm_dia`, `k_lateral_mm_dia`, `k_descarga_dia`, `k_infiltracion_mm_dia`, `dias_pico_crecida`, `dias_franja_barro`, días del asentamiento, CA-11 y CA-12). Se decide con el spike R-04.
- **Caminos, pregunta abierta nueva:** reloj de `decaimiento_uso_dia` y `dias_secado_barro`. Depende de la anterior.
- **Tiempo, pregunta abierta 1:** ocio dentro de una franja de trabajo (`colonos/necesidades`).
- Regenerar los bloques de índice con `/indexar-docs`.
- Revisión independiente de `partida/tiempo` con `/design-review` en una sesión nueva.
