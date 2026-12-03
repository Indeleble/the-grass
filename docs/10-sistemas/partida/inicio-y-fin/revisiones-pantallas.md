---
titulo: Revisiones — Pantallas de creación y de final de partida
sistema: partida/inicio-y-fin
estado: borrador
fecha: 2026-11-30
relacionados: [./pantallas.md, ./pruebas-pantallas.md, ./especificacion.md]
---

# Revisiones — Pantallas de creación y de final de partida

## Cambio admin (2026-12-03): guardado y choques del manifiesto
- Propagación de `partida/guardado` (aprobada el 2026-12-03), propuestas 3 y 10. Decisiones del usuario; `estado` sin cambios.
- Reglas 9, 14, 15, 18 y 19: «Guardar y crear» y «Guardar y salir»; sin diálogo si no hay cambios; menú de pausa de una partida Terminada con ocho entradas. Dependencia con guardado cerrada y retirada de «Partes aplazadas».
- Pruebas: PA-09, PA-20, PA-21, PA-26 y PA-27 actualizados; PA-28 y PA-29 nuevos.

## Cambio admin (2026-11-30): revisión cruzada
**D-A8**: tamaño fijo en el MVP; el rango 4–8 km entra con la versión completa. **PA-23** (pruebas-pantallas): resolución mínima = 1280×720 (`camara-y-controles`); cerrado el menor del hallazgo 9. `estado` sin cambios.

## Aprobación (2026-11-30)
El usuario aprueba las pantallas y sus pruebas (decisiones recomendadas aceptadas; aprobación tras la revisión lean APPROVED). Queda como menor la resolución mínima de soporte (hallazgo 9).

## Historial
| Fecha | Revisión | Veredicto | Notas |
|---|---|---|---|
| 2026-11-30 | Redacción inicial (sesión `pantallas-partida`, sin ventana) | Sin revisar | Borrador con 11 decisiones recomendadas aplicadas y 8 propuestas a especificaciones aprobadas. |
| 2026-11-30 | `/design-review` lean (sesión `rev-pantallas`, sin ventana) | APPROVED | Decisiones cerradas por el usuario; 8 correcciones aplicadas; 1 menor pendiente (resolución mínima). |

## Revisión — 2026-11-30 — Verdict: APPROVED
Modo lean, sin especialistas, por una sesión distinta de la que escribió el borrador. Se contrasta con `inicio-y-fin/especificacion.md` (aprobada), generación, tiempo, capas de información, cámara y controles y `opciones-y-mods`. Tras el cierre de decisiones del usuario (2026-11-30) «Preguntas abiertas» queda vacía.

**Hallazgos**
1. **Doble confirmación posible desde el final** (pantallas reglas 9 y 14; PA-20): «Nueva partida» pedía confirmar al abrir la creación y de nuevo en «Crear». [CORREGIDO] Una sola confirmación, al pulsar «Crear»; «Volver» devuelve al panel; «Salir al menú» confirma al pulsarlo. Nuevo PA-26; PA-20 acotado.
2. **Referencia errónea** en la regla 15 (apuntaba a la regla 16, que trata del panel abierto). [CORREGIDO]
3. **Modo observando sin salida definida** (no se decía cómo llegar al menú de pausa y a opciones). [CORREGIDO] Esc con el panel cerrado abre el menú de pausa (camara-y-controles) con opciones-y-mods y la salida con confirmación; enlazado, no duplicado. PA-27.
4. **Número de diseño sin parámetro**: el contador «n / máx» aparecía «al acercarse». [CORREGIDO] `semilla_contador_desde_caracteres` (48) en la tabla, regla 4 y PA-11.
5. **Cifra de diseño en texto y tests**: «12» fundadores en la regla 13.5, la fórmula y PA-14. [CORREGIDO] `num_colonos_iniciales`.
6. **Criterio no comprobable**: PA-24 exigía de forma automática que ningún texto contenga predicciones. [CORREGIDO] Parte automática (azar, parámetros) y revisión de textos por el usuario.
7. **Mods en la creación**: no se aclaraba dónde se eligen (opciones-y-mods, regla 16). [CORREGIDO] Enlace en la regla 1.5; «Volver» tiene destino según el origen.
8. **Dependencias y aplazadas desactualizadas** (opciones-y-mods «en redacción»; menú sin especificación). [CORREGIDO] Actualizadas.
9. **Resolución mínima de soporte** (regla de verificación y PA-23): no está definida en ninguna especificación. [PENDIENTE] Menor: la fija la sesión principal con camara-y-controles u opciones-y-mods; es un requisito de verificación, no de diseño.
10. **Propuesta a aprobados ampliada** (inicio-y-fin caso 13: confirmación única en «Crear»). [CORREGIDO] Anotada en «Propuestas».

**Comprobado sin hallazgo:** reglas 2, 3 y 10 a 12 de inicio-y-fin y casos 8, 9, 11 a 13; CA-09, CA-24, CA-26, CA-27 existen y se citan bien; teclas del campo y del panel modal coherentes con camara-y-controles; pilares (sin predicciones, sin juicio, sin puntuación, sin causa de muerte); aplazo de la CA-28 ya propuesto.

**Pendientes para la principal:** propuestas 1 a 8 de pantallas.md (más la precisión del punto 10) y fijar la resolución mínima de soporte. Ninguno bloquea la aprobación.
