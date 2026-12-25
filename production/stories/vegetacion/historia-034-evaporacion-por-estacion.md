# Historia 034: Cuánta agua se lleva el aire en cada estación

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista (fuera del MVP desde el 2026-12-25: la hierba usa la cercanía al agua, 040; la sigue necesitando hidrología 033a. Decisión del usuario, 2026-12-24: cuatro valores fijos en los datos del agua hasta que haya clima; 5 archivos recontados contra `82291af3`, sesión r776). No espera a nada. En serie con hidrología 033e (datos, parámetros y binding de hidrología) y, por `SessionWater.cs`, con hidrología 046b y 033a y con render 042
> **Capa**: Núcleo
> **Tipo**: Lógica (datos y código)
> **Estimación**: S
> **Rama**: historia/vegetacion-034-evaporacion-por-estacion
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F9; clima, ET0 por estación (4 / 7 / 3 / 1 mm por día natural)
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-32 (el valor de verano)
**Requisitos**: TR-agua-017
**ADR**: [ADR-0007](../../../docs/40-decisiones/adr-0007-datos-y-convenciones.md) — registro de contenido (estado: aprobado); [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) — humedad y acuífero (estado: aprobado)
**Resumen del ADR**: 0007: un esquema por tabla, validación al arrancar y estructuras tipadas; 0013: vegetación lee la foto diaria de H y entrega cobertura y coeficiente de consumo (T_plantas sin ET0) por trozos sucios.
**Versión del ADR**: 0007 = 2026-11-30, 0013 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] La ET0 de cada estación está en `data/` y `SessionWater` la da por la fecha de un paso, como único sitio para la evaporación y la humedad del suelo. Hoy nadie la consume en la partida (el suelo se monta en hidrología 033a): el test llama a ese punto y espera las unidades de `SoilSubstepInput.Et0PerDay`, f por día natural y celda de 2 × 2 m (1 mm = 4 L = 2.621.440 f; verano, 7 mm = 18.350.080 f). Test antes que la implementación.
- [ ] Cambia con la estación en el paso exacto del cambio.
- [ ] Cuando haya clima, se sustituye por un puerto sin tocar a quien la lee.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Valores (hidrología, «Parámetros», provisional; `mundo/clima`, aprobada, regla 5): 4 / 7 / 3 / 1 mm por día natural, rango 0–10, tasas (`x-flow: true`). El tipo de año no los cambia.
- Hidrología 032a no espera a esta historia (recibe la ET0 en la entrada del paso). La 033a sí: la lee de aquí y la mete en cada subpaso. Aquí basta con que `SessionWater` la dé por fecha.
- Cambiar `hydrology.jsonc` cambia la huella del contenido: comprobar el punto de control del soak.
- Desde el 2026-12-25 el MVP no la espera: la hierba usa la cercanía al agua (040). Sigue siendo lo primero de la cadena de la humedad de verdad: sin evaporación el agua y el suelo no se secan en verano (consecuencias, en la 038).

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- data/water/hydrology/hydrology.jsonc
- data/water/hydrology/hydrology.schema.json
- src/Simulation/Water/HydrologyParameters.cs
- src/Content/HydrologyBinding.cs
- src/Simulation/Session/SessionWater.cs
- Test: tests/Simulation.Tests/Water/ReferenceEvapotranspirationTests.cs (nuevo) y tests/Simulation.Tests/Content/HydrologyParametersTests.cs (los parámetros esperados ganan las cuatro claves)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación, y el que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: nada pendiente.
- Desbloquea: hidrología 033a; después del MVP, 035.
- Conflictos: con hidrología 033e, `hydrology.jsonc`, su esquema, `HydrologyParameters.cs`, `HydrologyBinding.cs` y `HydrologyParametersTests.cs`; `SessionWater.cs` con hidrología 032a, 033a, 034a y 046b y con render 042. No comparte archivos con hidrología 037 ni 039d.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
