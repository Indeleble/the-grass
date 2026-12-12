---
titulo: Impacto de D6 (muro levantado en celdas con agua)
sistema: agua/hidrologia
estado: borrador
fecha: 2026-12-12
relacionados:
  - production/informes/decisiones-2026-12-12.md
  - production/informes/cambios-de-diseno/impacto-2026-12-12-relleno-y-acuifero.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
---

# Impacto de D6

Origen: decisión D6 del usuario (2026-12-12). Cierra la pregunta 1 pendiente del informe de D1 y D4. Aplicado en modo admin; la especificación sigue aprobada.

## Alcance de la comprobación

Búsqueda por texto (muro, relleno, agua desplazada, CA-19c, H-D6) en `docs/10-sistemas/`, `docs/20-arquitectura/`, `docs/40-decisiones/` y `production/`. Se leyeron solo los fragmentos que coinciden. Sin build ni tests.

## Cambios aplicados

| Documento | Cambio |
|---|---|
| Hidrología, regla 15 | Nueva viñeta «Muro levantado en celdas con agua»: como el relleno (D1) |
| Hidrología, «Casos límite» | El agua desplazada por el muro ya no sube en el acto la lámina conectada: se queda en la celda y sale por las caras |

## Propuestas en rutas reclamadas por r15-fix-agua (sin aplicar)

1. **`agua/hidrologia/pruebas.md`** (aprobado): caso nuevo tras CA-19f.
   > | CA-19i | GIVEN una depresión con 1 m de agua y un muro levantado en una de sus celdas con la coronación por encima del agua WHEN se aplica y pasan los pasos THEN en el cambio de cota el agua de la celda del muro se queda en ella y la lámina de las demás no cambia; en los pasos siguientes sale por sus caras hasta que, en reposo, la celda queda seca; no se pierde agua en ningún paso (± ε_v) | Regla 15 (muro con agua; D6) | Lógica |
2. **Historia hidrología 007**: añadir CA-19i junto a CA-19c (mismo mecanismo de cota editada; D6).

## Sin efecto

- **`agua-nucleo.md` §7:** ya trata igual muros y rellenos; la discrepancia con el caso límite desaparece.
- **CA-19h:** el agua responde desde la fase 2 del paso, sigue valiendo. **CA-19f:** muro ya levantado, sigue valiendo.
- **Terraformación:** solo dice que se puede levantar un muro dentro del agua; la respuesta del agua es de hidrología.
- **Edificios:** los tramos esperan «Bajo agua»; solo dice que el agua desplazada nunca se pierde.
- **Obras hidráulicas:** el conducto bajo muro se traza por un muro ya existente; no cambia.
- **ADRs, TR, `data/`, épica de terraformación:** no se ha encontrado nada que suponga la subida en el acto.
- **`revisiones.md`:** historial; no se reescribe.

## Preguntas abiertas

Ninguna.
