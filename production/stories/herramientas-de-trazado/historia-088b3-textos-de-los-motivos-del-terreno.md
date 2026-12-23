# Historia 088b3: Textos de los motivos del plano de terreno

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 087)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683: añade `segment_not_excavated` de la zanja; ya no espera a la 088b)

## Contexto
**Origen**: revisión previa de r680 (hallazgos 2 y 5). Hoy no existe en `src` ninguna correspondencia de los códigos de `WorkOrderRejections` con los identificadores del glosario, y `PlanMarkModel.ReasonKeys` (`src/Presentation/Tools/PlanMarkModel.cs:40-60`) es solo de caminos: un motivo de terreno caería en `tools.reason.unknown`.
**Quién da cada cosa**:
- **Código → identificador** (Simulation): `WorkOrderRejections.IdOf(ReasonCode)` en `ConfirmWorkOrder.cs`, añadido por la 087 (los 10 códigos del glosario; el 11, `wall_too_low`, lo añade la 088d0 en la misma tabla).
- **Identificador → texto** (Presentation): `TerrainRejectionTexts.Of(string id)` (nuevo, aquí) devuelve `tools.reason.<id>`; lo usan el resumen y el dibujo del terreno (088c0). No toca `PlanMarkModel` (de caminos). Un id desconocido (de un mod) da `tools.reason.unknown`.
- **Recuento por parte**: lo da el resumen genérico `PlanSummary`; no cambia.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3 (tabla: «tramo sin excavar») y 5 (texto de cada motivo); `mundo/terraformacion` (aprobada), tabla de motivos.
**Pruebas**: CA-76 (la parte de texto), CA-18 (texto de «no cambia nada»), CA-59c (texto del aviso).
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0027 (aprobado), textos; ADR-0011 (aprobado), `Presentation` sin Godot.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] `TerrainRejectionTexts.Of` da una clave distinta para `plan_changes_nothing`, `segment_not_excavated` (su texto lleva el parámetro del motivo, la superficie sin excavar: «tramo sin excavar ({0} m²)»; nunca casillas, D37), cada uno de los 10 ids de `WorkOrderRejections` (recorridos con `IdOf` sobre los códigos 1-10), `wall_too_low` y `wall_too_high`; uno desconocido da la general. Test antes que la implementación (aserción que falla: la clave de `overlaps_work_order`).
- [ ] Las dos lenguas (`en`, `es`) tienen todas esas claves (el validador de textos de `Presentation` en verde).
- [ ] `wall_too_low` se comprueba aquí por su clave de texto, no por su código (el código 11 no existe hasta la 088d0, que añade el test por código).

## Archivos
Producción: 3 (≤ 5).
- src/Presentation/Tools/TerrainRejectionTexts.cs (nuevo)
- data/locale/en/tools.po
- data/locale/es/tools.po
Tests: `tests/Presentation.Tests/Tools/TerrainRejectionTextsTests.cs` (nuevo); la prueba de arquitectura gana `WorkOrderRejections` en su lista.

## Fuera de alcance
- La barra de opciones y los textos de las subherramientas que no están en H3.

## Deuda
- `comprobar-deuda.ps1`: ninguna EXACTA de estos archivos.

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak. Como cambia `data/locale`, la sesión pasa también las lentas de `Content`.

## Dependencias
- Depende de: 087 (`IdOf`).
- Desbloquea: 088c0, 088c.
- En paralelo con: 088b y 088b2 (otros archivos). En serie con cualquier historia que toque `data/locale/*/tools.po`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es de la 088c)
- [ ] /revisar-codigo aprobado.
