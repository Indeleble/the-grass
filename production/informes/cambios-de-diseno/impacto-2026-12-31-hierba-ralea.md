---
titulo: Impacto — la hierba ralea al alejarse del agua
sistema: ecologia/vegetacion
estado: borrador
fecha: 2026-12-31
relacionados:
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - production/stories/vegetacion/historia-040b-la-hierba-ralea-al-alejarse-del-agua.md
---

# Impacto: la hierba ralea al alejarse del agua

## Cambio
F1, «Provisional para el MVP»: H junto al agua (d ≤ 4 m) pasa de 60 % a 15 %. No cambian 4 m, 12 m ni el 10 % de suelo seco. Aprobado por el usuario el 2026-12-31 y aplicado en modo admin.

## Afectado (búsqueda por texto en `docs/`, `production/epics` y `production/stories`)
| Qué | Estado | Acción |
|---|---|---|
| Especificación de vegetación, F1 y preguntas abiertas | Cambiado | Aplicado |
| `pruebas.md` de vegetación | Faltaba el criterio | CA-71 añadido; CA-17, 18, 47 y 59 no cambian |
| Plantas leñosas (aplazadas) | Revisar al hacerlas | Anotado en F1: no leen la humedad provisional |
| Historia 040b | Lista | Puede empezar |
| `data/ecology/vegetation/vegetation.jsonc` y sus tests | Obsoletos | Los cambia la 040b |
| Hierba inicial (021b) y ritmo de crecimiento | Cambian con el dato | Descrito en la 040b; soak y captura |
| Historias 040b-2 y 040b-3 | Sigue valiendo | Ninguna |
| Historias 040 y 029 (Hechas), 041 y 041b | Sigue valiendo | Ninguna: el 60 de la 040 queda como registro y como valor de migración de la versión 1 |
| TR-agua-017, ADR-0007 y ADR-0013 | Sigue valiendo | Ninguna |
| Informe `zanjas-estrechas-2026-12-29.md` | Sigue valiendo | Habla de 4 y 12 m, que no cambian |

## Pendiente
`[PREGUNTA: aplicada la recomendada]` Solo el dato. Que ralee igual en arena y grava cambiaría F8, CA-59 y CA-70.

Sin revisión de `technical-director` (sesión sin subagentes).
