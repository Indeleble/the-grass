# Historia 005: Gestos (clic, arrastre, doble clic, mantener, pérdida de foco)

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-005-gestos-de-raton
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), regla 15 («Gestos») y casos límite
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-04, CA-28e, CA-41, CA-41b
**Requisitos**: TR-camara-002
**ADR**: ADR-0011 (estado: aprobado)
**Resumen del ADR**: gestos con tiempo inyectado (`IRealTimeSource`) y entrada simulada.
**Versión del ADR**: ADR-0011 (ver cabecera del ADR)
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `umbral_arrastre_px` e `intervalo_doble_clic_s` llegan como datos al construir.
- Prohibido: `DateTime`, `Stopwatch` o tipos de Godot.
- Límite: un gesto de ratón a la vez.

## Criterios de aceptación
- [ ] CA-04: soltar tras mover 3 px (umbral 4) es un clic; con 4 px es un arrastre y no hay clic.
- [ ] CA-28e: sin acción de arrastre izquierdo con herramienta, el arrastre cuenta como clic en el punto de la pulsación; sin herramienta no hace nada.
- [ ] CA-41: un arrastre que empieza sobre un control de la interfaz es del control.
- [ ] CA-41b: al perder el foco la ventana se sueltan todos los botones y teclas mantenidas.
- [ ] Doble clic: segunda pulsación antes del intervalo y a menos del umbral; el primer clic ya actuó.

## Notas de implementación
- Un botón nuevo durante un arrastre no hace nada; la rueda y el teclado sí.

## Fuera de alcance
- Qué hace cada gesto (cámara: historia 011).

## Archivos
- src/Presentation/Input/GestureRecognizer.cs
- src/Presentation/Input/PointerInput.cs
- tests/Presentation.Tests/Input/GestureRecognizerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Input/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~GestureRecognizerTests"` — fallan con `System.NotImplementedException` (firmas vacías) y `Constructor_AThresholdOrIntervalThatIsNotPositive_Throws` por aserción.
**Lo que no cuadraba**: la historia pide además «teclas mantenidas» en CA-41b; se incluye su seguimiento mínimo (`KeyHeld`, `IsHeld`) en el reconocedor, porque la historia 008 (estado y teclado) aún no existe. Los tipos de entrada (`PointerButton`, `ScreenPoint`, `GestureSettings`, `GestureEvent`, `IGestureContext`) van en `PointerInput.cs`, el segundo archivo de la historia.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md
- Desbloquea: historias 011 y 018 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
