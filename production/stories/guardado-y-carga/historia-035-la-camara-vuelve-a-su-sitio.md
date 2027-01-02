# Historia 035: Al cargar, la cámara vuelve a donde estaba

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (033; archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), regla 23 y caso 13; `interfaz/camara-y-controles` (aprobada), regla 6
**Pruebas**: `pruebas.md` de la misma carpeta: CA-28 (cámara) y CA-40 (cámara)
**ADR**: ADR-0012 (aprobado), D4 (sección `presentation`, fuera del hash) y D14 · **Ensamblado**: Presentation y Game · **APIs de Godot**: ninguna nueva
**Comprobado en el código (2027-01-02)**: el formato ya admite la sección y la lectura avisa si falta o está dañada (`PresentationLost`). `CameraRig.Desired` da los valores deseados, pero no hay forma de ponerlos después de crear la cámara.

## Criterios de aceptación
- [ ] CA-H035g-1: los valores deseados de la cámara (posición, distancia, giro e inclinación) van y vuelven exactos, con número de versión.
- [ ] CA-H035g-2: al cargar, la cámara aparece ahí en el primer fotograma, sin vuelo.
- [ ] CA-H035g-3: con la sección ausente, dañada, de otra versión o con valores fuera del mapa o no finitos, la partida entra con la cámara inicial.
- [ ] CA-H035g-4: mover la cámara no cambia el hash ni cuenta como cambio sin guardar.

## Archivos
Contados sobre el código (2027-01-02), 5 de producción:
- src/Presentation/Camera/CameraMemory.cs (nuevo: lee y escribe los valores)
- src/Presentation/Camera/CameraRig.cs
- src/Game/Valley/CameraNode.cs
- src/Game/Saves/GameSaves.cs
- src/Game/HostedGame.cs (entrega la sección leída)

Tests: `tests/Presentation.Tests/Camera/CameraMemoryTests.cs` (nuevo) y `CameraRigTests.cs`.

## Notas de implementación
- `GameSaveWriter` (024) recibe desde el principio unos bytes opcionales para esta sección; si no quedó así, son 6 archivos y se consulta.

## Fuera de alcance
La lista y el historial de avisos (todavía no existen los avisos).

## Dependencias
- Depende de: 033.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Antes de guardar y después de cargar.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
