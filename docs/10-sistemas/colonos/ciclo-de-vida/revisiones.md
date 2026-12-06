---
titulo: Revisiones — Ciclo de vida
sistema: colonos/ciclo-de-vida
estado: borrador
fecha: 2026-11-28
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Ciclo de vida

## Cambio admin (2026-11-30): restos de la revisión cruzada
Sesión adm-rc-restos. Confirmación del usuario (2026-11-30): pregunta 20 (el campamento exige plaza libre para concebir, con `plazas_campamento`) pasa de `[PREGUNTA: aplicada la recomendada]` a decisión del usuario; regla 15.3 actualizada. `partida/inicio-y-fin` ya define el parámetro (12, provisional hasta el soak). Las preguntas abiertas se reordenan: 19 antes que 20 y ninguna queda abierta. C-A5: `inicio-y-fin` ya cita `colonos/transporte`. `estado` sin cambios.

## Cambio admin (2026-11-30): revisión cruzada
Fuente: `docs/10-sistemas/revision-cruzada-2026-11-30.md`. `estado` sin cambios.
- **C-A5:** colocación del nacido y retirada del difunto por comandos emitidos por este sistema (e inicio-y-fin para los iniciales); transporte mantiene al muerto como «Fallecido» hasta recibir la retirada, en el mismo paso (regla 3, tabla de dependencias, requisito 19). Pendiente en `partida/inicio-y-fin`: citar `colonos/transporte`.
- **E-A10:** regla 15.3 exige plaza libre también en el campamento (`plazas_campamento`, de inicio-y-fin). `[PREGUNTA: aplicada la recomendada — plazas_campamento lo debe definir inicio-y-fin (fuera de mis rutas)]`.
- Pruebas: CA-28 y CA-57 corregidos.

## Aprobación (2026-11-29)
Aprobada por el usuario tras la segunda revisión (APPROVED). Propagaciones aplicadas por la principal (ver `production/informes/cambios-de-diseno/impacto-2026-11-29-aprobacion-seis.md`).

## Cambio admin (2026-11-29): inicio-y-fin
Propagación de `partida/inicio-y-fin` (decisiones del usuario, todas las recomendadas): regla 14 y dependencias pasan de «sin especificar» a enlazarla; orden «extinción frente a nacimiento en el mismo paso»: la extinción es definitiva y el hijo no se crea. Informe: `production/informes/cambios-de-diseno/impacto-2026-11-29-inicio-y-fin.md`.

## Revisión — 2026-11-29 — Verdict: APPROVED
Modo: lean (sesión en paralelo `rev2-ciclo`, sin usuario delante, sin especialistas) · Veredicto anterior resuelto: sí (NEEDS REVISION, 2026-11-28)
Bloqueos: 0 · Recomendaciones: 0 · Menores: 1 (arreglado)

Resumen: los 6 bloqueos de la primera revisión están resueltos. Los cuatro de pruebas (CA-03, CA-04, CA-55, CA-56) se corrigieron en aquella revisión. Los dos de diseño (preguntas 16 y 17) los decidió el usuario el 2026-11-29 con las recomendadas (C16 a C19, `production/informes/decisiones/2026-11-29-revisiones-y-prototipos.md`). Están aplicados en la regla 13 (excluidos el mismo día), la 15 (condición 4, C18 sin reserva y C19 quién concibe), la 16 (muertes antes que nacimientos), la 19 (reservar y comprobar), los casos 4 y 12 y los criterios CA-79 a CA-82. Coherencia con las aprobadas, comprobada por secciones:
- Vegetación: reglas 17 y 18 (`plantar` con etiqueta de origen, rechazo si no está libre o por `distancia_min_m`, se aplica en la fase 1 siguiente).
- Zonas: regla 17 (tercer tipo, sin solape).
- Necesidades: requisito 6 (la etapa sustituye a `edad_adulta_anios`), caso 8 y regla 16 (prioridad del recién nacido, C18), pregunta 6 (privación determinista).
No hay contradicciones nuevas.

Hallazgos:
- [MENOR, arreglado] Regla 19 y CA-79: «si no existe ninguna planta con la etiqueta del difunto» fallaba en un replantado, porque la planta anterior (muerta o tocón) conserva la etiqueta (regla 22). Ahora dice «planta nueva».
- [MENOR, arreglado] Pruebas, «Preguntas abiertas que cambian criterios»: las preguntas 16 a 19 figuraban «sin decidir». Actualizado a decididas, con el criterio que las prueba.
- [MENOR, sin cambio] F2: `factor_salud_max` (2) no actúa con los valores propuestos; tope de seguridad, a revisar en el soak (ya anotado el 2026-11-28).

Propuesta: pasar la especificación y `pruebas.md` a `aprobado` (decisión del usuario). Al aprobarse, quedan para la principal las propagaciones 2 a 6 y 8 de «Propuestas de propagación».

Huellas (git hash-object):
- docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md: 9ff0dfdb1630cf1d257bcbdb1c58b593ff8a40bc
- docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md: 6750dff5709b0015cf192ea094f551eb8a6a17e7

