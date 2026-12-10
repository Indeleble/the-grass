# Historia 013: Avisos de carencia y textos

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/cadena-necesidades
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 20 y 24, casos 1 y 2, D10
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-37, CA-38, CA-39, CA-75 y CA-81
**Requisitos**: TR-idioma-002
**ADR**: ADR-0022 — Avisos (estado: aprobado); ADR-0027 — Textos por clave (estado: aprobado)
**Resumen del ADR**: los avisos se emiten al búfer con `IAlertSink`; los textos son claves con parámetros, nunca cadenas en el código; un aviso dice el estado actual, no una predicción.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el aviso crítico `colono_en_carencia` lleva identidad por necesidad, pausa automática y el texto («hambre», «sed») sale de una clave; `sin_existencias` es informativo y sin pausa.
- Prohibido: texto de jugador en el código o los datos de simulación; plantillas con predicción.
- Límite: O(colonos que cruzan un umbral) por paso.

## Criterios de aceptación
- [x] (`Ca37_*` en `NeedAlertsTests` y `NeedAlertTextsTests`; pausa y «Resuelto en espera», en el arnés) CA-37: GIVEN un colono con comida 15,0333 WHEN corre un paso (baja a 15,0000, En carencia) THEN aparece `colono_en_carencia` crítico con identidad `comida`, pausa automática e icono «hambre»; con un segundo colono el texto dice «2 colonos» y no hay segunda pausa; al superar todos 15 pasa a Resuelto en espera.
- [x] (`Ca38_*`, `Ca75_*`, `LacksSource_*`) CA-38 y CA-75: GIVEN un colono con comida 30 (Urgente) o con agua 30 sin agua visible alcanzable WHEN corre THEN `sin_existencias` informativo (con la identidad correcta) sin pausa; con una fuente alcanzable o con comida 30,001 no aparece; al llegar el agua a 15 aparece `colono_en_carencia` con «sed» y la causa «agua».
- [x] (`Ca81_*`) CA-81: GIVEN una necesidad de mod cuyo recurso fuente deja de existir WHEN corre THEN no puede servirla, su nivel baja y se dispara `sin_existencias` si está Urgente.
- [x] (`Ca39_*`; no hay todavía claves de panel ni de resumen, llegan con la 017) CA-39: GIVEN todas las claves de aviso, panel y resumen de este sistema WHEN se analizan THEN ninguna contiene una predicción («se acabará», «quedan N días», «en N horas»…) en ningún idioma, y reciben solo niveles, estados, existencias, cantidades y consumo hecho.
- [x] (`Determinism_*`) Determinismo: los avisos salen en orden de identificador.
- [ ] Rendimiento: sin impacto esperado. (Sin medir; TD-322.)

## Notas de implementación
- Las claves van a `data/locale/<lang>/` en inglés (referencia) y español (ADR-0027); el texto no se escribe en el código.
Todo valor nuevo va a `data/` (`needs.jsonc` → tipos de aviso); claves en `data/locale/en` y `data/locale/es`.

## Fuera de alcance
- Historia 017: iconos y paneles en pantalla.

