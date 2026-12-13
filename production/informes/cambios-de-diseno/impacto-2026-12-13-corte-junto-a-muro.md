---
titulo: Impacto de D65 (excavar junto al lado alto de un muro)
sistema: mundo/terraformacion
estado: borrador
fecha: 2026-12-13
relacionados:
  - production/informes/decisiones-2026-12-12.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
---

# Impacto de D65

Origen: decisión D65 del usuario. Aplicado en modo admin; la especificación sigue aprobada.

**Antes:** cualquier corte en una celda vecina del lado alto de un muro terminado daba `muro_sin_apoyo`.
**Ahora:** solo si la cota resultante queda por debajo de la coronación del segmento en esa zona. Hasta la coronación incluida se puede cortar.

No cambian: el corte bajo la base (celdas del muro y vecinas), las paredes de roca, el talud (regla 8) ni las excepciones de encargo, lote y camino.

## Alcance de la comprobación

Búsqueda por texto (lado alto, coronación, `muro_sin_apoyo`, apoyo, CA-48) en `docs/`, `production/stories/terraformacion/`, `production/epics/`, `data/` y el archivo de tests de apoyo. Se leyeron solo los fragmentos que coinciden. Sin build ni tests.

## Cambios aplicados

| Documento | Cambio |
|---|---|
| Terraformación, regla 9 («Qué le quita el apoyo a un muro») | La vecina del lado alto solo cuenta si queda por debajo de la coronación |
| Terraformación, «Casos límite» (muro o pared ajenos) | Misma precisión |
| Terraformación `pruebas.md`, CA-48 | (e) con terreno a 103 y corte a 101,9: no construible. Nuevo (f): corte a 102, construible |
| Terraformación `revisiones.md` | Entrada del cambio |

## Pendiente de aplicar

**`interfaz/herramientas-de-trazado/especificacion.md`** (aprobado; fuera del encargo), tabla de motivos, fila «Huella de un encargo…»:
- Antes: «excava bajo su base o, en un muro, junto a su lado alto (`muro_sin_apoyo`)»
- Después: «excava bajo su base o, en un muro, junto a su lado alto por debajo de la coronación (`muro_sin_apoyo`)»

## Historias afectadas

| Historia | Efecto |
|---|---|
| 012-2 (muro terminado y apoyo) | Obsoleta en el detalle «vale cualquier corte, aunque no baje de la coronación» y en CA-48 (e); falta CA-48 (f). La tiene reclamada la sesión r121-tierra |
| 016 (cierres) | Revisar: un cierre que corta junto al lado alto sin bajar de la coronación ya se encarga, en vez de dejar escalón abierto |
| 020 (aceptación de extracción, CA-95) | Revisar al implementarla: la consulta acepta esos cortes |
| 014a (encargos de un camino, CA-78) | Sigue valiendo; si su test de «corte que quita el apoyo» es en el lado alto, debe bajar de la coronación |
| 012b (demoler), 013 (paredes de roca), 019 (lotes), 025 (revalidación) | Sin efecto |

## Requisitos, ADR, datos y tests

- **Requisitos:** TR-terra-002 (entidades e invalidación), el de las historias 012-2 y 016; su texto no cambia. Ningún ADR, clave de `data/` ni identificador afectado.
- **Minería:** regla de física del tajo y CA-14 siguen valiendo; delegan en terraformación.
- **Tests:** los casos actuales de `WallSupportTests` en el lado alto cortan por debajo de la coronación y siguen valiendo. Falta el de CA-48 (f).

## Nota para la implementación

En ladera, una vecina del lado alto puede tocar segmentos con coronaciones distintas. La regla dice «el segmento del muro en esa zona», como ya se decía para la base: el código debe fijar el mismo criterio para las dos cotas.
