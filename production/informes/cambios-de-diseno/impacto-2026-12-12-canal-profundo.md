# Impacto del cambio de diseño: sección del canal profundo (D5)

- Fecha: 2026-12-12. Sesión admin sin usuario delante.
- Origen: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobada). Decisión D5 de `production/informes/decisiones-2026-12-12.md`; solución de `production/informes/revisiones/diagnostico-generacion-garantias-2026-12-12.md`.
- **El detalle de la sección es la recomendada aplicada**, no una decisión del usuario: pared de una celda hasta el máximo admisible, talud hacia fuera con la pendiente de cruce y retirada de V19. El usuario decidió solo que las orillas se abren en talud hacia fuera y que no se relajan CA-12f ni CA-07b.

## Qué ha cambiado
| Sitio | Cambio |
|---|---|
| Regla 2 | Viñeta nueva «sección de las orillas»; incluye la conexión de la charca y la boca de las ramblas. La excepción de la boca ya no cita V19 |
| F4 | V19 retirada (se conserva el número); ejemplo y columnas de Parámetros sin ella |
| `pruebas.md` CA-27 | Exige además CA-07b, CA-12f y la sección; sin la justificación de V19 |
| `pruebas.md` CA-20 | Exceptúa V19 |

No cambia ningún valor de `data/`. Con los valores propuestos (0,5 m de hondo) el relieve es el mismo.

## Afectado
| Documento o código | Estado | Acción |
|---|---|---|
| `src/Content/MapGenerationRules.cs` (V19) y sus tests en `tests/Simulation.Tests/Content/` | Obsoleto | Quitar V19 en la historia de corrección C4 |
| `ChunkRelief.cs`, `StartPond.cs`, `DryStreams.cs`, `MapFinishing.cs`, quizá `ValleyProfile.cs` | Revisar | Historia C4: sección, conexión, boca y banda protegida del lecho seco (talud más orilla llana). Sube `GeneratorVersion` y hashes |
| `production/stories/generacion-del-mapa/historia-003` (V19) y `019` (CA-27 en `Skip`) | Revisar | Reclamadas por r20: anotar la retirada de V19 y escribir C4 |
| `docs/10-sistemas/agua/hidrologia/` (aprobada) | Aviso | Con más de ~0,65 m de hondo la sección del cauce se ensancha por encima de la pared: menos calado para el mismo caudal, y puede haber agua en celdas de lecho seco por debajo de la orilla (no es Inundado). La cota de orilla (fondo + `profundidad_cauce_m`) no cambia. Con los valores por defecto, sin efecto (pregunta 17 intacta). No se edita |
| `logistica/caminos` | Sigue valiendo | Las orillas siguen siendo llanas o con la pendiente de cruce |
| `mundo/terraformacion`, ADR-0009 | Sigue valiendo | No deciden la sección del cauce (ADR no revisado entero) |
| `docs/20-arquitectura/glosario-de-identificadores.md` | Sigue valiendo | Sin identificadores nuevos |

## Pendiente
- `[PREGUNTA]` en la especificación: con extremos de rango (2 m y 1°) el talud puede no caber en un lecho seco de 60 m.
- No se ha pedido revisión a `technical-director` (sesión sin subagentes).
- La búsqueda de dependientes es por referencia explícita y texto; lo que no coincide queda fuera de la comprobación.
