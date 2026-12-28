# Historia 059: El río no sube a sus orillas ni se frena en los recodos

> **Épica**: hidrologia · **Estado**: Bloqueada (decisión del usuario: cambia la fórmula de la nota del 2026-12-04 de ADR-0001, aprobado) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: bug visto por el usuario jugando (2026-12-28, semilla `development`): zanjas sin conexión con el río se llenan de agua. Diagnóstico: sesión r1065
> **Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada), reglas 1 y 2 · **ADR**: ADR-0001, notas del 2026-12-04 y 2026-12-12; `agua-nucleo.md` §3
> **Cambia la simulación**: sí, el hash del agua desde el primer paso.

## Causa
El agua es de verdad y viene del río; no la inventa la vista. En primavera el río se sale de su cauce y cubre el lecho seco con una película de unos 2-3 cm, por debajo de los 5 cm que se dibujan (`visible_min_depth_m`). La zanja la recoge hasta que se ve.

El río se sale por un defecto del solver, no por el caudal ni por el cauce. La difusión θ mezcla el caudal de cada cara con el de las dos vecinas en la misma dirección, aunque una sea el cauce y la otra la orilla. El cauce es una escalera de celdas, así que pasa en cada recodo, con dos efectos:
1. **Frena el río**: la cara del cauce se mezcla con la de la orilla, casi parada, y el nivel sube.
2. **Sube agua a la orilla**: si la orilla está mojada, su cara recibe parte del empuje del río y saca agua del cauce aunque su superficie esté por debajo del borde.

## Medidas (gemela de CPU, Release; medidores desechables, ya borrados)
**Zanja de 16 × 40 m y 1 m de hondo, a 12 m del cauce, valle `development`, sin lluvia:**

| | Hoy | Con la regla provisional |
|---|---|---|
| Agua en la zanja a 12 m | 0 en el paso 300; 0,61 m en el 780 (13 h de juego) | 0 en el paso 1.600 |
| Agua en la zanja a 40 m | 1 cm en el paso 780 | 0 en el paso 1.600 |
| Lámina mediana del cauce (orillas de 0,50 m) | 0,51 m (r710) | 0,47 m |
| Agua total del valle | 22.158 m³ (paso 780) | 9.651 m³ (paso 1.600) |

- Sin río (caudal 0) las zanjas quedan secas y no hay agua fuera del cauce: toda viene de él. Ninguna infracción de conservación en el barrido de caudales (0, 25 y 50 %).
- Con el 25 % del caudal el río **también** se sale y la zanja a 12 m llega a 5,7 cm en el paso 1.200: bajar el caudal no lo arregla.
- El cauce está bien generado (3 semillas): continuo por caras, orillas de 0,5 m, pendiente ~0,00065.
- Quitando solo el freno (efecto 1), el cauce baja a 0,41 m pero siguen saliendo unos 15.700 L/s por encima de orillas más altas que el agua, y la zanja se llena. Quitando los dos, salen 81 L/s.
- Recién excavada, la zanja está seca; se llena cuando le llega la película. Encaja con lo que vio el usuario (vacías al excavar, llenas al poco). Excavar en pausa no se ha probado: por lectura, la orden solo cambia la cota del lecho y se aplica en el paso siguiente.

**No comprobado:** la GPU no se ha ejecutado. Su núcleo (`water_step.glsl`, `neighbour_flow`) tiene la misma fórmula y el usuario lo vio con ella.

## Decisión pendiente
[PREGUNTA] ¿Se cambia la difusión θ para que solo mezcle caras con una lámina parecida?
- **A (recomendada)**: una cara vecina cuya lámina sea menos de la mitad o más del doble de la propia no cuenta y se usa el caudal propio, como ya se hace en el borde del mapa. Es la regla provisional de la tabla. **No está terminada**: ver «Por resolver».
- **B**: quitar la difusión (θ = 1). Descartada: vuelve la inestabilidad en agua quieta que la motivó (S-7f, S-7g).
- **C**: bajar el caudal o ahondar el cauce. No quita la causa: el agua seguiría subiendo a las orillas.