## Archivos
- src/Simulation/Settlers/Needs/NeedAlerts.cs
- src/Simulation/Settlers/Needs/NeedsDefinition.cs
- src/Simulation/Settlers/Needs/SourceSelection.cs
- src/Content/NeedsTyping.cs
- data/settlers/needs/needs.jsonc y needs.schema.json
- data/locale/en/needs.po y data/locale/es/needs.po
- tests/Simulation.Tests/Settlers/Needs/NeedAlertsTests.cs, NeedAlertTextsTests.cs y SourceSelectionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde (arnés con avisos), más `/soak-test` si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~NeedAlert|FullyQualifiedName~LacksSource"`, con esqueletos que lanzan `NotImplementedException`, sin tipos de aviso en `data/` y sin textos:
```
Con error: 40, Superado: 8, Total: 48
26 System.NotImplementedException : The method or operation is not implemented.   (NeedAlerts, LacksSource)
11 Assert.Single() Failure: The collection did not contain any matching items     (claves de texto ausentes)
 2 Assert.NotEmpty() Failure: Collection was empty                                (CA-39, sin textos)
 1 Expected: NeedAlertType { TextId = settler_shortage, Severity = Critical }
   Actual:   NeedAlertType { TextId = , Severity = Informative }
```
Los 8 que pasan son los casos de `Ca39_APrediction_IsRecognised`, que prueban el detector del propio test.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Simulation 4387 y Presentation 605 pasan, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` limpio. Sin `/soak-test`: no existe SimCli (desviación).

## Desviaciones
- Sin soak (no existe SimCli).
- El sistema de avisos no existe: `INeedAlertSink` es un puerto propio, no el `IAlertSink` de ADR-0022. La operación de fin se llama `Resolve` porque `End` incumple CA1716. La pausa, «Resuelto en espera» y la regla 13 de avisos solo están probados en el arnés.
- 8 archivos sin contar tests (4 de código y 4 de datos y textos), por encima del límite de 6. `NeedsDefinition.cs`, `NeedsTyping.cs`, `SourceSelection.cs` y el esquema no estaban en la lista de la historia. Aceptado por el usuario (2026-12-10).
- Los tipos de aviso y su gravedad están en `needs.jsonc` y no en `data/ui/alerts/` como dice ADR-0022. Aceptado por el usuario (2026-12-10); se mueven cuando exista la épica de avisos (TD-324). El ADR no se edita.

## Decisiones propias
Decidido (2026-12-10):
1. Tipos de aviso en inglés `settler_shortage` y `out_of_stock`, con gravedad en `needs.jsonc` (lo pide la historia). El catálogo de ADR-0022 (`data/ui/alerts/`) debe quedarse con ellos cuando exista.
2. `sin_existencias` se mantiene mientras el nivel esté en Urgente **o peor** y no haya fuente: no se resuelve al pasar a carencia.
3. El sujeto del aviso es la necesidad, también en `sin_existencias`; ADR-0022 D3 dice recurso o agua. El adaptador lo traducirá cuando exista el catálogo de recursos.
4. La causa «agua» se pone si algún colono en carencia de agua no tiene agua visible al alcance.
5. Un trago sin respuesta de hidrología no cuenta como falta de fuente (`SourceSelection.LacksSource`).
6. Textos: `needs.<id>.name` y `needs.<id>.shortage`; causa en `reasons.needs.no_water`; avisos con parámetros `count` y `need`.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: NeedAlerts.cs, SourceSelection.cs, NeedsDefinition.cs, NeedsTyping.cs (autorrevisión de la misma sesión, sin subagente; ADR: DRIFT, ver Desviaciones y decisiones 1 y 3; TDD: OK)
1. Cada paso, cada colono Urgente o peor pregunta por una fuente, y sin camino se prueba cada candidata (`NeedAlerts.Observe`) — Consecuencia: en una sequía con muchas celdas visibles e inalcanzables el coste crece con colonos × candidatas, sin medir — Propuesta: deuda (disparador: la historia que implemente `INeedSources` con transporte).
2. El anfitrión tiene que llamar a `Observe` tras el desgaste y a `Publish` una vez por paso, y suscribir `NeedAlerts` a las muertes — Consecuencia: si no, no hay avisos o quedan colonos muertos en ellos — Propuesta: deuda (disparador: la historia que monte el proceso de necesidades).

## Dependencias
- Depende de: 004, 008, 009; avisos y textos-traducibles (épicas)
- Desbloquea: 017

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — Aplazado: no existe SimCli (desviación aceptada).
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: añade claves de texto que aún no muestra ninguna pantalla (historia 017).
- [ ] /revisar-codigo aprobado. — No ejecutada: solo autorrevisión de la sesión que implementó, sin contexto limpio.

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 5 de 6 (rendimiento sin medir; CA-39 solo con las claves de aviso que hay: las de panel y resumen llegan con la 017; la pausa y «Resuelto en espera» de CA-37, en el arnés) · **Desviaciones**: sin soak (no existe SimCli); revisión sin contexto limpio ni `/revisar-codigo`; 8 archivos sin tests (límite 6); tipos de aviso en `needs.jsonc` y puerto `INeedAlertSink` en vez de lo que dice ADR-0022 (TD-324) · **Evidencias**: `NeedAlertsTests`, `NeedAlertTextsTests`, `SourceSelectionTests`; tras `git merge main`, 4.701 tests de simulación y 605 de presentación en verde, build sin warnings y formato limpio; en el historial, `27e0cd64` (test) antes que `fcd99e23` (feat). Deuda: TD-322 a TD-324.
**Revisión**: autorrevisión APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- `out_of_stock` sigue activo de Urgente a carencia sin fuente (`NeedAlerts.cs`) · se queda, 2026-12-10
- El sujeto del aviso es la necesidad, no el recurso o el agua (`NeedAlerts.cs`) · se queda, 2026-12-10
- Causa «agua» si algún colono en carencia de agua no la tiene visible al alcance (`NeedAlerts.cs`) · se queda, 2026-12-10
- Un trago sin respuesta de hidrología no cuenta como falta de agua (`SourceSelection.cs`) · se queda, 2026-12-10
- Tipos `settler_shortage` y `out_of_stock` y claves `needs.<id>.name`, `needs.<id>.shortage`, `reasons.needs.no_water` (`needs.jsonc`, `needs.po`) · se queda, 2026-12-10
