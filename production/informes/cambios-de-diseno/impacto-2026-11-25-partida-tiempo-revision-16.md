# Impacto del cambio: partida/tiempo, decimosexta revisión

Origen: `docs/10-sistemas/partida/tiempo/especificacion.md` · 2026-11-25 · Commit `2876c64`, integrado en `1163958`
Secciones cambiadas: «Cuándo termina un paso» (reloj de pasos), «Orden dentro de un fotograma» (nueva), guarda contra el reflejo (medida desde t_efecto), velocidad real (atraso perdido), CA-16b (nuevo) y CA-18d, CA-18g, CA-21d.

## Cambio resumido
- El paso k+1 empieza en s_{k+1} = s_k + d_k, no al publicarse el paso k. Sin esto, a 50x se ejecuta un paso por fotograma (unos 10x).
- Primero se publican los pasos terminados; después se procesan las acciones del fotograma. Una acción en s_k ≤ t < s_k + d_k es «en el mismo paso».
- La guarda contra el reflejo se mide desde t_efecto, con el instante de cada pulsación.

## Sin efecto
- `interfaz/camara-y-controles/especificacion.md` (**aprobada**): no cita el reloj de pasos. Sus «pasos» son los del zoom (F2/F4). Sus menciones a `partida/tiempo` son de asignación de teclas (pausa, velocidades). **No hay cambios que proponer en un documento aprobado.** El informe de la sesión tiempo-r16 decía que sí la citaba; eso era incorrecto.

## Revisar (todos en borrador)
- `interfaz/herramientas-de-trazado/especificacion.md`, línea 198: cita «en el mismo paso» y «orden de aplicación» (`partida/tiempo`, regla 10). Probablemente sigue valiendo: la regla de orden nueva es compatible, pero el texto debería decir que las acciones se procesan después de publicar los pasos terminados. Acción: alinear el texto cuando se revise esta especificación.
- `logistica/caminos/especificacion.md`, línea 132: «se evalúa en cada paso… como último proceso por paso (fase 2 de `partida/tiempo`, regla 12)». Cambia el momento exacto dentro del paso. Acción: confirmar que «último proceso por paso» sigue siendo la posición correcta con el orden nuevo.
- `interfaz/ciclo-de-luz/especificacion.md`: contrato con `partida/tiempo`, el más sensible a cuándo se publica cada paso (luz interpolada entre pasos, pausa congelada). Acción: revisar el contrato y CA de la luz tras la decimosexta revisión.
- `agua/hidrologia/especificacion.md` y `pruebas.md`: citan `partida/tiempo`, pero no se han revisado en esta propagación. Acción: revisar en su próxima revisión.

## Probablemente obsoleto
- Ninguno.

## Documentos aprobados: cambios propuestos
- Ninguno. Ningún documento aprobado cita el orden dentro del fotograma.

## Fuera de alcance
- ADRs: no hay `docs/20-arquitectura/`. El tope de pasos por fotograma y la implementación del reloj de pasos quedan como pendiente de arquitectura.
- `data/`: no existe.
- Historias: no hay `production/stories/`.

## Pendiente de decisión del usuario
- Regla 11 («el retraso no se recupera»): lectura de la sesión, sin confirmar. Queda como [PREGUNTA] en `partida/tiempo`.
- Aprobar `partida/tiempo` solo después de la siguiente revisión independiente y de la confirmación de la regla 11.

Verdict: COMPLETE
