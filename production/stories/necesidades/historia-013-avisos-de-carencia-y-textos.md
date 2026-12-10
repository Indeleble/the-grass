# Historia 013: Avisos de carencia y textos

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: En curso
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
- [ ] CA-37: GIVEN un colono con comida 15,0333 WHEN corre un paso (baja a 15,0000, En carencia) THEN aparece `colono_en_carencia` crítico con identidad `comida`, pausa automática e icono «hambre»; con un segundo colono el texto dice «2 colonos» y no hay segunda pausa; al superar todos 15 pasa a Resuelto en espera.
- [ ] CA-38 y CA-75: GIVEN un colono con comida 30 (Urgente) o con agua 30 sin agua visible alcanzable WHEN corre THEN `sin_existencias` informativo (con la identidad correcta) sin pausa; con una fuente alcanzable o con comida 30,001 no aparece; al llegar el agua a 15 aparece `colono_en_carencia` con «sed» y la causa «agua».
- [ ] CA-81: GIVEN una necesidad de mod cuyo recurso fuente deja de existir WHEN corre THEN no puede servirla, su nivel baja y se dispara `sin_existencias` si está Urgente.
- [ ] CA-39: GIVEN todas las claves de aviso, panel y resumen de este sistema WHEN se analizan THEN ninguna contiene una predicción («se acabará», «quedan N días», «en N horas»…) en ningún idioma, y reciben solo niveles, estados, existencias, cantidades y consumo hecho.
- [ ] Determinismo: los avisos salen en orden de identificador.
- [ ] Rendimiento: sin impacto esperado.

## Notas de implementación
- Las claves van a `data/locale/<lang>/` en inglés (referencia) y español (ADR-0027); el texto no se escribe en el código.
Todo valor nuevo va a `data/` (`needs.jsonc` → tipos de aviso); claves en `data/locale/en` y `data/locale/es`.

## Fuera de alcance
- Historia 017: iconos y paneles en pantalla.

## Archivos
- src/Simulation/Settlers/Needs/NeedAlerts.cs
- data/locale/en/needs.po y data/locale/es/needs.po
- tests/Simulation.Tests/Settlers/Needs/NeedAlertsTests.cs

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 004, 008, 009; avisos y textos-traducibles (épicas)
- Desbloquea: 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
