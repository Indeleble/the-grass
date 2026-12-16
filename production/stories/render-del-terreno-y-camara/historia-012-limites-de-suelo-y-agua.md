# Historia 012: Altura mínima sobre suelo y agua (límite duro)

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-11: la inclinación efectiva sube a 17,46° a 5 m; la deseada no cambia.
- [x] CA-11c: la vuelta es monótona e igual con fotogramas de 10, 20 y 30 ms.
- [x] CA-11d: subir parte del valor efectivo, bajar solo cambia el deseado; se expone «limitada por el suelo».
- [x] CA-11b: 1000 secuencias con semilla fija sobre relieve sintético sin violar los límites.
- [x] CA-13, CA-13b: con agua, el límite y el pivote usan la superficie.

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
**Fallo inicial** (lo rellena /dev-story): `7c180d35`, CS0246 (`IWaterSurfaceView` no existe).
**Verde final** (lo rellena /dev-story): `15fd0c9a`; build con 0 avisos, `dotnet format` limpio y pruebas rápidas en verde (Presentation 1231, Simulation 7023).

## Decisiones de la implementación
- `CameraState.cs` no cambia: la inclinación efectiva y «limitada por el suelo» salen de `CameraRig` (`Effective`, `LimitedByGround`, `PivotHeightM`).
- La distancia efectiva no se acorta por el suelo ni el agua: el pivote nunca queda más de `distancia − altura_min` bajo su suelo, así que a 90° siempre se cumple. Acortarla es de la 013 (terreno interpuesto y objetos).
- `[PREGUNTA: aplicada la recomendada]` La altura del pivote se suaviza en los dos sentidos (regla 5, casos límite: «el pivote la sigue suavizado»). Si el suelo sube de golpe, la cámara lo compensa en ese fotograma subiendo la inclinación, que vuelve al llegar el pivote. Alternativa: el pivote sube al instante y solo baja suavizado.
- `CameraRig` recibe `CameraConstraints`, que guarda el lado del mapa.

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-002-muestreo-de-altura.md (hecha) y production/stories/render-del-terreno-y-camara/historia-008-estado-y-teclado.md (implementada)
- Desbloquea: historias 013, 014 y 021 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `CameraConstraints.cs`, `IWaterSurfaceView.cs`, `CameraRig.cs`, `CameraFormulas.cs`, `CameraSettings.cs`, tests de `Camera/`
1. Nada rechaza `SmoothingSeconds` ≤ 0; con 0 la vuelta da NaN — Consecuencia: cámara rota con datos mal escritos — Propuesta: deuda (disparador: historia 015a, que lo lleva a `data/` con su rango 0,1–1).
2. Al desplazarse sobre una pendiente, la altura del pivote varía ligeramente con la tasa de fotogramas (el objetivo cambia en cada fotograma); la vuelta con objetivo fijo no — Consecuencia: diferencia de centímetros entre equipos, solo visual — Propuesta: deuda (disparador: si se nota en la historia 019).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
