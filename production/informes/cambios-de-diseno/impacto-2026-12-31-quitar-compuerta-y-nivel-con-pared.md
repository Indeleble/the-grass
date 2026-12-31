---
titulo: Impacto del cambio — quitar una compuerta y «a nivel» con pared
sistema: agua/obras-hidraulicas
estado: borrador
fecha: 2026-12-31
relacionados:
  - production/epics/acequias-que-riegan.md
  - docs/10-sistemas/agua/obras-hidraulicas/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md
---

# Impacto del cambio de diseño

Sesión `r1245-dos-decisiones` (admin, sin subagentes: la revisión de `technical-director` queda **NOT ASSESSED**). El usuario aprobó las dos decisiones el 2026-12-31. No se ha compilado nada.

1. **Una compuerta se puede quitar sola.** El borde queda cerrado y la acequia no se toca.
2. **«A nivel» con pared.** El fondo va a la altura de la punta más baja y la pared salva la hondonada de en medio, hasta su máximo. Cierra S1 de `impacto-2026-12-31-sentido-del-agua.md`.

## Aplicado

| Documento | Qué cambia |
|---|---|
| Obras hidráulicas | Reglas 3 y 6, Estados, F1 (fórmula y ejemplos), casos 8 y 20, Requisitos de interfaz |
| `pruebas.md` de obras | Nuevos CA-72 (a nivel con pared) y CA-73 (quitar una compuerta) |
| Extensión de trazado | Reglas 32 y 33, estados y fichas |
| `pruebas-extension.md` | CE-34 (la ficha también la quita) y nuevo CE-105 (poner y quitar la pared a nivel) |
| Historias | Nueva 043. Cambian 001, 005, 017, 027, 028, 037 y 041, y 015h y 016e de obras |

**Deducido, no dicho por el usuario:** al quitar una compuerta que va a través, la cara queda como canal abierto (o conducto abierto bajo un muro). Una cara sin compuerta ya es eso (ADR-0020, D1). Se quita desde su ficha, como la acequia. Las cifras de CA-72, CA-73 y CE-105 las ha redactado esta sesión.

## Puntas y esquinas (decidido)

«El borde queda cerrado» chocaba con la regla 3 en una punta o una esquina, donde el agua sale sola si el terreno de fuera está más bajo. **Decisión del usuario, 2026-12-31:** al quitar la compuerta vuelve a valer la regla 3, como si nunca hubiera estado.

Aplicado por `r1247-compuerta`: regla 6 de obras, CA-73, ficha 043 (criterio nuevo; queda `Bloqueada (007)`) y la épica. La 017 y la 027 esperan a la 043 y no cambian.

## Sin decidir, sin efecto en el MVP
- Qué pasa con el material de una compuerta quitada: `construccion/obras`, regla 10, solo lo dice de la pasarela. Hoy la compuerta no gasta material (D129).

## Sin efecto
- ADR-0020: la apertura de 1000 sin compuerta (D1) y «a nivel» como toma en la primera cara (nota de D2) siguen valiendo.
- Riego, cámara y controles, requisitos técnicos, `data/`, código y hash.

Verdict: **COMPLETE**.
