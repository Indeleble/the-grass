# Historia 020: La ficha del sitio en pantalla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (permiso P-G de 017; espera a 019 y a render 018 y 019)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114 (ficha de consulta).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 16; `interfaz/camara-y-controles` (aprobada), Requisitos de interfaz («Ficha de lo seleccionado: un sitio fijo en pantalla»; 1280×720)
**Requisitos**: TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0027 (aprobado).
**Ensamblado**: Game · **APIs de Godot**: `Control`, `Label`, `MeshInstance3D` (resalte de la celda)

## Criterios de aceptación
- [ ] CA-H020-1: sin herramienta, el clic de «consultar un sitio» resalta la celda con un contorno (no solo color) y abre la ficha en su sitio fijo.
- [ ] CA-H020-2: la ficha muestra las secciones del modelo (019) con sus textos de `data/locale/en` y `data/locale/es`.
- [ ] CA-H020-3: «volver» o un clic en el cielo la cierra; abrir una herramienta también.
- [ ] CA-H020-4: captura a 1280×720 revisada por el usuario.

## Archivos
- src/Game/Tools/SiteSheet.tscn (nuevo)
- src/Game/Tools/SiteSheet.cs (nuevo)
- src/Game/Tools/CellHighlight.cs (nuevo)
- data/locale/en/tools.po (de 017)
- data/locale/es/tools.po (de 017)

## Fuera de alcance
Secciones que necesitan una consulta de la simulación (021).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md).

## Dependencias
- Depende de: 019; render 018 y 019. Comparte los archivos de textos con 017: en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
