# Historia 018: Adaptador de la entrada de Godot

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (pide permiso)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-018-entrada-de-godot
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permiso del usuario para la carpeta `src/Game/Input/`.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 15 y 20, casos límite
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-34, CA-41, CA-41b en el motor
**Requisitos**: TR-camara-002, TR-camara-007
**ADR**: ADR-0011 (estado: aprobado)
**Resumen del ADR**: `Game` solo traduce eventos del motor a la entrada de `Presentation`.
**Versión del ADR**: ADR-0011 (ver cabecera del ADR)
**Ensamblado**: Game
**APIs de Godot**: `InputEventKey` (código físico y letra), `InputEventMouseButton`, `InputEventMouseMotion`, notificación de pérdida de foco, `Control.focus_mode`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: sin lógica de decisión en `Game`.
- Prohibido: usar el `InputMap` del motor para la asignación.
- Límite: ninguno.

## Criterios de aceptación
- [ ] Cada tecla llega con código físico, código lógico y modificadores; la rueda con su fracción.
- [ ] Un evento sobre un control de la interfaz no llega a la cámara; un control con foco no se queda con Espacio, Tab ni flechas, salvo un campo de texto.
- [ ] Al perder el foco la ventana se envía la liberación de todo lo mantenido.

## Notas de implementación
- Comprobar con la documentación de Godot 4.7 (Context7) cómo se obtiene la letra según la distribución.

## Fuera de alcance
- Ayuda de controles y nombres de teclas.

## Archivos
- src/Game/Input/GodotInputAdapter.cs
- src/Game/Input/KeyCodeMap.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: prueba con entrada simulada por godot-mcp-runtime, descrita en el informe.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-004-resolutor-de-acciones.md y production/stories/render-del-terreno-y-camara/historia-005-gestos-de-raton.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
