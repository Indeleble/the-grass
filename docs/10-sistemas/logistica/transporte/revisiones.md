---
titulo: Revisiones — Transporte
sistema: logistica/transporte
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/10-sistemas/logistica/transporte/especificacion.md
  - docs/10-sistemas/logistica/transporte/pruebas.md
---

# Revisiones — Transporte

## Revisión — 2026-11-30 — Verdict: APPROVED WITH CHANGES
Modo: lean · Revisión en línea (sin especialistas, por ahorro de tokens) · Primera revisión · Tamaño: L
Bloqueos: 0 · Recomendaciones: 6 (5 aplicadas, 1 pendiente de arquitectura)
Resumen: Especificación completa y coherente con las aprobadas de las que depende. Las cifras cuadran (F1: 12,75/25/32,5/37,5 kg; F2: 0,015625 y 0,041667 m³; F3: 98,6 s, 0,57 m³/h, 17,5 h y 536 s; F4: 5 puestos). Las doce preguntas pasan a decisión del usuario del 2026-11-30. Se recomienda aprobarla junto a `colonos/transporte` cuando esta cierre su pregunta 3, porque comparten la frontera.

### Hallazgos aplicados (sin decisión)
- [IMPORTANTE] F5 usaba `q_cap` «del porteador asignado», pero la espera de carga parcial es anterior a la asignación. Recomendada aplicada: `q_cap` = `q_ref_d` (Fuerza 50). CA-60.
- [IMPORTANTE] La regla 7 añadía «o ya no vaya a crecer», no comprobable y ausente de F5. Quitada.
- [MENOR] Regla 10: con la intención de necesidad que sustituye a la de acarreo (`colonos/transporte`, regla 2), faltaba quién retoma el viaje. Añadido: este subsistema reemite `acarreo` (CA-59).
- [MENOR] Dependencias: recolección y minería ya están aprobadas.
- [MENOR] Huecos de `pruebas.md`: añadidos CA-55 a CA-60 (nivel del flujo, jornada heredada, aforo insuficiente, origen con agua, reemisión, `q_ref_d`).

### Riesgo para arquitectura (no bloquea la especificación)
- [RECOMENDACIÓN] Granularidad: con `paso_mundo_s` de 60 s y órdenes diferidas a la fase 1 siguiente, un ciclo de 99 s se alargaría a varios pasos y F3 (y CA-52) no se cumplirían. Ya está en «Pendiente de arquitectura»; CA-52 lo señala. Conviene decidirlo junto al análisis de «tiempo observable».

### Pendiente para la sesión principal
- Propagar a aprobadas si el usuario lo pide: confirmar en `logistica/almacenamiento` (frontera, ajustes 1–8 de la regla 1), `construccion/obras` (regla 5, caso 11) y `mundo/terraformacion` (pregunta 9: la tierra de un corte a los rellenos es trabajo de sus constructores) los contratos que esta especificación confirma; `colonos/trabajo` (`pedido_gen`, T23, reglas 29 y 35) y `produccion/recursos-y-materiales` (estados En tránsito → Suelta).

Cobertura de criterios: reglas 1–14 con al menos un criterio; F1–F5 en automático; modos posteriores (regla 15) sin criterios por ser esbozo.
