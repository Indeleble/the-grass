---
titulo: Revisiones — Cultivos
sistema: agricultura/cultivos
estado: borrador
fecha: 2026-11-30
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Cultivos

## Cambio admin (2026-12-03): ADR-0022, ADR-0023 y confirmaciones
Fuente: «Propagaciones» de ADR-0023. Cultivos lee la foto del microclima por la celda (8 m) del sitio, sin interpolar. Prueba CA-33. `estado` sin cambios.

## Cambio admin (2026-11-30): restos de la revisión cruzada
Sesión adm-rc-restos. Confirmación del usuario (2026-11-30): la tarea `abonar` (compost y ceniza desde la pila local de la zona de cultivo, `horas_abonar_m2` = 0,02 provisional hasta el soak) pasa de `[PREGUNTA: aplicada la recomendada]` a decisión del usuario y se quita de las preguntas abiertas; CA-L15 lo cita. `estado` sin cambios.

## Cambio admin (2026-11-30): propagación de obras hidráulicas, riego y capas
Fuente: `agua/riego`, propuesta 1. Referencias cruzadas (Fuera de alcance «Riego», dependencias y tabla de acoplamiento) a `agua/riego` y a la celda ocupada por acequia (N1); sin cambio de reglas. El texto de la propuesta citaba una «decisión 20»; en esta especificación la decisión 20 es la de avisos, así que la nota se puso en el apartado de riego. `estado` sin cambio.

## Cambio admin (2026-11-30): revisión cruzada
Hallazgos aplicados: **C-A2/E-A9** (F7 lee `carga_ref_kg` = 25 de F1 de logística; ejemplo 0,00500 h/m², ≈ 1.600 m² por jornada); **E-A2** (F8 cita el margen ~10 %, la helada en floración y el soak del año 1; decisión del usuario); **F9 de la nopalera** (el ejemplo aclara que la fruta de arranque llega solo en su ventana de verano y no tapa el hueco hacia el día 24–31); **D-A1** (riesgo aceptado: el nopal domina en el MVP); dependencias obsoletas (transporte, riego, procesos). **E-A7/D-A4**: tarea `abonar` en la zona `cultivo` (parámetro `horas_abonar_m2`, `[PREGUNTA: aplicada la recomendada]`; Preguntas abiertas). `pruebas.md`: CA-F7 y CA-F8 corregidos; CA-L15 nuevo.

## Aprobación (2026-11-30)
El usuario aprueba la especificación y sus pruebas, con el modelo de tiempo observable ya aplicado y la última recomendada (más nopales de arranque) aceptada.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Con k = `factor_calendario` = 6,0875: consumo de 12 colonos 6.574 kg al año natural (antes 1.080); comida inicial 3.287 kg; mijo 73.050 m² (7,3 ha; 46.961 con salud 60); semilla 730 kg; nopal 1.218 plantas en 7.613 m² (antes 200); esfuerzo en el sitio igual (780 h de mijo, 50 h + 275 h de nopal); F7 ÷ k (cosecha ≈ 1.597 m² por jornada de juego); F9 con k (plazos iguales: 5 y 4 días; `A_cosechada` 48.017 m²); puente de comida al día ~24 y al ~31 sin cambios. [PREGUNTA: aplicada la recomendada — la nopalera de arranque pasa de 160 a ≈ 974 nopales]. `pruebas.md` recalculado (CA-F7 a CA-F10b, CA-L12, CI-01, CI-05 y sensibilidad).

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
