---
titulo: Impacto de D1 (relleno bajo agua) y D4 (solución exacta del acuífero)
sistema: agua/hidrologia
estado: borrador
fecha: 2026-12-12
relacionados:
  - production/informes/decisiones-2026-12-12.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/agua/hidrologia/pruebas.md
---

# Impacto de D1 y D4

Origen: decisiones del usuario del 2026-12-12. Aplicado en modo admin; los documentos aprobados siguen aprobados.

## Cambios aplicados

| Documento | Cambio |
|---|---|
| Hidrología, regla 15 (D1) | El agua desplazada por un relleno ya no sube en el acto la lámina conectada: se queda en la celda y sale por las caras en los pasos siguientes |
| Hidrología, «Casos límite» (D1) | El caso de relleno y muro se parte en dos; solo cambia el de relleno |
| Hidrología, F5 (D4) | El ejemplo pasa de 1.000 a 995 m³ y del 39 % al 38 % del caudal de verano (995 / 2.592). La solución exacta queda fijada en el texto |
| `pruebas.md`, CA-19c (D1) | Reescrito para el nuevo comportamiento |
| `pruebas.md`, CA-14a (D4) | 995 m³ en un día natural |
| Historia hidrología 007 (D1) | Quitada la `[PREGUNTA]` |
| Historia hidrología 023 (D4) | Quitada la `[PREGUNTA]` |

No cambian en F5: 0,012 m³/s (995 / 86.400 = 0,0115) ni «la cuarta parte» del tramo de 50 ha.

## Sin efecto

- **`agua-nucleo.md` §7 y pruebas de obstáculos:** ya describían lo que fija D1.
- **ADR-0013 D6:** ya fijaba la solución exacta. Ningún ADR recogía H-D6.
- **Terraformación:** el contrato está en la regla 15 de hidrología; su especificación no describe cómo sube el agua desplazada.
- **Edificios, obras hidráulicas y TR-agua-011:** solo dicen que el agua desplazada se conserva, que sigue siendo cierto.
- **`data/`:** sin claves afectadas.
- **Épica `hidrologia.md`:** reclamada por r5-cierre; no se ha abierto ni editado.
- **`revisiones.md` y spikes:** son historial; no se reescriben.

## Pendiente

1. **[PREGUNTA] Muro levantado en celdas con agua.** La regla 15 solo trata el relleno; del muro dice que sus celdas son estancas y cuentan con la cota de su coronación. El caso límite (agua que sube en el acto a las celdas conectadas) lo trataba junto al relleno, y por ser dudoso **no se ha cambiado**. `agua-nucleo.md` §7 trata muros y rellenos igual (cota subida, el agua sale por las caras), así que hoy el caso límite y el núcleo discrepan.
   - **Recomendada:** aplicar D1 también al muro (una sola regla y lo que ya hace el núcleo).
   - Alternativa: mantener la subida en el acto para el muro, que exige una operación propia en el solver.
2. **Menor, sin cambiar:** F5 dice que la relación acuífero/caudal es la misma con cualquier `dias_por_estacion`. Con la solución exacta y sin percolación, la media por día natural de un día de juego de 6,09 días naturales es de unos 970 m³, no 995. El ejemplo se refiere a un solo día natural.