## Revisión — 2026-11-28 — Verdict: NEEDS REVISION
Modo: full ligera (sesión en paralelo `rev-ciclo`, sin usuario delante) · Tamaño: L · Especialistas: systems-designer, qa-tester
Bloqueos: 6 (2 de diseño, ahora preguntas 16 y 17; 4 de pruebas, arreglados) · Recomendaciones: 12 · Veredicto anterior resuelto: primera

Resumen: la aritmética de fondo se sostiene. La supervivencia de F8 coincide en todos los puntos (0,98 / 0,93 / 0,89 / 0,82 / 0,70 / 0,43 / 0,12 / 0,007) y la esperanza al nacer sale de unos 57 años. Los ejemplos de F2, F3 y F5 cuadran. Hay coherencia con zonas (regla 17), tiempo, avisos y atributos. Lo que bloquea son dos huecos de orden entre fases, que dejan sin definir el resultado de casos deterministas (celdas elegidas en el mismo paso y colonos sorteados para morir que aún no han muerto), y cuatro criterios con cifras imposibles. Las erratas se corrigieron en la propia revisión. Las preguntas 1 a 15 no se reabren.

Hallazgos:
- [BLOQUEO] Regla 19, F7 y caso 12 (systems-designer): la celda elegida para un `plantar` sigue libre hasta la fase 1 siguiente, así que varias muertes eligen la misma celda o celdas a menos de `distancia_min_m`. Vegetación rechaza la segunda y el caso 12 no se cumple. Tampoco hay forma de enterarse del rechazo. → **Pregunta 16**.
- [BLOQUEO] Reglas 10, 13, 15 y 16 y caso 4 (systems-designer): el sorteado para morir en la fase 3 sigue Vivo hasta la fase 1 siguiente. Falta decir si se empareja, concibe o pare, y en qué orden se aplican `morir` y `nacer`. → **Pregunta 17**.
- [BLOQUEO, arreglado] CA-56 (qa-tester): «los niños mueren antes» no puede ocurrir. No hay niños al empezar y la gestación (46 días) acaba después de la privación (hacia el día 41). Reescrito con una banda de ± 1 día respecto a la privación.
- [BLOQUEO, arreglado] CA-55 (qa-tester): la banda de 50 a 60 en la edad media al morir no vale para una colonia que crece (sale ≈ 46–50). Banda quitada; la mide CA-51 en una cohorte. F8 aclara que el soak mide en cohorte.
- [BLOQUEO, arreglado] CA-03 (qa-tester): un paso de 60 s suma 1,157e-5 años, por encima de 1e-6. Corregido.
- [BLOQUEO, arreglado] CA-04 (qa-tester): entre las fases 2 y 3 de un paso pasa un paso, no un día. Corregido.
- [RECOMENDADO] Regla 15.3 (systems-designer): la plaza libre no se reserva durante la gestación. → **Pregunta 18**.
- [RECOMENDADO] Regla 15 (systems-designer): si las dos personas pueden gestar y la de menor identificador no cumple, ¿concibe la otra? → **Pregunta 19**. La tabla de gestación ya dice que el posparto es de la gestante.
- [RECOMENDADO] F2 (systems-designer): con los valores propuestos, `factor_salud_max` (2) no actúa nunca, porque el máximo real es 1,49. Es válido como tope de seguridad; revisarlo en el soak.
- [RECOMENDADO] Trabajo (borrador): `f_edad_trabajo` (16 años; 1) no coincide con `capacidad_laboral` (14 años; 0,7). Añadido como propagación 8.
- [RECOMENDADO] Necesidades (aprobada): sus líneas sobre «riesgo ponderado» contradicen la regla 9 (pregunta 7), y su caso 8 debe alinearse con el requisito 10. Añadido a la propagación 2.
- [RECOMENDADO] Pruebas, cobertura (qa-tester): faltan criterios para la regla 17 (no hay comando del jugador para emparejar, gestar o matar), la regla 1 (nombres repetidos), el caso 3 (los dos miembros mueren el mismo día), el caso 7 (replantar con el árbol ya desaparecido), el caso 12 (el primer difunto elige la mejor celda, en CA-18) y el caso 13 (con riesgo 0 nadie muere a esa edad).
- [RECOMENDADO] Pruebas (qa-tester): CA-57 sin semilla ni comparación numérica («pocos», «sube»). CA-58: «O(colonos)» no se mide; dar el coste por paso con N colonos. CA-51 y CA-52: simular hasta que muera el último. CA-52: fijar la Salud innata en 50.
- [RECOMENDADO] Las fronteras exactas con p calculada dependen del tipo numérico. Se inyecta p en CA-19 y CA-26, y CA-39 usa 0,601 y fija el orden de los identificadores.
- Erratas corregidas en la revisión (una sola lectura):
  - Especificación:
    - tiradas por clave para el nombre, la pareja y la concepción (reglas 1, 13 y 15);
    - candidatos de pareja con `edad ≥ edad_pareja_min_anios` en lugar de «adultos» (regla 13);
    - el parto cae en el día de juego 46, no en el 45 (regla 15 y F5);
    - espera de pareja: unos 0,8 años con dos candidatos mutuos, no 1,7 (F4);
    - redacción del ejemplo de F7;
    - definición de «libre para plantar» con los términos de vegetación (reglas 17 y 18) y el punto de plantado como Pendiente de arquitectura 8;
    - caso 11: 63 % dentro del año, no «casi seguro»;
    - calibración: unos 17 colonos a los 10 años, no 19;
    - «plantón» pasa a «plántula», el término de vegetación;
    - ocio (borrador) añadido a Interacción y Dependencias;
    - estados de trabajo y zonas en Dependencias y propagación 1 (zonas ya tiene su regla 17);
    - en la regla 8, la extinción es la regla 23, no la 22;
    - Posparto, por gestante.
  - Pruebas:
    - CA-24 y CA-30 expresados en contadores;
    - en CA-32, `nivel_inicial`;
    - CA-48 pasa a soak con semilla;
    - en CA-64, los «Cubre»;
    - CA-77 colocado antes que CA-78;
    - la línea de la pregunta 10.

