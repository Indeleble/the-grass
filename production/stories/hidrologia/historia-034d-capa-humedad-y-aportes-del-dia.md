# Historia 034d: Capa Humedad publicada y aportes al suelo del día

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a la 034b. **No la necesita la hierba**: puede ir después del MVP
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-034d-capa-humedad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Criterios que estaban en la 034b y no cabían (sesión r781).
**ADR**: ADR-0013 (aprobado), D8, D10; ADR-0010 (aprobado), D5 · **Ensamblado**: Simulation

## Criterios de aceptación
- [ ] La capa diaria publicada es el mismo objeto que leen los sistemas, sin copia.
- [ ] La vista de riego es la foto más los aportes al suelo posteriores a ella; la capa dispersa entra en hash y guardado y se vacía al llegar la foto siguiente.
- [ ] Sin humedad no se publica la capa.
- [ ] Publicar ≤ 1 ms; la capa dispersa cuesta según las celdas con aportes, nunca según el mapa. `[PREGUNTA: aplicada la recomendada]`

## Archivos
- src/Simulation/Water/HumidityView.cs (nuevo)
- src/Simulation/Water/WaterPublication.cs
- src/Simulation/Session/GameSession.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs
- Test: tests/Simulation.Tests/Water/HumidityViewTests.cs (nuevo)
- Al repartir se recuenta: hoy nadie pide aportes al suelo desde la partida (riego) ni hay ninguna `IDailyLayerSource` del agua.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 024 (hecha), 034b; publicacion-a-la-vista 004.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] /revisar-codigo aprobado.
