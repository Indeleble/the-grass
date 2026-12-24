# Historia 107: El aspecto del plano y de la marca de órbita sale de `data/`

> **Épica**: herramientas-de-trazado
> **Estado**: Implementada
> **Tipo**: Datos
> **Origen**: deuda TD-519 (`.claude/rules/sesiones.md`, «Antes de integrar, todo lo solucionable»)

**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado` (aprobada), reglas 3, 7 y 11. **ADR**: ADR-0007 D11 (datos de presentación) y ADR-0017 D9.

**Definición de hecho** (CLAUDE.md): build sin warnings y tests en verde, con el test antes que la implementación; captura revisada por el usuario. La simulación no cambia: sin soak.

## Criterios de aceptación
- [x] Los colores del plano, sus opacidades (también la atenuación 0,45 del plano pendiente y el borde del fantasma), los tonos de borde y trama, el paso de la trama, los textos sobre el plano y la marca de órbita (color, opacidad, radio, grosor) están en el bloque `plan_view` de `data/game/tools/drawing.jsonc`, con esquema.
- [x] Un valor fuera de rango o mal escrito se rechaza al cargar, con su clave.
- [ ] Captura (la revisa el usuario, junto con las de 094 y 095): el plano y la marca de órbita se ven como antes. Los colores se redondean a `#rrggbb` (menos de 1/255 de diferencia).

## Notas
- Siguen en el código, con su comentario: la altura sobre el terreno (evita el parpadeo) y el tamaño en píxeles de la textura de las tramas.
- El bloque va en `drawing.jsonc` y no en una tabla nueva porque `BaseGameContent.cs` estaba reclamado por `r748-errores-ciclo`.
- Supera el presupuesto de archivos con permiso del encargo.
- Refactors aparte: `PlanMarkBuilder.cs` y `TerrainToolSetup.cs` salen de dos clases que pasaban del tamaño. La salida de `PlanMaterials.cs` quedó dentro del commit funcional del cableado.
- Cambio de esquema: `plan_view` es obligatorio; `schema_version` sigue en 1, sin migración (datos de presentación del juego base, sin mods que los escriban todavía).

## Evidencias
- **Fallo inicial** (commit `b13b3bd4`): `BaseData_PlanView_HasTheStartingValues`, `Assert.Equal() Failure: Expected PlanViewParameters {…} Actual: null`; los 5 casos de rechazo, `Assert.NotNull() Failure`.
- **Verde final**: `Simulation.Tests` `~Content` 2092/2092 y `~Architecture` 494/494; `Presentation.Tests` `~Tools` 638/638; `src/Game` compila sin avisos; `dotnet format --verify-no-changes` sin cambios. Arranque headless del juego sin errores de los archivos tocados.

## Revisión de código
Autorrevisión sin cambios obligatorios; falta la revisión independiente previa a la integración.
