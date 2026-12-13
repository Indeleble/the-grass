# Historia 012: Altura mínima sobre suelo y agua (límite duro)

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-012-limites-de-suelo-y-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permiso de las carpetas de cámara (historia 007).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 1 y 5; F5
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-11, CA-11b, CA-11c, CA-11d, CA-13, CA-13b
**Requisitos**: TR-camara-006
**ADR**: ADR-0017 (estado: aprobado), D12
**Resumen del ADR**: la cámara lee suelo y cota máxima del agua por trozo; nunca queda debajo; la vuelta es suave.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la corrección actúa en el mismo fotograma; la vuelta termina en `tiempo_suavizado_s`.
- Prohibido: tipos de Godot; escribir en la simulación.
- Límite: nunca bajo `altura_min_sobre_suelo_m` (− 0,01).
**Comprobado en el código (2026-12-13)**: el suelo es `TerrainHeightSampler` (`src/Presentation/View/`, historia 002, hecha), una clase sellada sobre `MirrorLayer<int>`; `WorldPoint` ya existe.

## Criterios de aceptación
- [ ] CA-11: la inclinación efectiva sube a 17,46° a 5 m; la deseada no cambia.
- [ ] CA-11c: la vuelta es monótona e igual con fotogramas de 10, 20 y 30 ms.
- [ ] CA-11d: subir parte del valor efectivo, bajar solo cambia el deseado; se expone «limitada por el suelo».
- [ ] CA-11b: 1000 secuencias con semilla fija sobre relieve sintético sin violar los límites.
- [ ] CA-13, CA-13b: con agua, el límite y el pivote usan la superficie.

## Notas de implementación
- El agua entra por una interfaz inyectada (`IWaterSurfaceView`); el proveedor real es la historia 021.
- El relieve sintético de los tests se monta llenando una réplica y usando `TerrainHeightSampler`, como sus tests; no se crea otra abstracción del suelo.
- F5 va en `CameraFormulas.cs`.
- `tiempo_suavizado_s` no está todavía en `CameraSettings`: se añade aquí (`SmoothingSeconds`, sin valor por defecto) y en `CameraFixtures`; la 015a lo lleva a `data/` con los demás.
- **Comprobado en el código (2026-12-13)**: `CameraRig` y `CameraState` existen (008); `CameraSettings.MinHeightAboveGroundM` ya está.

## Fuera de alcance
- F7 como límite suave y terreno interpuesto (historia 013).

## Orden sobre `CameraRig.cs`
La crea la 008 y la modifican esta, la 014 y la 011: van en serie, **012 → 014 → 011** (la 011 además espera a la 009 y la 010).

## Archivos
- src/Presentation/Camera/CameraConstraints.cs (nuevo)
- src/Presentation/Camera/IWaterSurfaceView.cs (nuevo)
- src/Presentation/Camera/CameraRig.cs
- src/Presentation/Camera/CameraState.cs (inclinación y distancia efectivas; «limitada por el suelo»)
- src/Presentation/Camera/CameraFormulas.cs
- src/Presentation/Camera/CameraSettings.cs (`SmoothingSeconds`)
- tests/Presentation.Tests/Camera/CameraConstraintsTests.cs (nuevo)

6 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Camera/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-002-muestreo-de-altura.md (hecha) y production/stories/render-del-terreno-y-camara/historia-008-estado-y-teclado.md (implementada)
- Desbloquea: historias 013, 014 y 021 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
