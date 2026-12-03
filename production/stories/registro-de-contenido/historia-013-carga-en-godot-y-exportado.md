# Historia 013: La carga funciona dentro de Godot y en el juego exportado

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/registro-de-contenido-013-carga-en-godot-y-exportado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), arranque del juego
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01; criterios de ADR-0007 («Qué probar», «Criterios de validación», pregunta 7)
**Requisitos**: TR-datos-001, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: `Game` enlaza `Content` con `Simulation` al arrancar; `data/` va en una carpeta junto al ejecutable, fuera del `.pck`.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Game
**APIs de Godot**: `OS.GetExecutablePath`, `ProjectSettings.GlobalizePath`, `OS.HasFeature` (sin verificar: se comprueban con la documentación de 4.7 antes de escribir)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `Game` enlaza `Content` con `Simulation`; capa fina.
- Prohibido: lógica de decisión en `Game`.
- Límite: 2 s de carga (a confirmar).

## Criterios de aceptación
- [ ] CA-RC013-1: GIVEN el proyecto Godot mono 4.7.2 WHEN arranca en headless con una carpeta de datos de prueba THEN escribe el hash del contenido, el mismo que dan los tests.
- [ ] CA-RC013-2: GIVEN el juego exportado con la carpeta `data/` junto al ejecutable THEN carga, JsonSchema.Net y sus transitivas se resuelven y escribe el mismo hash.
- [ ] CA-RC013-3: GIVEN un archivo inválido THEN el arranque muestra los errores y no continúa.
- [ ] Rendimiento: el tiempo de carga se anota; presupuesto 2 s (a confirmar).

## Notas de implementación
- La exportación necesita las plantillas de exportación de 4.7.2 mono y un ajuste de exportación: si no están, se para y se consulta.
- La comprobación es manual con salida anotada; la lógica probada sigue en `Content`.

## Fuera de alcance
- Pantalla de errores definitiva.

## Archivos
- src/Game/TheGrass.Game.csproj
- src/Game/ContentBootstrap.cs
- src/Game/project.godot
- src/Game/export_presets.cfg

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: salida de la ejecución headless y del juego exportado en `production/informes/evidencias/registro-de-contenido-013/`; sin cambio de la simulación, no hay soak. La parte de `Game` no tiene test xUnit (presentación pura).
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Condición previa (permiso del usuario, no concedido todavía): crear la carpeta de datos de prueba junto al ejecutable exportado y los archivos de `src/Game` que no existan.
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