Regla provisional, en `FaceMoves.NeighbourFlow` antes del `return`:
```csharp
var sheet = SurfaceFlux.DepthUnits(Side(cell, current), Side(other, current));
before = along > 0
    && Alike(SurfaceFlux.DepthUnits(Side(cell - stride, current), Side(cell, current)), sheet) ? before : own;
after = along + 2 < length
    && Alike(SurfaceFlux.DepthUnits(Side(other, current), Side(other + stride, current)), sheet) ? after : own;
// Alike(a, b): 2a >= b && 2b >= a
```

## Por resolver al implementar
- `FullBasin_SpillsOverTheLowestLipAndKeepsItsCapacity` falla con la regla: la balsa queda un 1,4 % por debajo de su capacidad (59.174 de 60.000 unidades), porque el agua sale por el labio con inercia. Hay que afinar la regla, no aflojar el test.
- Fallan también tres huellas del estado (`CpuWaterSolverGoldenTests` ×2, `DamBreak_…`): es lo esperado al cambiar la fórmula; se renuevan.
- La lámina en llano sigue estable en los 5 casos medidos (0,6-1,3 mm; límite 3). Falta repetir la validación de tormenta e hidrograma de la nota del 2026-12-04.
- Coste: lee cuatro lados más por cara mojada. Sin medir en CPU ni en GPU.
- Quedan salidas por sitios de orilla baja: la charca (36 L/s) y las bocas de dos ramblas (0,34 y 0,40 m; 34 y 10 L/s). Es agua que baja, no el defecto, pero deja 612 m³ fuera del cauce en el paso 1.600.
- El cauce queda casi lleno (0,47 de 0,50 m). En el pico de crecida (3 días, 0,605 m³/s frente a 0,365) es de esperar que desborde y moje zanjas cercanas; sin medir. Si no se quiere, es una decisión de caudal aparte.

## Criterios de aceptación
- [ ] CA-H059-1: el agua no pasa del cauce a una orilla mojada más alta que su superficie (`WaterBelowTheBank_IsNotLiftedOntoIt`).
- [ ] CA-H059-2: un cauce que gira en cada celda lleva la misma lámina que uno recto, ± 10 % (`AChannelThatTurnsAtEveryCell_RunsAsDeepAsAStraightOne`).
- [ ] CA-H059-3: en el valle `development`, con el caudal base de primavera, una zanja a 12 m del cauce sigue seca al cabo de un día de juego (lenta).
- [ ] CA-H059-4: `FullBasin_…` y `FlatSheetStabilityTests` pasan sin cambiar sus tolerancias.
- [ ] CA-H059-5: la GPU aplica la misma regla y pasa su comparación con la gemela (`tests/WaterGpu.Harness`).
- [ ] CA-H059-6: coste por paso antes y después, anotado, en CPU y GPU.

## Archivos (3 o 4 de producción)
`src/Simulation/Water/FaceMoves.cs`, `src/WaterGpu/water_step.glsl`; si el factor 2 se sube como coeficiente, `WaterKernelCoefficients.cs` y `src/WaterGpu/GpuWaterCore.cs`.
Documentos (principal, modo admin): nota en ADR-0001 y `agua-nucleo.md` §3.

## Evidencias
**Fallo inicial** (2026-12-28, `WindingChannelTests`; quedan con `Skip` hasta la decisión):
- `WaterBelowTheBank_IsNotLiftedOntoIt`: `Range: (0 - 10) Actual: 101`.
- `AChannelThatTurnsAtEveryCell_RunsAsDeepAsAStraightOne`: `Range: (6196,5 - 7573,5) Actual: 11167`.

Con la regla provisional pasan las dos.
**Verde final** (lo rellena /dev-story):

## Hash y soak
Cambia todo el soak y el punto del día 1 12:00: renovar las líneas base necesita el OK del usuario. Conviene repasar los tests que cuentan con la película (herramientas 087) y las medidas de la vegetación 038 y 039.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
