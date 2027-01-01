# Historia 016c: El fantasma de la acequia, ya recortado en la orilla

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 32
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Visual (con lógica en Presentation)
> **Estimación**: M
> **Rama**: sesion/r1287-016c
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1242: creada al partir la 016)

## Contexto
**Origen**: partición de la [016](historia-016-trazar-una-acequia-en-el-valle.md).
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32 («Boca»: el fantasma ya lo muestra recortado, y partido en dos si cruza el hueco); base (aprobada), regla 11 (la forma que crearía el clic).
**Pruebas**: CE-97 (fantasma y simulación, las mismas caras).
**Requisitos**: TR-trazado-009 y TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D7.
**Ensamblados**: Presentation y Game · **APIs de Godot**: las de `PlanDrawing`

### Qué hay hoy (leído en el código, `cbe7fc801`)
- El fantasma del terreno (`TrenchSight.TakeGhost`) es solo geometría. El de acequias depende del terreno: dónde se corta lo sabe el evaluador, así que hay que preguntarle por el plano con el punto del cursor añadido.
- `DitchPlanController` tiene dos consultas (la vista y la confirmación), cada una con su ejecutor. Esta necesita la suya.

## Criterios de aceptación
- [ ] Test antes (aserción que falla: el fantasma hacia una zanja llega hasta el cursor y no se para en la orilla): con un punto en tierra y el cursor dentro de una zanja, el fantasma acaba en la orilla; con el cursor al otro lado, son dos franjas.
- [ ] El fantasma y el clic en ese mismo sitio dan las mismas acequias, con sus clases.
- [ ] Una sola consulta en vuelo: al mover el cursor se queda la última posición. Mientras llega la respuesta se ve la franja sin recortar y sin clase. La región del cursor se declara antes de preguntar.
- [ ] Lo que se añade al plano es una lista de partes, rectas o arcos, no solo un punto recto: la 016f pasará curvas sin tocar `DitchGhost.cs`.
- [ ] Mover el cursor no cambia el plano ni su versión, ni añade pasos de deshacer.
- [ ] Sin trazo en curso, con el cursor fuera del suelo o sobre la interfaz, no hay fantasma ni consultas.
- [ ] Medido en el valle con un plano de 10 trazos: el hilo principal no gasta más de 1 ms por fotograma en el fantasma `[PREGUNTA: aplicada la recomendada: 1 ms, sin presupuesto aprobado propio]`.

### Capturas (las revisa el usuario)
1. El cursor dentro del río: el fantasma parado en la orilla.
2. El cursor al otro lado de una zanja: el fantasma partido en dos.

## Archivos
Producción: 5 (≤ 5).
- src/Presentation/Tools/DitchGhost.cs (nuevo: el plano con el punto del cursor, su consulta y su respuesta)
- src/Presentation/Tools/DitchPlanController.cs (armar un plano con un punto de más y declarar su región)
- src/Presentation/Tools/DitchToolFeed.cs
- src/Presentation/Tools/DitchSight.cs
- src/Game/Tools/DitchToolNode.cs

Tests: `tests/Presentation.Tests/Tools/DitchGhostTests.cs` (nuevo) y `DitchPlanControllerTests.cs`.

## Fuera de alcance
- El fantasma de una curva (016f), el imán y las guías (regla 30).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 016b.
- Desbloquea: 016f y 016g.
- En serie con: 015e y 015h (`DitchPlanController.cs`) y 016d a 016f.

## Evidencias
**Tipo**: Visual · **Exigido**: tests de lo que vive en Presentation, con el test antes, la medida y las dos capturas.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchGhostTests"`, con un fantasma solo geométrico: 13 de 17 fallan. El del criterio:
```
DitchGhostTests.WithTheCursorInATrench_TheGhostStopsAtTheShore
Assert.Equal() Failure: Values differ
Expected: 50000
Actual:   51000
```
**Verde final**:
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
