# Historia 017b: El panel de la herramienta, con sus textos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 017a)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-017b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: segunda mitad de la [017](historia-017-selector-y-panel-de-herramientas.md) (D114).
**Permiso**: carpeta `src/Game/Tools/`, concedido el 2026-12-14 (D115).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 (control desactivado con su motivo), 4 (botón de confirmar siempre activo, «3 problemas», «2 avisos»), 5 (resumen del plano); `interfaz/camara-y-controles` (aprobada), regla 15; `interfaz/idioma-y-textos` (aprobada)
**Requisitos**: TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0027 (aprobado).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0027 2026-12-08
**Ensamblado**: Game · **APIs de Godot**: `Control`, `Button`, `Label`, escena `.tscn`

## Criterios de aceptación
- [ ] CA-H017b-1: con una herramienta activa se ve su panel con subherramientas, «confirmar» (siempre activo, con «N problemas» y «N avisos»), «descartar», «deshacer» y «rehacer»; sin herramienta, el panel no se ve.
- [ ] CA-H017b-2: un control con la condición sin cumplir se ve desactivado y dice por qué.
- [ ] CA-H017b-3: el resumen muestra el coste (trabajo y cada material con lo que necesita: `PlanCost` solo trae `ItemId` y `Amount`) a partir del `PreviewResult` que se le entrega, «calculando» mientras no hay resultado actual y el estado de error si la consulta falló; sin plano, vacío.
- [ ] CA-H017b-4: con el diálogo de descartar abierto, nada de debajo actúa (contexto exclusivo).
- [ ] CA-H017b-5: todos los textos son claves en `data/locale/en/tools.po` y `data/locale/es/tools.po`, incluidas `tools.status.calculating`, `tools.status.query_failed`, `tools.summary.*`, `tools.disabled.*` (un motivo por condición) y `tools.discard.*`; los números con plural usan la forma plural de ADR-0027.
- [ ] CA-H017b-6: captura a 1280×720 revisada por el usuario, con un resultado inyectado y con «calculando».

`[PREGUNTA: aplicada la recomendada: se quita «lo que hay» de CA-H017b-3, porque PlanCost no lo trae y nadie publica existencias. Mejora futura, sin historia: mostrar junto a cada material lo disponible, cuando los acopios o los recursos publiquen existencias]`

## Notas de implementación
- El panel es una escena propia que instancia `ToolSelectorBar` (017a) dentro de la misma capa «Ui»; el punto de enganche con el valle es el de 017a (`ValleyView.cs`), ver su `[PREGUNTA]`.
- El panel no lanza consultas: recibe el modelo y emite sus acciones. Quién le da el `PreviewResult` real es 018b-1.

## Archivos
Producción: 5.
- src/Game/Tools/ToolPanel.tscn (nuevo)
- src/Game/Tools/ToolPanel.cs (nuevo)
- src/Game/Tools/ToolSelectorBar.cs (de 017a: instancia el panel)
- data/locale/en/tools.po (de 017a)
- data/locale/es/tools.po (de 017a)

## Fuera de alcance
Dibujar el plano (018a-1 y 018a-2); confirmar contra la simulación y la marca «en cola» (018b-2); opciones de Trazar (modo, ancho, imán).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md).

## Dependencias
- Depende de: 017a; 011 y 012 (hechas). Comparte `ToolSelectorBar.cs`, `tools.po` con 017a: en serie después de ella. Textos en serie con 018a-2, 018b-2, 020 y 021b-2.
- Desbloquea: 018a-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
