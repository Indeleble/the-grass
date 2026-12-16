---
titulo: Impacto — CA-60 de pasarelas con celda de 2 m y D124 (cierre sobre acopio sin sitio)
sistema: produccion
estado: borrador
fecha: 2026-12-16
relacionados:
  - docs/10-sistemas/logistica/caminos/pruebas.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
  - production/informes/decisiones-2026-12-12.md
---

# Impacto — 2026-12-16

Sesión -Admin autorizada por el usuario. Sin subagentes (tampoco revisión de `technical-director`: ningún ADR cambia).

## Resumen del cambio
1. **Caminos, CA-60.** El criterio estaba calculado con una celda de 1 m; la celda real es de 2 m (ADR-0001). Mismos ángulos y mismo comportamiento: 26,57° pasa a ser 1,00 m y 36,87°, 1,50 m. 0,75 m sobre 2 m son 20,56° y se sube.
2. **Terraformación, regla 12 (D124).** Un cierre vacía el acopio que pisa solo si lo que guarda cabe en los demás acopios. Si no cabe, no se crea acopio automático: el borde queda como escalón abierto (`Treads`) hasta que haya sitio.

## Aplicado
| Documento | Cambio |
|---|---|
| `caminos/pruebas.md` (borrador) | CA-60: alturas y celda. CA-60b: la pasarela de referencia pasa de 0,75 m a 1,50 m |
| `terraformacion/especificacion.md` (aprobado) | regla 12 (causas de escalón abierto), regla 5 (excepción al acopio automático en el vaciado de un cierre) y caso límite «Si un cierre no se puede hacer» |
| `terraformacion/pruebas.md` (borrador) | CA-94h acotado al contenido que cabe; CA-94i nuevo para el que no cabe |

## Sin efecto
- ADR y registro TR: ninguna coincidencia cita esta regla de acopios en cierres (TR-terra-002 y TR-terra-008 tratan la entidad del escalón, que no cambia).
- `data/`: sin valores nuevos.

## Queda por propagar (producción y código, no tocados)
- Terraformación, historias 016c, 016c-1 y 016c-2, épica y tests: comprobar que cubren CA-94i (la sesión r196 trabaja ahí).
- Caminos, historia 024c: su `[PREGUNTA]` sobre el texto de CA-60 queda resuelta.
- Índices, si `/indexar-docs` refleja fechas.

## Observaciones para la principal
- `[PREGUNTA]` D124 dice «hasta que haya sitio», pero no dice si el cierre se vuelve a intentar solo cuando lo haya o si hace falta otro encargo (la regla 12 solo quita un escalón con un encargo posterior). No se ha decidido aquí.
- Otros criterios de `caminos/pruebas.md` citan «celda de 1 m» o usan `A_celda` = 1 m² (p. ej. CA-53f); quedan fuera de este cambio.

Verdict: COMPLETE
