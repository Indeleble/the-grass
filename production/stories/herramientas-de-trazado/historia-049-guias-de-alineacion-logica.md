# Historia 049: Guías de alineación: paralela, perpendicular, ángulo por pasos, valor escrito y bloqueo (lógica)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (2027-01-01: 042 y 043 Hechas). **No prioritaria**: va después de lo visible (038 a 048); las guías afinan la precisión, no arreglan el dibujo.
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`. Prototipo `prototypes/alineacion-trazado/INFORME.md` (PROCEED definitivo, prueba del usuario 2026-11-29): con guías, distancia y ángulo exactos en 3–5 gestos; sin ellas, la imprecisión de 3 px del ratón falla 2 de 3 retos (C2, C3, C6). Las decisiones abiertas del prototipo (2, 3 y 7) se cerraron el 2026-11-29 (A1 a A4, `revisiones.md` línea 460) y ya están en la especificación; aquí no queda ninguna por decidir.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 «Guías de alineación»: punto resuelto = cursor → guía activa → imán (nodo > cruce de la guía con un tramo > pie en el tramo); un nodo a menos de `distancia_iman_px` saca el punto de la guía (línea «torcida»); una sola guía gana (bloqueada o escrita > Mayús mantenida > Z, Y alternadas > automática); A1 (ángulo contra el tramo donde empieza el trazo; libre, contra el norte); A2 (distancia por pasos de `paso_distancia_guia_m`, bloqueo con K; perpendicular automática con captura de `captura_angulo_automatica_grados`, desactivable); A4 (J escribe el valor; Intro aplica, Esc revierte); «Volver» suelta primero la guía y el bloqueo (regla 2b, un escalón más); Alt no suspende las guías.
**ADR**: ADR-0016 (aprobado) D10 (guías solo de `Presentation`, en `double`, entregan el punto resuelto que se cuantiza una vez, D2; no son estado ni van en el comando).
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H049-1: una clase sin Godot (nombre provisional `AlignmentGuides`) aplica la guía activa al punto del suelo antes del imán de la 043: paralela a un tramo a `n × guide_distance_step_m`, perpendicular, ángulo por pasos de `angle_step_deg` contra la referencia de A1, y valor escrito o bloqueado de ángulo o distancia. Retos del prototipo como tests: R1 distancia 0,000 m, R2 y R3 ángulo 0,00° con un temblor inyectado de ±3 px (C2, C3).
- [ ] CA-H049-2: una sola guía gana con la prioridad de la regla 11; la suprimida queda como referencia tenue (el modelo lo dice); Mayús mantenida tiene alternativa de alternar (regla 2c).
- [ ] CA-H049-3: el imán sobre la guía: un nodo cercano gana y la guía queda «torcida»; si no, el cruce de la guía con un tramo; si no, el pie (hallazgo 5 y C8 del prototipo).
- [ ] CA-H049-4: la perpendicular automática se activa desde un tramo con el primer punto enganchado cuando el cursor se desvía ≤ `auto_angle_snap_deg`, y no con `auto_perpendicular_enabled` apagado (ni con `auto_angle_snap_deg` = 0) ni con otra guía de más prioridad.
- [ ] CA-H049-5: **aplazado**: «en trazo libre la paralela sin bloquear no salta de paso con el temblor; se exige el bloqueo o el valor escrito» (A2; C7 del prototipo). El trazo libre no existe en la herramienta (la 051 lo deja fuera) y la regla solo tiene sentido con él: se escribe en la historia que traiga el modo libre (fila pendiente «Modo libre en la herramienta de caminos» de «Para desbloquear» en `production/epics/herramientas-de-trazado.md`). Lo que sí se prueba aquí, sin modo libre: con un temblor inyectado de ±0,6 m (más de medio paso de 1 m) en el punto del suelo, la paralela bloqueada (K) o escrita (J) queda a 0,000 m del valor.
- [ ] CA-H049-6: «volver» suelta la guía y el bloqueo antes de cancelar el trazo; Alt no las suspende.
- [ ] CA-H049-7: `data/locale/en/tools.po` y `data/locale/es/tools.po` tienen el nombre de cada guía y el texto del campo de valor (`tools.guide.parallel`, `tools.guide.perpendicular`, `tools.guide.angle_step`, `tools.guide.locked`, `tools.guide.typed_angle`, `tools.guide.typed_distance`).

## Archivos
Producción: 4, recontados contra `a79dbf7d`.
- src/Presentation/Tools/AlignmentGuides.cs (nuevo)
- src/Presentation/Tools/RoadToolInput.cs (orden cursor → guía → imán y teclas como acciones)
- data/locale/en/tools.po
- data/locale/es/tools.po

## Fuera de alcance
Lo visible de las guías: líneas cortas de `guide_visible_length_m` con desvanecimiento, icono y candado por guía, referencia resaltada y teclas Z, Y, K y Mayús ([053](historia-053-guias-en-el-valle.md)); el campo de texto de J ([054](historia-054-valor-escrito-de-una-guia.md)) (propuesta P-3 del informe de análisis). La regla del trazo libre (CA-H049-5, aplazada con el modo libre). Guías en Pasarela, mover nodo y Acequia («propuesta sin probar» de la regla 11).

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción y **Verde final**.

## Dependencias
- Depende de: 042 y 043. En serie por `RoadToolInput.cs` con 043 y 051, y por `tools.po` con 041, 044 y 048.
- Desbloquea: 053 y 054.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 053 y la 054.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