Huellas (git hash-object; especificación y pruebas tras las correcciones de esta revisión):
- docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md: 90931f540eb353bec543851b38688a189e529338 (antes de corregir: 795e5ce30a632aaa030e03e0134f6643ecfa44c7)
- docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md: 018592acdd86861dfac786af306491e8210d3ee2 (antes de corregir: 040eb9a533a2e27b716414cb1973e76e88b7e4ae)
- docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md: 8a2d2857482d4bc4633567cff7c3b807811e9595
- docs/10-sistemas/colonos/necesidades/especificacion.md: d65bbd0cb65884617d43061c2f4f9576e14dc42a
- docs/10-sistemas/partida/tiempo/especificacion.md: a682ad0526be14e33560767e484e01950135d8e8
- docs/10-sistemas/ecologia/vegetacion/especificacion.md: 67f8cefff99c10b78611e560bb24a03659ddf020
- docs/10-sistemas/produccion/zonas/especificacion.md: a2c3651f7872f74ca5f416f969569bc353374b06
- docs/10-sistemas/interfaz/avisos/especificacion.md: a6e7df1fc2c41a24450a6bc39714e6015960a1db
- docs/10-sistemas/colonos/trabajo/especificacion.md: 4851b89f76bbe4fdc93719e57910f215a68fe864
- docs/10-sistemas/colonos/ocio/especificacion.md: dc833fd6bea039fafa3d7ab2fea88bada6ef5a57
- docs/00-vision/pilares.md: 63d7fb265adb3a3a60249ef0ec4602b4b7f34861
- docs/00-vision/descripcion-del-juego.md: 8f4f9faeebf6072be14a9f89ae3b1ea5ba06faad
- .claude/skills/design-review/SKILL.md: 39db36cb7a28ef2f2ba97db7f7cdae5c9bfd93ca

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones

Aplicadas las propuestas 6 y 11 del panel del colono: regla 25 publica nombre, padres, pareja e identificador estable también de los fallecidos; textos traducibles y cadencia en `data/`. Criterio nuevo CA-83.

## Cambio admin (2026-12-06): sexo, orientación y nombres de los colonos

**Origen:** decisiones del usuario del 2026-12-05 («Quinta ronda»: N1, N1b, N1c, N1d) y del 2026-12-06 («Sexta ronda»: S1 a S10; «Séptima ronda», V5: aplicar la propuesta), en `production/informes/decisiones-2026-12-05.md`. Propuesta: `propuesta-sexo-y-orientacion-2026-12-06.md`, aplicada tal cual por la sesión principal en modo admin.

**Qué cambió en la especificación:** Resumen; reglas 1, 12 (ahora «Sexo y orientación», con la tabla de compatibilidad), 12b (nueva: nombre en tres listas), 13 (candidatos compatibles por orientación), 15 (solo la mujer gesta; condición 4 simétrica; C19 sin objeto), 16, 17, 24 y 25; estados; interacción y requisitos 5, 14 y 19; F5 y F6 (fertilidad del hombre, S7); casos 10, 16 y 19 y nuevos 27 a 31; parámetros (`prob_mujer`, `pesos_orientacion`, tres listas de nombres, `fertilidad_hombre_por_edad`), calibración y modders; panel del colono; pendiente de arquitectura 1 y 3; preguntas 5, 11 y 19 anotadas. `puede_gestar` y `prob_gestante` desaparecen.

**Qué cambió en las pruebas:** CA-01, 02, 21 a 30, 32, 55, 57, 59, 63 y 67; CA-82 retirado con nota (el ID no se renumera); CA-84 a CA-94 nuevos.

**Pendiente:** [PREGUNTA] el umbral y la semilla de CA-55 y la calibración de partida se rehacen con el soak. Las entradas anteriores de este registro (líneas sobre `puede_gestar`, C19 y nombres) son historia y no se tocan.
