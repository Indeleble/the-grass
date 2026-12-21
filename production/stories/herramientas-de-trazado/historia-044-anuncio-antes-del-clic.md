# Historia 044: El anuncio antes del clic (qué unión hará el imán)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Rama**: sesion/r570-044
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`: el usuario pide feedback visual del enganche. Esta historia decide qué se anuncia (sin Godot); la 045 lo pone en pantalla.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 «Anuncio antes del clic»: «unión en T», «cruce en X», «unión a nodo (3 → 4 ramas)», «prolongar camino», «cerrar anillo» o «no se puede unir aquí», con su motivo; «Trazar desde lejos» («acércate para unir»); Requisitos visuales «Imán y uniones» (icono y texto). `pruebas.md`: con `union_ramas`, el anuncio es `union_nodo{n→n+1}` (CU-04).
**ADR**: ADR-0016 (aprobado) D6 (geometría síncrona en el fotograma: las causas del límite de la unión salen de `JunctionLimits`, la misma función que el evaluador) y D10; ADR-0027 (aprobado): textos en `data/locale`.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H044-1: una función sin Godot (nombre provisional `MagnetAnnouncement.Of`) da, para el ancla de la 043 y el trazo en curso, una de estas clases, con su icono y su clave de texto: T (ancla en un tramo), X (el tramo nuevo cruza un tramo), unión a nodo con el número de ramas antes y después, prolongar (ancla en el extremo de un camino de 1 rama), cerrar anillo (ancla en el primer nodo del trazo en curso, con ≥ 3 nodos), acércate para unir (CA-H043-4) o no se puede unir (con el motivo).
- [ ] CA-H044-2: «no se puede unir aquí» sale con `junction_branches` si el nodo pasa de `union_ramas_max` (`union_nodo{5→6}`, CU-04) y con `junction_angle` si la rama nueva queda a menos de `union_angulo_min_grados` de otra (CU-01, CU-04), con la misma función de límites que el evaluador; un anillo de 2 nodos sale con `min_ring` (CU-11).
- [ ] CA-H044-3: sin ancla no hay anuncio.
- [ ] CA-H044-4: `data/locale/en/tools.po` y `data/locale/es/tools.po` tienen las claves `tools.snap.t_junction`, `tools.snap.crossing`, `tools.snap.node_join` (con los dos números), `tools.snap.extend`, `tools.snap.close_ring`, `tools.snap.cannot_join` y `tools.snap.zoom_in_to_join`; el validador de idiomas sigue en verde. `[PREGUNTA: aplicada la recomendada: nombres de clave en inglés británico; el texto en español es el de la regla 11]`

## Archivos
Producción: 3, recontados contra `a79dbf7d`.
- src/Presentation/Tools/MagnetAnnouncement.cs (nuevo)
- data/locale/en/tools.po
- data/locale/es/tools.po

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción y **Verde final**.

**Fallo inicial** (firmas que compilan, `Of` y `Arguments` con `NotImplementedException`; las claves aún no están en `tools.po`):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~MagnetAnnouncementTests" -m:1`
```
Con error! - Con error: 24, Superado: 0, Omitido: 0, Total: 24
OnANodeOfTwoBranches_JoinsItFromTwoToThree: System.NotImplementedException
EveryKeyOfTheAnnouncement_HasATextInEachLanguage(key: "tools.snap.node_join"): 'tools.snap.node_join' has no text in 'en'.
TheTextOfAJoinToANode_HasTheBranchesBeforeAndAfter(language: "es"): la clave no existe todavía (sin entrada que leer)
```

## Dependencias
- Depende de: 043; caminos 005 (Hecha: límites). En serie por `tools.po` con 041.
- Desbloquea: 045.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 045.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
