# Historia 026: Sección del canal profundo (C4, D5)

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r34-generacion
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 2 y F4 (V19). La regla 2 ya recoge la sección y V19 está retirada (`production/informes/cambios-de-diseno/impacto-2026-12-12-canal-profundo.md`).
**Pruebas**: `pruebas.md` de generación, CA-07b, CA-12d, CA-12f y CA-27
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D2 y D9 (aprobado)
**Diagnóstico**: `production/informes/revisiones/diagnostico-generacion-garantias-2026-12-12.md`, sección D5
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinismo; la salida que cambia sube `GeneratorVersion`.
- Prohibido: relajar un criterio para que pase.

## Solución recomendada (aplicar cuando la especificación la recoja)
`[PREGUNTA: aplicada la recomendada]`
- Pared del cauce en una celda hasta 2 m·tan(`pendiente_natural_max_grados`) (con margen, unos 0,65 m) y, desde ahí, talud hacia fuera con la pendiente de cruce (0,9·tan `pendiente_orilla_cruce_max_grados`, unos 0,157 m por celda). Con 1 m de hondo salen unas 3 celdas por lado; con los datos base (0,5 m) no hay talud y el relieve no cambia.
- El mismo talud en las paredes de la conexión de la charca.
- La boca de las ramblas sigue el talud.
- La banda protegida del lecho seco (`MapFinishing.Pieces`) se ensancha al talud más la orilla llana; las celdas del talud tienen forma de lecho seco.
- Se revisa V19 (historia 003), que pierde su razón de ser, y se avisa a hidrología de que cambia la sección.
- Alternativa descartada: talud a 20° y redefinir dónde empieza la orilla en CA-12d.

## Criterios de aceptación
- [ ] CA-27: con `profundidad_cauce_m` = 1 y `ancho_cauce_m` = 6 los datos se aceptan y se cumplen CA-12d y la función de garantías en las semillas de prueba (se quita el `Skip`).
- [ ] CA-07b y CA-12f se cumplen con el canal profundo.
- [ ] Con los datos base el relieve no cambia; `GeneratorVersion` sube.

## Archivos
- src/Simulation/MapGeneration/ChunkRelief.cs
- src/Simulation/MapGeneration/StartPond.cs
- src/Simulation/MapGeneration/DryStreams.cs
- src/Simulation/MapGeneration/MapFinishing.cs
- src/Simulation/MapGeneration/ValleyProfile.cs (quizá)

## Fuera de alcance
- El agua asentada (021).

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que la implementación.

**Fallo inicial** (`dotnet test TheGrass.sln -c Release --filter "FullyQualifiedName~DeepNarrowChannel"`):
- `Load_ADeepNarrowChannel_IsAccepted`: rechazado por V19.
- `Guarantees_HoldWithADeepNarrowChannel`: `valle-1: CA-27 (6597): step of 10000` y `CA-12f (8775): steep earth`.

## Dependencias
- Depende de: cambio de la especificación; historias 023 a 025
- Desbloquea: historia 019

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
