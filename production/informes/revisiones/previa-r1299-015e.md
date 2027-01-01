---
titulo: Revisión previa de r1299-015e
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-015e-el-tramo-nuevo-no-empieza-mas-alto.md
---
# Revisión previa: r1299-015e (obras 015e, la acequia que nace de un corte)

> Primera revisión: `r1302-revision-015e`, independiente y de solo lectura, `5333f1f7b`..`bedd02ac9`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 1

El caso normal (cortar y seguir, sin reabrir, en seco) está bien. Fallan dos casos menos comunes de la rama, y el de la raya se confirma y es anterior a ella.

## Hallazgos
1. **[MEDIO] Si se reabre la acequia cortada y se alarga, el límite sale de la punta equivocada.** De la rama.
   - **Dónde**: `src/Simulation/Preview/DitchPlanEvaluator.cs:136` (`Limit`) toma la punta de la cortada más cercana al punto del corte. Al alargarla, ese punto queda a mitad de la acequia y ya no es una punta.
   - **Escenario**, con la herramienta: terreno llano, pendiente 2 %, acequia de (41, 41) a (51, 41) con hondo 0,5, corte a 0,3 hasta (61, 41). Terminar, reabrir la primera por el corte, volver a hondo 0,5, seguir y terminar:

     | La primera se alarga hasta | Fondo de la primera junto al corte | Fondo de la nueva ahí | Efecto |
     |---|---|---|---|
     | (51, 61) | 0,66 m de hondo | 0,50 m | queda 0,16 m **más alta**: lo que la historia prohíbe |
     | (51, 45) | 0,66–0,70 m | 0,74 m | cava de más |

   - **Arreglo**: usar la cara más baja de la cortada que toque la casilla del punto compartido, y la punta más cercana solo si ninguna la toca (boca). También resuelve un anillo cuyas dos puntas estén en el corte, donde hoy gana la primera.
   - **Lo mismo en la nueva** (leído, no probado): si se reabre y se alarga por el corte, `UnderTheLimit` (`DitchJoint.cs:109`) limita una punta y no el punto compartido. El techo debe ir en la cara que lo toca, sumando la caída hasta ella. Test antes para los dos.
2. **[MEDIO] Un corte dentro del agua quita el «a nivel» automático.** De la rama.
   - **Dónde**: `DitchJoint.cs:19`. `Continues` pasa a ser cierto con solo tener techo, y `IsLevel` (`DitchDirection.cs:146`) ya no mira las puntas.
   - **Escenario**: pendiente 0, corte en el río, y la nueva sube a un campo 0,5 m más alto. Por CE-103 (boca solo en la punta baja) debe salir a nivel. Con hondo 0,5 en las dos (corte por ancho), el fondo en el campo queda a 10,00 m y no a 9,50; con 0,8, a 9,70 y no a 9,20. El agua del río no llega al campo. Sin `CutFrom`, como antes de la rama, sale a nivel.
   - **Arreglo**: que el techo no cuente en `Continues` si esa punta es una boca: ahí no continúa a ninguna acequia, hay agua en medio. El límite se sigue aplicando después. Test con hondo 0,5 y 0,8; con 0,3 no se nota, porque el límite iguala todo el fondo.
3. **[MEDIO] Un corte en una raya entre casillas deja una cara sin excavar.** Confirmado. **Anterior a la rama**, y solucionable: detalle en la sección siguiente.

## El corte en la raya (x = 50,00 m)
- **Confirmado**: cortando en x = 18,00 m, la primera acaba en la cara 7|8, la nueva empieza en la 9|10 y la 8|9 queda sin canal. El plano sale construible y el gestor del comando lo acepta: dos acequias que parecen unidas y no se pasan el agua.
- **No es de la rama**: las caras son idénticas sin `CutFrom`, y la rama no toca `ChannelWalker.cs`. Ocurre también con dos trazos sueltos que comparten punta.
- **Causa**: en `src/Simulation/Geometry/ChannelWalker.cs:149-151`, un trazo que llega a una raya se queda en la casilla de la que viene y uno que sale empieza en la casilla hacia la que va. Cada regla es correcta por separado; nadie cruza la cara.
- **Alcance**: con 56 combinaciones de llegada y salida, quedan separadas 30 en una raya y 46 en una esquina. Con el ratón es raro (los puntos van en mm: en torno a 1 de cada 1.000 cortes), pero no avisa.
- **Arreglo recomendado**: que un punto de acequia nunca caiga en una raya. Al colocarlo (`ToolPlan.Place`, solo subherramienta de acequia), si X o Z es múltiplo de `GridResolve.CellSizeMm`, sumar 1 mm a esa coordenada. Con el punto a +1 mm, las 56 combinaciones se tocan, en raya y en esquina. He probado el efecto del milímetro, no el cambio en la herramienta.
  - Hacerlo antes de ajustar la curva, para no romper la tangencia, y con el imán en cuenta: si engancha a una punta ya construida sobre una raya, el hueco sigue.
  - **No** tocar `ChannelWalker`: es la regla de ADR-0020 D2, y el gestor del comando recalcula con ella las caras.
- **Dónde**: no cabe en la 015e (ya son 6 archivos). Historia de arreglo pequeña en esta misma rama, con test antes.

## Deuda solucionable pendiente
- El hallazgo 3: anterior a la rama, pero encontrado por su sesión y con arreglo conocido.

## Pruebas
- **Al azar** (temporal, ya borrada), 2.000 planes con corte en seco, terreno llano o irregular, pendiente de 0 a 1 %, hondo de 0,2 a 0,8 y a nivel en una cuarta parte: 1.890 construibles. La nueva queda más alta: 0. Depende del sentido en que se dibuja: 0. Rechazados por el gestor: 0.
- `DitchPlanEvaluatorTests` y `HydraulicWorks` de Simulation (sin lentas): 377 en verde. `Tools` de Presentation: 1.835 en verde.
- `comprobar-premisas.ps1`, `comprobar-deuda.ps1` y `comprobar-historia.ps1`: nada. La fusión con `main` no da conflictos; no la he compilado.
- **No repetido**, lo cita la ficha: todas las rápidas y el hash con río (`535b9d6f9013378b`). No he pasado `comprobar-antes-de-revisar.ps1` ni he probado en el juego.

## Mirado y descartado
- **Deshacer y rehacer**: la identidad del trazo se guarda en los pasos; dos cortes rehechos siguen enlazados.
- **Fantasma**: pasa por el mismo `PlanOf`, así que enseña el límite antes del clic.
- **Cortada que ya no está en el plano o que no da fondos**: no hay límite y no falla.
- **6 archivos de producción**: explicado en la ficha; no pasa del tope de `CLAUDE.md`.
- **TDD**: el commit de test va antes, con aserciones que fallan.
