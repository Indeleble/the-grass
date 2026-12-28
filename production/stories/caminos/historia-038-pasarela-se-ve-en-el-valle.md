# Historia 038: Pasarela: se ve en el valle

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Bloqueada (espera a la 037 y a montaje 031a)
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: S
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [ ] Un nodo dibuja la malla de la 037 y la rehace solo cuando cambia la red publicada.
- [ ] La pasarela no se pinta además sobre el terreno como camino: `RoadFieldTracker` salta sus tramos. Test antes.
- [ ] Captura (la revisa el usuario), con semilla anotada: una pasarela sobre un cauce, con caminos en sus dos extremos.

**Qué debe mirar el usuario**: que el tablero enlaza con los caminos sin escalón, que los pilares llegan al suelo y que debajo no hay camino pintado. Además, en un extremo sin camino de acceso el pilar sobresale 0,1 m del final del tablero (0,15 m por debajo de su cara superior): ¿se queda así o se mete hacia dentro?

## Archivos (3)
`src/Game/Terrain/FootbridgeView.cs` (nuevo), `src/Game/Valley/ValleyView.cs`, `src/Presentation/View/RoadFieldTracker.cs`.

## Dependencias
037, montaje 031a. Para la captura, herramientas 111. En serie por `ValleyView.cs` con 048.

## Evidencias
**Exigido**: test xUnit del salto antes que la implementación; captura.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
