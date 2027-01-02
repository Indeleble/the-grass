# Historia 049c: Fallo al cargar el valle y cierre mientras se crea la partida

> **Épica**: montaje (`production/epics/montaje.md`)
> **Arreglo de**: auditoria-integral-detalle.md, AI-11 y AI-12
> **Estado**: Bloqueada (049a; archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
`ValleyView._Process` repite `Start` cada fotograma si falla a medias. `SessionHost._ExitTree` no espera a la partida que se está creando ni libera su agua.
**ADR**: ADR-0024 y ADR-0029 (aprobados).

## Criterios de aceptación
- [ ] CA-H049c-1 (AI-11): si el valle falla al cargar, se intenta una sola vez, se avisa con la frase de la 049a y se sale.
- [ ] CA-H049c-2 (AI-12): al cerrar durante la creación se espera con tope; si la partida llega a existir se libera, y el agua también.
- [ ] CA-H049c-3: pasado el tope se sale igual, y la partida se libera si termina de crearse.

## Archivos
Contados sobre el código (2027-01-02), 4 de producción (`src/Game/`):
- Valley/ValleyView.cs
- Valley/StartupAttempt.cs (nuevo, sin Godot: un solo intento)
- PendingCreation.cs (nuevo, sin Godot: espera con tope)
- SessionHost.cs (`_ExitTree`, y `Fail` visible para el valle)

Tests: `tests/Presentation.Tests/Hosting/StartupAttemptTests.cs` y `PendingCreationTests.cs` (nuevos, sin depender del reloj), con los dos archivos enlazados en el `.csproj`.

## Dependencias
- Depende de: 049a (frase del aviso y `SessionHost.cs`).

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa los criterios de arriba y manda donde difiera.
- CA-1: un solo aviso y salida con código 1.
- CA-2: se libera una sola vez, y después el agua.
- CA-4 (nuevo): si la creación acaba en fallo o cancelada mientras se espera, se sale sin error y se libera el agua (`_ExitTree` cierra antes el hilo de dibujo, y eso cancela la creación del agua en GPU).
- Tests: CA-1 en `StartupAttemptTests`; CA-2 a CA-4 en `PendingCreationTests`, con el tope dado por el test. En el juego se miran el aviso y cerrar nada más arrancar. Desbloquea guardado-y-carga 029.
- Definición de hecho: si cambia la simulación, soak (N/A).

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (El aviso de fallo y el cierre temprano.)
- [ ] /revisar-codigo aprobado.
