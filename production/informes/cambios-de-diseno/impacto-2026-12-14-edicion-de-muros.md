---
titulo: Impacto de la edición y el apilado de muros (D80 a D89)
sistema: mundo/terraformacion
estado: borrador
fecha: 2026-12-14
relacionados:
  - production/informes/decisiones-2026-12-12.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
---

# Impacto de D82 a D89 (y nota de D80)

Aplicado en modo admin con aprobación explícita del usuario; los documentos aprobados siguen aprobados. Sin build ni tests.

## Cambios aplicados

| Documento | Cambio |
|---|---|
| Terraformación, especificación | Regla 1; regla 9 (muro libre como excepción, D81); reglas 9a, 9b y 9c nuevas; regla 12 (muros al cancelar); estados; F5; casos límite; interfaz; preguntas M1 a M6 |
| Terraformación, `pruebas.md` | CA-62 y CA-73 reescritos; CA-100 a CA-116 nuevos |
| Terraformación, `revisiones.md` | Entrada del cambio |
| ADR-0001 | Nota de D80 (sin GPU capaz, el agua en el procesador) |
| Historias | 027 a 035 nuevas; épica; la 022 enlaza la 035 |

## Lo que cambia respecto al código

| Hoy | Ahora | Historia |
|---|---|---|
| El muro nace de un desnivel (`WallPlan.Of`) | Muro libre con altura pedida | 027 |
| Un encargo no admite dos muros en una celda (`ConfirmWorkOrder.CheckWalls`) | Se mantiene; apilar es un encargo aparte | 034 |
| Otro encargo puede poner un muro sobre uno terminado, desde el suelo (superpuestos) | Se rechaza salvo apilado | 027 |
| El lado alto se fija al dibujar | El muro libre lo toma del primer relleno | 028 |
| Cancelar retira el muro sin lados (`WallsHoldingNothing`) | Se queda | 029 |
| No hay edición; solo demoler | Subir, bajar, recortar, ampliar | 030 a 033 |
| El material de un muro se cuenta por la sección entera (`CommittedEarth.WallNeeds`) | En una edición, solo lo añadido | 030-2 |
| `WallDemolition` supone un muro por celda y encargo | Con pilas, además el bloqueo de lo de abajo | 035 |

## Afectado sin cambiar (fuera del encargo)

| Documento o cosa | Qué falta |
|---|---|
| `interfaz/herramientas-de-trazado` (aprobada) | Reglas 17, 23, tabla de acciones y de motivos, fichas: herramienta de edición, apilar y muro libre (hoy el muro suelto pide las cotas de los dos lados). Sus `pruebas.md` |
| Glosario de identificadores | Propuestos: `terraforming.edit_wall`, `wall_too_high`, `cell_already_walled`, `stone_over_wood`, `wall_carries_load` |
| Archivos de idioma (ADR-0027) | Textos de esos motivos, con la herramienta |
| Registro TR | TR-terra-002 sin cambio de texto; TR-agua-014 («GPU obligatoria») contradice D80, como la especificación de la nota del ADR-0001 |
| `docs/20-arquitectura/agua-nucleo.md` | Repite «GPU obligatoria»; revisar con D80 |

## Requisitos, ADR, datos y tests

- **ADR:** ADR-0008 (la subida por celda es la coronación más alta: vale para pilas), ADR-0006 y ADR-0012 (el estado de los muros crece; lo cubre la 022), ADR-0016 y ADR-0017 (dibujo de muros libres y apilados) sin cambio de texto.
- **`data/`:** sin claves nuevas. Los límites de la pila salen de `max_wall_height_m`.
- **Historias implementadas obsoletas en parte:** 015 (muro sin lados), 012-1 (altura solo por desnivel). 012b-3 sigue válida (D81).
- **Historias sin implementar:** 016 (un cierre ya no encuentra muros retirados), 019-2 (cancelar un lote deja sus muros), 020 y 025 (apoyo con muros sin lado alto) revisarlas al implementarlas; 013 sin efecto.
- **Tests que cambian:** `Cancel_FinishedWallsWithNothingDoneAtTheirSides_RemovesThem` y `Cancel_AWallWithOneSectionBesideAFinishedSegment_KeepsOnlyThatOne` (029).

## Preguntas abiertas

M1 a M6 de la especificación, todas con la recomendada aplicada. M1 es la única que deshace una decisión anterior (2026-11-23, «muro sin lados»).
