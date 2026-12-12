---
titulo: Decisiones del usuario del 2026-12-12
sistema: transversal
estado: borrador
fecha: 2026-12-12
relacionados:
  - production/informes/revisiones/historias-hidrologia-caminos-2026-12-12.md
---

# Decisiones del usuario del 2026-12-12

Tomadas una a una tras la revisión de historias. **Ninguna está aplicada todavía.**

| # | Decisión | Qué hay que cambiar |
|---|---|---|
| D1 | Al rellenar bajo agua, el agua **sale poco a poco** por las caras en los pasos siguientes (sustituye a H-D6 del 2026-11-23) | Regla 15, «Casos límite» y CA-19c de `agua/hidrologia` (documento aprobado: `/propagate-design-change` y modo admin); contrato con terraformación; historia hidrología 007 (deja de ser `[PREGUNTA]`) |
| D2 | **ADR corto** con una sola raíz de composición, compartida por SimCli y el juego, con alternativas para elegir; después, historias de cableado | ADR nuevo (Fable u Opus) e historias de hidrología y caminos |
| D3 | **Terraformación antes** de confirmar y construir caminos (caminos 010); no se rechazan de forma provisional los trazados que ajustan el terreno | Dependencias y orden de caminos 010 y siguientes; historia caminos 010 |
| D4 | El acuífero usa la **solución exacta**: 995 m³ | CA-14a de `pruebas.md` y ejemplo de F5 en la especificación de hidrología (aprobada: con D1); historia hidrología 023 |
| D5 | Canal profundo (CA-27): las **orillas se abren en talud hacia fuera**; no se relaja CA-12f ni CA-07b | Regla de sección del canal en `mundo/generacion-del-mapa` si lo exige, e historia de corrección de generación 019; verificar en las 100 semillas |
| D6 | Un muro levantado en celdas con agua se trata **como el relleno (D1)**: el agua sale poco a poco por las caras | Regla 15 y «Casos límite» de `agua/hidrologia` (aprobado, modo admin), pruebas e historias afectadas |
| D7 | Los datos con reloj «por día de juego, sin `factor_calendario`» tienen una **marca propia** | Nota en ADR-0007 (modo admin), marca en el esquema y el cargador, `mud_drying_days_world` y `use_decay_per_day`; antes de caminos 015 |
