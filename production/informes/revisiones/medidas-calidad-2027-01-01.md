---
titulo: Medidas tras la auditoría de calidad
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/informes/revisiones/auditoria-calidad-2027-01-01-arquitectura.md
  - production/informes/revisiones/auditoria-calidad-2027-01-01-codigo.md
  - production/informes/revisiones/auditoria-calidad-2027-01-01-tdd-flujo.md
---
# Medidas tras la auditoría de calidad

Decididas por el usuario el 2027-01-01.

| Id | Medida | Estado |
|---|---|---|
| 1 | `integrar.ps1` bloquea: tope de sin cerrar, revisión de módulo atrasada, simulación o cambios grandes revisados solo por la principal, fallo inicial falso | Hecha |
| 2 | Comprobación de tamaños (métodos 30 líneas, clases 300, 4 parámetros): lo nuevo no se pasa y lo existente no crece. Con Roslyn, solo en los tests (dependencia aprobada). Además, historias para dividir ya: herramientas de dibujo copiadas, `ValleyView.Start` y `WorkOrders` | Por hacer |
| 3 | Test que prohíbe ciclos nuevos entre carpetas de `Simulation` y que crezcan los actuales. Además, historias para deshacer los actuales (hallazgo A1) | Por hacer |
| 4 | Cobertura con Coverlet (dependencia aprobada, solo tests), como informe junto a la batería completa; no bloquea | Por hacer |
| 5 | `src/Game` lo más fino posible: las decisiones van a `Presentation`, con tests, y los revisores lo comprueban. Sin proyecto de tests de `Game` | Por hacer (anotar en los prompts de revisión) |

## Orden
1. Terminar la batería completa y la revisión del módulo de acequias; arreglar lo que salga.
2. Cerrar un lote de historias con el usuario (hay 55 sin cerrar).
3. Medidas 2, 3 y 4: primero las comprobaciones con su línea base, después las historias de división.
