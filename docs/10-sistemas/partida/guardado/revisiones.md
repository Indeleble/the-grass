---
titulo: Revisiones — Guardado y carga
sistema: partida/guardado
estado: borrador
fecha: 2026-12-03
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Guardado y carga

## Cambio admin (2026-12-03): formato del MVP
Autorizado por el usuario. Recoge la decisión del 2026-12-03 (nota de ADR-0012) sin cambiar reglas, casos ni pruebas ni `estado`:
- «Pendiente de arquitectura»: cerrados el corte del formato (MVP sin compresión; archivos mayores; compresión y presupuesto de tamaño desde el vertical slice), el marco de `metadatos` («sin datos» si falla) y el marco de cabecera (versión anterior frente a dañado).
- F3, ejemplo: el espacio orientativo distingue el MVP sin compresión.
- Las huellas de la revisión de abajo son anteriores a este cambio.

## Aprobación (2026-12-03)
El usuario aprueba la especificación y sus pruebas: P1–P16 y las cinco aclaraciones de la revisión lean (pausa y velocidad no son cambios; un solo diálogo al salir de una partida Terminada; metadatos dañados → identificador nuevo y fuera de la rotación; formato ilegible no es «Archivo dañado»; recomprobar cambios tras esperar un guardado en curso).

## 2026-12-03 — Primer borrador (sesión en paralelo `esp-guardado`, sin usuario)
- Especificación y pruebas (CA-01 a CA-39) redactadas sobre ADR-0012 y las especificaciones aprobadas de partida e interfaz, leídas por secciones.
- 16 decisiones aplicadas como recomendadas (P1–P16), pendientes de confirmar.
- Sin revisar: falta `/design-review` en otra sesión.

## Revisión — 2026-12-03 — Verdict: APPROVED
Modo: lean · Tamaño: S · Especialistas: ninguno (sesión en paralelo `rev-guardado`, distinta de la autora)
Bloqueos: 3 (corregidos) · Recomendaciones: 3 pendientes menores · Veredicto anterior resuelto: primera
Resumen: completa y coherente con ADR-0012 y con los casos de carga de opciones y mods. Los bloqueos (avisos frente a ADR-0022, definición de «sin cambios», criterios no comprobables) quedan corregidos en el borrador. P1–P16, confirmadas por el usuario, no se reabren. Sin predicciones al jugador. El veredicto no cambia `estado`.

Hallazgos:
- [CORREGIDO] Interacción, caso 13: la lista y el historial de avisos figuraban «como estado»; ADR-0022 (D6, D7) los pone en `presentacion`, fuera del hash, y faltaba qué pasa si esa sección falla (CA-28, CA-40).
- [CORREGIDO] Regla 17: «ninguna orden aceptada» dejaba la partida con cambios solo por abrir el menú de pausa (pide Pausar); además no decía nada de la partida nunca guardada ni de guardar con el tiempo corriendo (CA-19).
- [CORREGIDO] pruebas: CA-37 («se inspecciona el código»), CA-38 (contraste sin umbral), CA-39 («sin parada perceptible») y CA-18 reescritos; añadidos CA-41 (regla 4) y CA-42 (caso 9).
- [CORREGIDO] Reglas 9, 18 y 19: «Guardar y …» definido una sola vez (incluye la regla 22 y cancelar el nombre); en Terminada, «Salir al menú» usa un solo diálogo, el de pantallas (CA-43).
- [CORREGIDO] Regla 11: tras esperar un guardado en curso se vuelve a mirar si hay cambios; un fallo detiene la acción.
- [CORREGIDO] Regla 13 y F2: «último automático» frente a «intentado»; reloj monótono.
- [CORREGIDO] F1: longitud negativa si el sufijo traducido no cabe en el límite.
- [CORREGIDO] Caso 14: metadatos dañados frente a rotación, guardado actual e identificador de partida (CA-31).
- [CORREGIDO] Regla 23: un formato de versión no legible ya no se lista como «Archivo dañado».
- [CORREGIDO] Preguntas abiertas: decía que faltaba la confirmación del usuario; estado «Con fallo» sin salida clara.
- [CORREGIDO] Propuestas a aprobados: añadidas la 7 a la 11.
- [PENDIENTE] (menor, historia de carga) «Guardar y cargar» sin guardado actual: en «Guardar como…» se puede escribir el nombre de la entrada elegida y sustituirla (con confirmación) antes de cargarla.
- [PENDIENTE] (menor, historia de guardado) Sin criterio propio para el botón «Reintentar» con éxito ni para el caso 7; el caso 12 lo cubre ADR-0012 (criterio 2).
- [PENDIENTE] (menor, ux-designer) Textos y disposición del indicador de guardado frente a la pantalla congelada del MVP (debe verse «Guardando…» antes de la parada).

Huellas (git hash-object, tras las correcciones):
- docs/10-sistemas/partida/guardado/especificacion.md: 5c6a51d394df943891dabd535d5bea4d7fc3de52
- docs/10-sistemas/partida/guardado/pruebas.md: c3aff4c65f3777a70d7309ee343c6d90a774ff30
- docs/40-decisiones/adr-0012-guardado-y-carga.md: 1e93332fc56b98a52dcdaa913230716e36c4b1ba
- docs/40-decisiones/adr-0022-avisos.md: 376e69c477315e04c39d9fb7978ee44225f18cb0
- docs/10-sistemas/partida/opciones-y-mods/especificacion.md: 9ad40c5a72204c08267546a2fe12c697315fb12f
- docs/10-sistemas/partida/inicio-y-fin/especificacion.md: 538b8f6c4a1f8f8e50347c8387d495375409cf99
- docs/10-sistemas/partida/inicio-y-fin/pantallas.md: ca50153b9ffbe097d684b8763788650713115caf
- docs/10-sistemas/partida/tiempo/especificacion.md: 467baef83dba7ccc4136f3f8fa6b9e32d6840e4b
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4973744361a9c8989106733c24744cfc679844d3
- docs/10-sistemas/interfaz/avisos/especificacion.md: 1c57578fac491ed528bb8d6a623235ff6d30d28c
- .claude/skills/design-review/SKILL.md: 2309d98c9c53d4c085aa81026d1efbbf3315c78b
