# Impacto: especificación de partida/inicio-y-fin (2026-11-29)

Origen: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (borrador; decisiones del usuario del 2026-11-29, todas las recomendadas). Aplicado en modo admin por la principal.

| Documento | Cambio |
|---|---|
| colonos/ciclo-de-vida | Regla 14 y dependencias enlazan inicio-y-fin. Orden nuevo: la extinción es definitiva y el hijo no se crea en el mismo paso |
| colonos/necesidades | Dependencia enlazada; sin cambio de reglas |
| colonos/trabajo | Dependencia enlazada (`aforo_inicial_campamento` = 12); sin cambio de reglas |
| mundo/generacion-del-mapa | Dependencia enlazada; pantalla de creación y semilla propuesta son de inicio-y-fin; la simulación no admite semilla vacía (la repone `src/Game`) |
| interfaz | README anota como pendientes las pantallas de creación de partida y de final (sin carpetas nuevas) |

## Comprobación de `nopalera_plantas_min` (160)
No existe en `mundo/generacion-del-mapa`. Lo define `produccion/recoleccion` (junto con `nopalera_radio_m`; su validación V22 está como «propuesta» y la nopalera de arranque es una propuesta a generación). Los parámetros de arranque propios de generación son `lena_arranque_min_m3`, `plantas_arranque_max` y `arranque_max_por_ha`. Pendiente de decidir (no se inventa): si generación incorpora la nopalera con ese nombre o inicio-y-fin lo cita desde recolección.

## Pendiente
- Caso 4 de ciclo-de-vida y sus pruebas (CA) deberían cubrir la extinción frente a nacimiento; `pruebas.md` no se ha tocado.
- Los documentos aprobados tocados conservan `estado: aprobado`; revisar si el usuario quiere volver a pasarlos por revisión.
