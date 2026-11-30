---
titulo: Revisiones — Cultivos
sistema: agricultura/cultivos
estado: borrador
fecha: 2026-11-30
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Cultivos

## Revisión 1 (lean, 2026-11-30, en línea, sin especialistas)
**Alcance:** especificación y `pruebas.md`; recomputo de F2, F3, F4, F6, F7, F8, F9 y F10; estado y numeración de las referencias a aprobados.
**Veredicto: APPROVED WITH MINOR** (nada bloquea; quedan menores y una decisión de coherencia). La aprobación es del usuario.

### Hecho antes de revisar
Las 22 preguntas pasaron a «decisión del usuario, 2026-11-30» (todas las recomendadas). «Preguntas abiertas» queda vacía; la 16 es calibración del soak.

### Corregido (sin decisión)
1. **Aritmética del puente (F9, regla 18, CI-01, casos límite).** El ejemplo sembraba el día 8 y decía «llega antes del día 31», pero la semilla (120 kg) deja 420 kg y 18 kg por día: la comida se agota hacia el **~24**. Sembrado el día 8 madura el 24,4 (hambre breve). Ahora: se siembra los días 1–5 (`T_siembra` = 5) y madura entre ~17 y ~22; CI-01 coherente. No cambia ningún valor de `data/`.
2. **Estados desfasados.** `colonos/trabajo` y `construccion/edificios` figuran como borrador y están aprobados; corregido en cabecera y dependencias.
3. **Referencias.** FM4 y FM5 son de `colonos/trabajo`, no de zonas; corregido (reglas 3, F9, dependencias, referencias cruzadas).
4. Estado del documento: `en-revision`.

### Menores que quedan (sin cambio, a decidir al aprobar)
- **Cosecha del nopal y hueco.** La regla 11 manda la fruta por el modo de salida de cultivos (no se para por hueco, regla 10), mientras `recoleccion` (regla 9, decidida) sí para. La fruta no cosechada ya vuelve al suelo (recolección, decisión 10), así que no pudre nada; pero hay dos políticas para el mismo kilo de tuna. Recomendada: que la plantación de nopal pare por falta de hueco como recolección y solo los anuales no paren. [PREGUNTA 23: aplicada la recomendada en la regla 11; pendiente de confirmar por el usuario]
- **Escala del aporte de laboreo** (−0,48 kg por celda de 16 m²) frente a `MO` baja: lo cubre CA-F6c; recalibrar en el soak junto a suelo y vegetación (CI-10).
- **Valores del catálogo** sin fuente (`y_max`, `kc`, tiempos): calibración del soak, no revisión de diseño.

### Propagaciones a aprobados
Las del apartado «Propuestas a especificaciones aprobadas» del documento (vegetación, zonas, recolección, recursos-y-materiales, capas-de-informacion, trabajo, inicio-y-fin), más: **inicio-y-fin** debería anotar que la comida inicial menos la semilla del primer campo dura ~24 días (no 31) si se siembra todo. Nada se ha editado.

### Tiempo observable (nota para la otra sesión)
Cultivos se vería afectado: sus ventanas (`dias_ventana_cosecha`, estación de siembra de 15 días) y la capacidad de cosechar a tiempo (F9) se miden en días de juego y en horas de colono por día. Si un día observado a 1x rinde el trabajo de N días de simulación, F9 y la ventana siguen siendo coherentes solo si el trabajo se contabiliza por día de simulación, no por día observado. Cultivos no lo anticipa.
