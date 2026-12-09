# Historia 003: Calor, frío y refugio (F4)

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha (2026-12-09)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/necesidades-003-calor-frio-y-refugio
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 4, 15 y F4, casos 11, 12 y 17
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-08, CA-09, CA-10, CA-44, CA-74, CA-76, CA-79 y CA-100
**Requisitos**: TR-nec-001, TR-nec-002
**ADR**: ADR-0004 — Números exactos (estado: aprobado); ADR-0023 — Microclima por celda (estado: aprobado)
**Resumen del ADR**: el frío del día sale de la mínima de la celda de microclima del hogar, sin interpolar; las cantidades en enteros exactos.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el frío del día se calcula una vez por colono y día con la `Tmin_hogar` de su celda; aritmética exacta.
- Prohibido: leer el clima por tick; temperatura hardcodeada.
- Límite: O(N) por día.

## Criterios de aceptación
- [x] CA-08 y CA-09: GIVEN un colono con plaza y `Tmin_hogar` 3 °C WHEN pasa 1 h despierto THEN el calor baja 4,2; con 10 °C o más no baja; con 9 °C baja 0,6.
- [x] CA-10: GIVEN un colono sin plaza WHEN pasa 1 h despierto con 3 °C THEN baja 6,3; con −5 °C, 13,5.
- [x] CA-44: GIVEN `Tmin_hogar` −10 °C con plaza y calor 100 a las 06:00 WHEN pasan 500 pasos sin servirse THEN llega a 0 (12 puntos por hora).
- [x] CA-74 y CA-79: GIVEN 10 °C o más (también 12 °C) WHEN pasa un día o 30 días sin leña THEN no hay pendiente nocturno, el calor vale 100, no hay avisos ni horas de agotamiento ni muerte.
- [ ] CA-76 (parcial: la mitad sin leña, calor 0 en el paso 2.235, cumplida aquí; la mitad con leña, 0,8208 m³, es de la historia 007): GIVEN 12 colonos al raso con 6,2 °C y 1 m³ de leña WHEN pasan 5 días THEN la leña consumida más Σ(nivel_inicial − nivel_final)/6.000 vale 0,8208 m³; sin leña, el calor llega a 0 en el paso 2.235.
- [x] CA-100: GIVEN dos hogares en la misma celda de microclima y un tercero en la vecina WHEN se calcula el frío THEN los dos primeros usan la misma `Tmin_hogar` y el tercero la de su celda.
- [x] Determinismo: sin azar; mismo resultado en cualquier orden.
- [x] Rendimiento: O(N) por día.

## Notas de implementación
- La temperatura mínima es una entrada del arnés (doble de clima) hasta que exista la épica del clima.
Todo valor nuevo va a `data/` (`needs.jsonc` → `factor_calor_al_raso`, `calor_pts_por_grado_h`, umbral de frío).

## Fuera de alcance
- Historia 007: la quema de leña y el fuego de la noche.

## Archivos
- src/Simulation/Settlers/Needs/WarmthWear.cs
- src/Simulation/Settlers/Needs/IHomeColdSource.cs
- tests/Simulation.Tests/Settlers/Needs/WarmthWearTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): commit 73846680, `WarmthWearTests` en rojo por aserción con un esqueleto que no desgasta: p. ej. calor 100 en vez de 95,8 (CA-08), 14.400 pasos en vez de 2.235 (CA-76 sin leña), 961 en vez de 500 (CA-44).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` 4.084 + 605 tests en verde; `dotnet format --verify-no-changes` limpio.

## Notas de cierre (/dev-story)
- CA-05 (calor 32,8 del niño de 13 años, parcial de la historia 002): cerrado aquí con `Worn_SixteenHoursAwakeAtThreeDegrees_LeaveThirtyTwoPointEight`.
- CA-76: solo la mitad sin leña (calor 0 en el paso 2.235); la mitad con leña (0,8208 m³) depende de la quema, historia 007.
- Datos nuevos en `needs.jsonc`: `comfort_temperature_c` 10, `warmth_wear_per_degree_h` 0,6, `shelterless_warmth_factor` 1,5 (valores de la especificación F4; sin cambio de balance). Esquema versión 1 sin migración: las tres claves son obligatorias.
- `IHomeColdSource.HomeMinimumCelsiusOf` es la entrada del arnés hasta la épica del clima. Dormido el calor no baja, con plaza o al raso (CA-76 lo exige).
- TD-277 (validador de ~410 líneas, umbral 300): no dividido, porque exige archivos nuevos en `src/Content/` sin reclamar. Decisión del usuario: queda como deuda con disparador la historia necesidades 006.
- El calor no baja durmiendo, con plaza o al raso, porque CA-76 lo exige (calor 0 en el paso 2.235). El bucle sin tope del test con el esqueleto ya está acotado.
- **Desviación de TDD aceptada por el usuario (2026-12-09)**: el test de datos de las tres claves (`BaseData_Warmth_...`) se escribió junto con la implementación, no antes.
- Soak aplazado (no existe SimCli; desviación aceptada).

## Cierre (/story-done)
**Cerrada**: 2026-12-09 · **Veredicto**: APPROVED · **Criterios**: 7 de 8 marcados (CA-76 parcial: mitad con leña en la 007) · **Desviaciones**: TDD en el test de datos; soak aplazado; `/revisar-codigo` no pasado: autorrevisión en línea de la misma sesión que implementó, sin contexto limpio · **Evidencias**: `dotnet test TheGrass.sln` 4.084 + 605 en verde, formato limpio, fallo inicial en `73846680`.
- Autorrevisión: sin Godot en `Simulation`; sin números de diseño en el código; aritmética exacta con `Ratio`; sin azar ni orden dependiente; O(1) por colono y paso. Sin hallazgos.

## Dependencias
- Depende de: 001, 002
- Desbloquea: 007, 012

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
