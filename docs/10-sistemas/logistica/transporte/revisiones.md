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

## Aprobación (2026-11-30)
El usuario aprueba la especificación y sus pruebas junto con `colonos/transporte`, con la última recomendada (el bulto visible no crece k veces) aceptada.

## Cambio admin (2026-11-30): revisión cruzada
Sesión adm-rc-colonos. Hallazgos aplicados:
- **C-B1** (decisión del usuario, opción b): Visión general y regla 5.1, los genéricos de recolección y minería llevan también sus montones y este subsistema no los reparte; F1 y F2 son la referencia de carga común. `[PREGUNTA: aplicada la recomendada]` nueva (14): un montón de zona sin genéricos pasa a montón suelto. CA-61.
- **C-B4** (decisión del usuario): regla 2, trabajo no emite «ir al puesto» a puestos de acarreo. CA-67.
- **C-B5** (decisión del usuario): regla 5, nada entra en uno con hueco 0; nada sale de uno con agua o En preparación; lo En retirada es exceso y sale. CA-62, CA-63.
- **C-A1**: F1, ρ = (kg_que_lleva / k) / carga_max_kg. CA-64.
- **C-A8**: reglas 7 y 13, publicar puestos antes, asignar viajes después. CA-66.
- **C-A9**: regla 10, `T = C / (f_vel × f_carga)`. CA-65.
- **C-A10**: «portador» → «porteador» en todo el documento; «más cercano» sigue siendo por coste de camino (F4 de `colonos/transporte`), salvo el montón suelto, que es la celda libre más cercana.
- **C-A4**: dependientes (procesos-y-subproductos), estados de `colonos/transporte`; riego sustituye a «agricultura/*».
- **Propuesta 11 del panel**: cadencia en `data/` y textos traducibles. CA-68.
- Confirmación del desempate de necesidades (agua > comida > descanso > calor): sin efecto aquí.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Regla 4 y F2: el viaje lleva un fardo de k = `factor_calendario` cargas (6,0875: tierra 0,0951 m³, madera 0,254 m³). F3: el ciclo no cambia (98,6 s; la carga y descarga van a ritmo k) y el rendimiento sube ×k (3,47 m³/h; 10 m³ de tierra a 30 m: 2,9 h en lugar de 17). ρ se calcula sobre una carga. Pruebas CA-04, 05, 08, 10, 12 y 30 recalculadas. [PREGUNTA: aplicada la recomendada — el bulto visible no crece k veces]. El «fardo de ~3,6 m³» del encargo es en realidad el rendimiento por hora (3,47 m³/h): el fardo de tierra son 0,095 m³. Los pasos de 60 s no cambian (un ciclo son ~1,6 pasos).

## Cambio admin (2026-11-30): conflictos de arquitectura
C2 (aceptada la recomendada): los traspasos de carga y descarga siguen siendo comandos de la fase 1 (como `partida/tiempo` y recursos); el paso más corto lo resuelve SP-2/ADR-0002; si no basta, excepción declarada para operaciones de un único dueño. Quitada la propuesta de operaciones indivisibles dentro de la fase 2 (regla 6, regla 13, Pendiente). C4: la escala de asignación pasa a unos 500 colonos vivos con margen ×2. Prueba nueva CA-69. Sin cambio de `estado`.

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

## Cambio admin (2026-11-30): propagación de ADR-0002/0005 y C3
Sesión admin sin ventana, decisión del usuario del 2026-11-30 (crédito de tiempo, C2). «Pendiente de arquitectura», granularidad frente a viajes cortos: resuelta con el crédito de tiempo (los comandos del paso k se aplican en k + 1 y el colono conserva el movimiento sobrante); eliminada la excepción para operaciones de un único dueño. Prueba nueva CA-70; CA-52 ya no depende de la granularidad. Sin cambio de `estado`.

## Cambio admin (2026-12-01): propagación de ADR-0002 y ADR-0003
Sesión admin sin ventana, decisiones del usuario del 2026-12-01. Viaje encadenado (ADR-0002 D10, P13 b): en el paso k el colono emite los traspasos siguientes de su viaje con su instante dentro de k + 1 y la fase 1 los aplica en orden de instante (clave de ADR-0003 D4). CA-52 y CA-70 matizados; los comandos de traspaso llevan el instante. Sin cambio de `estado`.
