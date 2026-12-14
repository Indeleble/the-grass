# Historia 019: Consultar un sitio: selección del punto y modelo de la ficha

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 010)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114 (ficha de consulta).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 16 («Consultar un sitio»: sin herramienta, resalta la celda bajo el cursor y abre su ficha) y la acción «Consultar un sitio» de la regla 2; `interfaz/camara-y-controles` (aprobada), reglas 12 y 13 (seleccionar, soltar) y «Si lo seleccionado desaparece»
**Requisitos**: TR-trazado-008
**ADR**: ADR-0011 (aprobado): el modelo de vista de la ficha vive en `Presentation`; ADR-0010 (aprobado): la ficha lee la misma publicación que el resto de la vista.
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

Es el marco de la ficha: qué sitio está consultado, cuándo se abre y se cierra y qué secciones tiene. Cada sistema dueño aporta su sección; aquí solo entra la que ya se puede llenar con lo publicado.

## Criterios de aceptación
- [ ] CA-H019-1: sin herramienta, «consultar un sitio» sobre un punto del suelo selecciona su celda y abre la ficha; con una herramienta activa, la acción no actúa (regla 2).
- [ ] CA-H019-2: sin punto bajo el cursor (cielo, fuera del mapa) no se abre nada; «volver» o un clic en el cielo cierra la ficha y suelta la celda.
- [ ] CA-H019-3: la ficha se compone de secciones de dueños (una interfaz por sección, que da líneas con clave de texto y argumentos, ADR-0027); el orden de las secciones es fijo.
- [ ] CA-H019-4: primera sección, «suelo y agua»: la cota del suelo de la celda y la profundidad del agua de hoy, leídas de la réplica de la vista (`View/`); se actualiza con cada publicación y, en pausa, sigue con la última.
- [ ] CA-H019-5: abrir una herramienta cierra la ficha del sitio.

`[PREGUNTA: aplicada la recomendada: el modelo de la ficha va en src/Presentation/Tools/ porque su regla es de la especificación de herramientas; si crece con fichas de colonos u objetos, se pide una carpeta propia]`

## Archivos
- src/Presentation/Tools/SiteInspection.cs (nuevo)
- src/Presentation/Tools/ISiteSection.cs (nuevo)
- src/Presentation/Tools/GroundAndWaterSection.cs (nuevo)
- tests/Presentation.Tests/Tools/SiteInspectionTests.cs (nuevo)

## Fuera de alcance
Las secciones de caminos, escalón y clima (021, bloqueada); la ficha de un tramo o de un muro (regla 16 y muros 005); seleccionar objetos superpuestos.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 010 (saber si hay herramienta activa).
- Desbloquea: 020; de los muros, 005 (la ficha del muro usa el mismo marco).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
