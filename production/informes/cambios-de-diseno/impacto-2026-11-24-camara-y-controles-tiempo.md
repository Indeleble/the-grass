# Impacto del cambio de diseño: `partida/tiempo` → `interfaz/camara-y-controles`

Fecha: 2026-11-24 · Origen: `docs/10-sistemas/partida/tiempo/especificacion.md` (commits 709a9ec y anteriores; reglas 7 y 9, Estados y transiciones) · Aplicado en modo admin con el OK explícito del usuario.

## Resumen del cambio
- **Regla 7 de tiempo:** Espacio alterna (en Corriendo pausa; En pausa o En pausa automática reanuda; en Detenido no hace nada). Las teclas de tiempo actúan al pulsarse, sin repetición. Hay exactamente tres velocidades (1x, 5x, 50x), una por tecla.
- **Estados de tiempo:** Elegir velocidad i en pausa pasa a Corriendo a i.
- **Regla 9 de tiempo:** guarda de `guarda_reanudar_tras_pausa_auto_ms` (500 ms) tras una pausa automática: Espacio y las teclas de velocidad no reanudan; los clics en los botones sí.

## Afectados
Revisados: 1 especificación (aprobada) y sus pruebas.

| Documento | Qué suponía | Estado | Acción |
|---|---|---|---|
| `interfaz/camara-y-controles/especificacion.md`, línea 163 | "Espacio: pausa · 1 2 3: velocidades (las define `partida/tiempo`)" | 🔴 Obsoleto | Aplicado (texto abajo) |
| Misma, línea 491 | Teclas de velocidad provisionales hasta que tiempo fije cuántas velocidades hay | 🔴 Obsoleto | Aplicado: se quita de lo provisional |
| Misma, regla 9 y líneas 218 y 392 | La cámara funciona en pausa; tiempo es dueño de lo que hacen sus acciones | ✅ Sigue valiendo | — |
| `camara-y-controles/pruebas.md`: CA-19, CA-27e, CA-28, CA-34c | Cámara en pausa; Espacio no pausa con un diálogo o un campo con foco; la tecla 1 en AZERTY | ✅ Sigue valiendo | — |

Sin requisitos técnicos, ADRs, `data/`, historias ni tests de código afectados (todavía no existen).

## Cambios aplicados (modo admin)
- **Línea 163 (Global, nivel 1).**
  - Antes: `Espacio: pausa · 1 2 3: velocidades (las define partida/tiempo)`
  - Después: `Espacio: pausar o reanudar (alterna; actúa al pulsar, sin repetición de tecla) · 1 2 3: velocidades (las define partida/tiempo; en pausa reanudan a esa velocidad; tras una pausa automática, Espacio y 1 2 3 no reanudan durante la guarda de partida/tiempo, regla 9)`
- **Línea 491 (Preguntas abiertas).** Se quita "las teclas de velocidad (dependen de cuántas velocidades defina `partida/tiempo`)" de la lista de lo provisional.

El estado de `camara-y-controles` sigue en `aprobado`.

## Cierra
- La acción pendiente de `partida/tiempo` (Preguntas abiertas, "Acciones pendientes") y los informes `impacto-2026-11-24-partida-tiempo-revision-2.md` y `-revision-3.md` en lo que toca a la cámara.
