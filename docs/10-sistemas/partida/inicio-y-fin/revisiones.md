---
titulo: Revisiones — Inicio y fin de la partida
sistema: partida/inicio-y-fin
estado: borrador
fecha: 2026-11-29
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Inicio y fin de la partida

## Aprobación (2026-11-30)
El usuario acepta la recomendada de la última pregunta (días vividos = contador de días de la fecha, día entero en curso) y aprueba la especificación y sus pruebas.

## Revisión 1 (2026-11-29, lean, núcleo pequeño, sin especialistas)
Veredicto: **APROBABLE** (solo menores, aplicados). Decisión de aprobar: del usuario.

Comprobado: completitud de secciones, coherencia interna (reglas, estados, casos, pruebas), fórmulas con valores de frontera (F1 540/45/2.250 kg; F2 16/31/45, 30 edades, media 30,5; caso 6 ≈ 1/4096), un solo dueño de parámetros (los de otros sistemas solo se referencian), arquitectura (azar de la semilla propuesta solo en `Game`) y pilares (sin avisos ni predicciones).

Decisiones del usuario aplicadas (2026-11-29): las 7 recomendadas quedan cerradas en el texto (edades, sin forzar gestantes, después de la extinción, resumen, extinción definitiva con hijo en el mismo paso, silencio final, pilas del campamento).

Correcciones aplicadas:
1. Regla 4: «los pasos 4 y 5 usan azar» → solo el paso 5 (el campamento no sortea).
2. Pruebas: faltaban criterios para la comida en `pila_exterior` y leña en `pila_de_material` (CA-34), las opciones «nueva partida» y «salir al menú» (CA-35) y el registro de mods en el guardado (CA-36).
3. Regla 12: «días de juego vividos» era ambiguo con el primer día parcial → fijado con la recomendada y marcado `[PREGUNTA]`.

Pendiente menor (no bloquea):
- La comida «hasta el final del día 30» (F1, regla 7) supone consumo por día completo; con el primer día parcial (0,75) el hambre puede empezar a primera hora del día 31, no al inicio. Confirmar con necesidades al calibrar CA-15 en el soak.
- Las cifras de CA-20 (≥ 828 kg) vienen de recolección tabla (d); revisar si recolección cambia.
- Aclaración a ciclo de vida (caso 8: muertes antes que nacimientos, sin crear el hijo) ya propuesta; la sesión admin debe confirmarla al propagar.
- Sin ficheros `data/` aún: los 4 parámetros propios tendrán su esquema al implementar.
