# Historia 011: Arrastrar, orbitar y zoom hacia el cursor

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Bloqueada — espera a la 014 (no está en `main`; comprobado el 2026-12-13)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-011-gestos-de-camara
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permiso de las carpetas de cámara (historia 007).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 2, 3 y 4 y casos límite
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-03, CA-03b, CA-05, CA-06, CA-06b, CA-08, CA-08b, CA-08c, CA-41c
**Requisitos**: TR-camara-001, TR-camara-002
**ADR**: ADR-0011 (estado: aprobado)
**Resumen del ADR**: la cuenta del gesto es de `Presentation`.
**Versión del ADR**: ADR-0011 (ver cabecera del ADR)
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el punto agarrado se queda bajo el cursor.
- Prohibido: tipos de Godot.
- Límite: sin asignaciones por fotograma.

## Criterios de aceptación
- [ ] CA-03, CA-03b: arrastre derecho sobre el plano a la altura del punto agarrado; sin punto o sobre el horizonte no desplaza.
- [ ] CA-05: desplazamiento por el borde solo con la opción activada, a `margen_borde_px`.
- [ ] CA-06, CA-06b, CA-41c: órbita rígida alrededor del punto; sin punto, alrededor del pivote.
- [ ] CA-08, CA-08b, CA-08c: zoom hacia el punto bajo el cursor.

## Notas de implementación
- Los controles cambian los valores deseados; los efectivos se calculan después (historia 012).

## Fuera de alcance
- Marca visual del pivote (historia 019); seguir entidades.

## Archivos
- src/Presentation/Camera/CameraGestures.cs
- src/Presentation/Camera/CameraRig.cs
- tests/Presentation.Tests/Camera/CameraGesturesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Camera/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-005-gestos-de-raton.md, production/stories/render-del-terreno-y-camara/historia-010-picking-contra-la-rejilla.md y production/stories/render-del-terreno-y-camara/historia-014-inicio-carga-y-vuelo.md (orden sobre `CameraRig.cs`: 012 → 014 → 011)
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
