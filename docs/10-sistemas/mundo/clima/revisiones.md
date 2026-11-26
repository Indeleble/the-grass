---
titulo: Registro de revisiones — Clima
sistema: mundo/clima
estado: borrador
fecha: 2026-11-26
relacionados:
  - ./especificacion.md
  - ./pruebas.md
---

# Registro de revisiones — Clima

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION (corregida en la misma sesión)
Modo: full · Tamaño: L · Especialistas: world-builder, systems-designer, qa-tester; síntesis del creative-director
Bloqueos: 5 · Recomendaciones: 14 · Veredicto anterior resuelto: primera
Resumen: las decisiones del usuario son coherentes con los pilares, pero había fallos de ejecución. La umbría casi no existía con pendientes naturales, la cota de referencia cambiaba al terraformar, la anomalía del día 1 no se recortaba, CA-10 usaba datos inválidos y varios criterios no eran deterministas. El usuario resolvió las 5 suposiciones provisionales y 7 decisiones más (todas las recomendadas), y la sesión clima-rev aplicó las correcciones. Las propagaciones a tiempo e hidrología ya estaban hechas en `main`.
Hallazgos:
- [BLOQUEO] F6/F7: sol = sin(pendiente) con pendientes naturales ≤ 20° da ±1 °C como mucho; la umbría (D24) casi no existe. → Normalizado con `pendiente_solana_ref_grados` y `a_sol_c` por estación.
- [BLOQUEO] Regla 1: la cota de referencia cambiaba si se terraformaba el rellano. → Fija al terminar la generación y guardada.
- [BLOQUEO] F4: A(1) sin recorte. → Se recorta; validación `anomalia_max_c` ≥ 2σ.
- [BLOQUEO] Regla 15 frente a la regla 12 de tiempo, y factor de lluvia frente a la regla 4 de hidrología. → Ya propagado en `main` (2026-11-26); queda la recalibración de hidrología en el spike R-04.
- [BLOQUEO] pruebas.md: CA-10 con D = 10 y 7 tormentas (los datos no validan); criterios estadísticos sin semilla; sorteos no inyectables. → Condiciones comunes y criterios reescritos.
- [RECOMENDADO] Las 5 suposiciones, resueltas por el usuario: cota de referencia fija; humedad de tormenta por estación; Helada y Calor como dos marcas; tormentas si y solo si hay lluvia; medias del borde (cobertura y agua solo en el mapa, cota media con reflejo impar).
- [RECOMENDADO] Hondonada a dos escalas (llanos de fondo de valle); día de tormenta sin inversión y con la máxima más baja; el suelo desnudo enfría la noche; tope del viento local; viento del rotor sin abrigo; cultivos en la cobertura según su fase; el tiempo del día como muestra por día de juego.
- [RECOMENDADO] Correcciones sin decisión: dirección mod 360; rangos de F3; F2 con N = 0; N ≤ ⌊D/2⌋; frase falsa de Estados; humedad de tormenta ≥ la de la estación.
- [RECOMENDADO] Pendiente: citar con enlace las fuentes de los valores (interior de Murcia y Almería).
- Nota: el usuario eligió el «espejo» para la cota media del borde. La sesión lo especificó como reflejo impar, porque un espejo simple dobla en V una ladera que baja al borde y crea la hondonada falsa que se quería evitar.
Huellas (git hash-object, tras las correcciones; tiempo e hidrología, de la rama sesion/clima-rev, anterior a su propagación en `main`):
- docs/10-sistemas/mundo/clima/especificacion.md: 933166aae8448ff8b8b5bfae7e353f92329787b6
- docs/10-sistemas/mundo/clima/pruebas.md: d09e14c0a91cb643b203e2afd7146dc5afabccce
- docs/10-sistemas/partida/tiempo/especificacion.md: 3fb1d64a5000bbc0dced6467b8265f3c2172e702
- docs/10-sistemas/agua/hidrologia/especificacion.md: be90f242adeb94baa1f7ed68ba9e7aea0ab3d0a4
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 84dc1536e01c93fd22e20ec650256147c35e4299
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29
