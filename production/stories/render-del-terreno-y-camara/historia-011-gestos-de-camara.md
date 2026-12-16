# Historia 011: Arrastrar, orbitar y zoom hacia el cursor

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-011-gestos-de-camara
> **Versión del manifiesto**: 2026-12-12b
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
**Fallo inicial** (2026-12-13, `04a7fb5f`): no compila; falta `CameraGestures` (CS0246). Defectos de la revisión (`8db22dfa`): 4 casos en rojo.
**Verde final** (2026-12-13, `ec7d5ca0`): rápidas de la solución en verde (`Presentation` 1303, `Simulation` 7272); `dotnet format --verify-no-changes` limpio en las dos carpetas `Camera`.

## Notas de implementación (cierre)
- Archivos tocados además de los previstos: `CameraSettings.cs` (`OrbitSensitivityDegPerPx`, `MinGrazingAngleDeg`, `EdgeScroll`, `EdgeMarginPx`) y `CameraConstraints.cs` (altura del pivote retenida o inmediata).
- Para la 019: los movimientos de `EdgeMoves` se suman a los del teclado en `Update`; `OrbitPoint` es dónde dibujar la marca.
- Durante el arrastre derecho, el pivote conserva su altura (si no, con relieve el punto agarrado se escapa) y vuelve al suelo suavemente al soltar. [PREGUNTA: aplicada la recomendada; alternativa: seguir el suelo durante el arrastre]
- Sentido de la órbita, que la especificación no fija: ratón a la derecha, la rotación crece; ratón hacia abajo, la vista se pone más cenital. [PREGUNTA: aplicada la recomendada]
- De CA-41c solo se cubre la parte de cámara; la selección y la herramienta son de sus módulos.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `CameraGestures.cs`, `CameraRig.cs`, `CameraConstraints.cs`, `CameraSettings.cs`, `CameraGesturesTests.cs`
1. Con la ventana minimizada un gesto rompía el pivote — Consecuencia: cámara inservible — Propuesta: arreglado en `ec7d5ca0`.
2. Mover un arrastre o la rueda sobre el suelo no paraba un vuelo (CA-17) — Consecuencia: la vista se iba sola — Propuesta: arreglado en `ec7d5ca0` (el test de la rueda entra con el arreglo, no antes).
3. Los datos de cámara deben incluir los cuatro parámetros nuevos — Consecuencia: sin ellos `Game` no puede construir `CameraSettings` — Propuesta: deuda (disparador: historia 015a).

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-005-gestos-de-raton.md, production/stories/render-del-terreno-y-camara/historia-010-picking-contra-la-rejilla.md y production/stories/render-del-terreno-y-camara/historia-014-inicio-carga-y-vuelo.md (orden sobre `CameraRig.cs`: 012 → 014 → 011)
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
