# Historia 009: Proyección, rayo del cursor y planos de recorte

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-009-proyeccion-y-recorte
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permiso de las carpetas de cámara (historia 007).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), regla 10 y F3
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-46 y la parte de F3 de CA-20
**Requisitos**: TR-camara-001, TR-render-001
**ADR**: ADR-0011 (estado: aprobado); ADR-0017 (estado: aprobado), D6
**Resumen del ADR**: `Presentation` calcula la cámara efectiva con `System.Numerics` y los planos de recorte por fotograma.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la relación lejano / cercano no pasa de un tope técnico (constante con comentario).
- Prohibido: tipos de Godot.
- Límite: sin asignaciones por fotograma.

## Criterios de aceptación
- [x] De los cuatro valores efectivos sale la posición y las matrices de vista y proyección; el pivote proyecta en el centro de la vista (± 0,5 px).
- [x] Un punto proyectado y el rayo de ese píxel pasan por el mismo punto (± 0,1 m a 100 m).
- [x] CA-46: a `distancia_max_m`, 90° y 45° de rotación, las cuatro esquinas del mapa caen dentro de la vista.
- [x] F3: 0,086 m/px a 100 m con 50° y 1080 px (± 0,002); 0,0496 con 30° y 0,185 con 90°.
- [x] Recorte: cercano proporcional a la distancia efectiva y lejano `distancia_vision_m`, con el tope de la relación.

## Notas de implementación
- La convención de ejes ya la fijó la historia 008 (`CameraState.cs`: pivote en metros desde la esquina (0, 0), norte en −Z, rotación en el sentido de las agujas del reloj); aquí se respeta y `Game` la usa sin recalcular.
- **Comprobado en el código (2026-12-13)**: `CameraRig.Effective`, `CameraSettings.FieldOfViewDeg` y `ViewDistanceM` y `CameraFormulas.MaxDistanceM` (F4) ya existen. La altura del pivote llega como argumento (la calcula la 012).
- F3 va en `CameraProjection.cs`, no en `CameraFormulas.cs`, para no pisar a la 012.

## Fuera de alcance
- Cortar el rayo con el terreno (historia 010).

## Archivos
- src/Presentation/Camera/CameraProjection.cs
- src/Presentation/Camera/CameraClipping.cs
- tests/Presentation.Tests/Camera/CameraProjectionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Camera/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `ad1d1738`, CS0246 (`CameraProjection` y `CameraViewport` no existen).
**Verde final** (lo rellena /dev-story): pruebas rápidas en verde (Presentation 1217, Simulation 7023) y `dotnet format` sin cambios en las carpetas `Camera`. En `4ec57cd3` la tolerancia del test de las matrices pasó de 1 mm a 1 cm: en `float` a 2 km del origen el error es de unos 5 mm.

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-008-estado-y-teclado.md (implementada)
- Desbloquea: historias 010 y 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `CameraProjection.cs`, `CameraClipping.cs`, `CameraProjectionTests.cs`
1. El cercano al 1 % de la distancia recortaba el suelo con la cámara a 1,5 m y 1000 m de distancia — Consecuencia: agujeros en el terreno cercano — Propuesta: arreglado en `bddc4118` (test) y `4a7bca54` (0,1 %; tope de la relación 200 000).
2. `CameraProjection` no admite una vista de alto cero (ventana minimizada): `System.Numerics` lanza — Consecuencia: excepción si `Game` la construye minimizado — Propuesta: deuda (disparador: historia 019, que no la construye mientras `CameraRig` esté congelada).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
