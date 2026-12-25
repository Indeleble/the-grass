# Historia 028: La hierba sigue al agua cada día

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: En curso (2026-12-26, sesión r832; la 027 ya está en `main`)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r832-veg-028
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Condición previa**: ninguna (`src/Simulation/Vegetation/` ya existe y está autorizada).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 15, 18, 21 y 24; F8
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-17, CA-18, CA-33 (h a 0), CA-40 (rangos)
**Requisitos**: TR-veg-003
**ADR**: [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado); [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) — humedad y acuífero (estado: aprobado)
**Resumen del ADR**: 0002: la vegetación corre en la fase 3 del paso que cierra el día, tras hidrología, con particiones fijas; el cierre entero cabe en 50 ms con 10⁵ plantas; 0013: vegetación lee la foto diaria de H y entrega cobertura y coeficiente de consumo (T_plantas sin ET0) por trozos sucios.
**Versión del ADR**: 0002 = 2026-12-01, 0013 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] CA-17 sobre un mapa: con humedad la hierba sube; cuando baja, lo que pierde pasa a la biomasa seca de su celda.
- [ ] CA-18 sobre un mapa, con H_ef ≤ 10 todo el verano: al acabar, h es 0 en las celdas que empezaron sin hierba; en las que la tenían queda el 6,5 % de la que había (± 0,2 puntos por el redondeo) `[PREGUNTA: aplicada la recomendada]` (épica, pregunta 11).
- [ ] CA-33: una operación aparte del paso diario recibe las celdas cambiadas por una obra y las vacía en el acto: su h y su biomasa seca pasan a 0, y la masa entera (la verde, h × `biomasa_herb_kg_m2`, y la seca) sale como aporte de materia orgánica de la celda. Mientras no haya sistema de suelo la recibe un puerto neutro que la suma. Las demás celdas no cambian y una celda sin hierba no entrega nada.
- [ ] Conservación: en un año con lluvia, verano y obras, masa que pierde la hierba verde (agostada o quitada por una obra) = biomasa seca guardada + aporte entregado, con diferencia 0 en la unidad mínima.
- [ ] El redondeo diario no deja a la hierba ni a su humedad paradas antes de su objetivo, tampoco con las tasas mínimas del esquema (aviso de la revisión de la 027: 0,1 % con los datos actuales y 2,7 % con la tasa mínima).
- [ ] Una celda que deja de ser libre pierde su hierba poco a poco, y esa masa pasa a seca.
- [ ] Lo que no cabe en la biomasa seca (027) sale por el mismo puerto de materia orgánica.
- [ ] Mismo hash con 1 y con N hilos.
- [ ] Rendimiento: un banco con la etiqueta `Slow` recorre 2.048 × 2.048 celdas en el peor día (toda la hierba cambia) con 8 hilos y en Release; las cifras con 8 y con 1 hilo quedan en Evidencias y no pasan de 15 ms con 8 `[PREGUNTA: aplicada la recomendada: la mitad de los 30 ms que el spike reserva a toda la ecología]`.

## Notas de implementación
- Se recorre todo el mapa cada día, como pide la regla 24. El spike de ecología ya no bloquea: sin plantas, suelo ni copas, lo que quedaba por saber es este coste, y se mide aquí.
- Si no cabe en 15 ms, la sesión para y lo dice: el arreglo (solo lo que cambia, por bandas o repartido durante el día, la opción que planteó el usuario) es una historia nueva y puede tocar la regla 24.
- La operación que vacía celdas no recorre el mapa: su coste es proporcional a las celdas que recibe. Quién la llama, y en qué paso, es de la 029.
- La humedad entra por `ICellMoisture`, con un doble en las pruebas: no espera a hidrología. En la partida la dará la cercanía al agua (040).
- Celda libre = `FreeCells` (026). Los caminos (`RoadSurfaceCells`) se resuelven una vez por cambio de la red, pero `WorkOrders.TryGetUnfinishedAt` recorre todos los encargos y `Stockpiles.Covers` todos los acopios en cada celda: la medida del rendimiento se hace con caminos, encargos y acopios y, si hace falta, esas celdas se piden una vez por paso.

## Fuera de alcance
- Pudrir la hierba seca (F10, CA-24): después del MVP.
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/HerbaceousDayStep.cs (nuevo)
- src/Simulation/Vegetation/HerbaceousLayer.cs
- src/Simulation/Vegetation/OrganicMatterInput.cs (nuevo; el puerto y su neutro)
- src/Simulation/Vegetation/FreeCells.cs (recontado el 2026-12-26: obras y acopios, una vez por paso)
- Test: tests/Simulation.Tests/Vegetation/HerbaceousDayStepTests.cs (nuevo), HerbaceousDayStepCostTests.cs (nuevo) y HerbaceousGrowthTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**:

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~HerbaceousDayStepTests"`, 2026-12-26, con las firmas vacías: 22 fallan y 2 pasan (`Run_AtItsTarget_StaysThere`, que pide que nada cambie). Por ejemplo:

```
Run_MoistAndThenDrier_...            Assert.Equal() Failure: not within tolerance 0,01   Expected: 0,26    Actual: 0
Run_DrySummer_...                    Assert.Equal() Failure: not within tolerance 0,002  Expected: 0,065   Actual: 1
Run_ForLongEnough_ReachesItsTarget.. Assert.Equal() Failure                              Expected: 3000    Actual: 0
Clear_OfACell_GivesAllItsMass...     Assert.Equal() Failure                              Expected: (0, 0)  Actual: (1300, 700)
Run_WithNoRoomForMoreDryGrass_...    Assert.Equal() Failure                              Expected: 65535   Actual: 65435
Run_AsksTheRoadsBeforeAnyThreadDoes  Assert.True() Failure                               Expected: True    Actual: False
```

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 007, 026, 027.
- Desbloquea: 029.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
