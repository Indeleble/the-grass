# Previa de `sesion/r731-terreno-093` (r737, solo lectura)

Diff `main...sesion/r731-terreno-093` (`0ebb61f9..515c871a`): historia 093, 5 archivos de producción, 2 de test, glosario y ficha. Filtro: `comprobar-premisas.ps1`, sin hallazgos; `comprobar-historia.ps1 -Rama`, sin problemas; `comprobar-deuda.ps1 -Rama`, solo TD-462 exacta (la cierra la 093b). No he ejecutado `dotnet`: los tests en verde son los que declara la sesión, y lo de abajo sale de leer el código.

Veredicto: APROBADA
Hallazgos abiertos: 0

## Hallazgos
Ninguno serio ni medio. Dos menores, descartados con motivo:

1. **Menor, descartado. `WallDemolition.cs:39-43` no rellena `StockpilePreparation`.** La propiedad nueva se documenta como «la parte de `Work` que prepara los acopios», pero en una demolición vale 0 aunque su trabajo sí la incluya. Escenario: si un día la demolición lleva huella, un acopio que se llena entre la vista y la orden la rechazaría con `ResultChanged`. Motivo: nadie lee hoy ese dato en una demolición y la ficha la deja fuera de alcance. Quien ponga huella a la demolición tiene que rellenarlo.
2. **Menor, descartado. `SegmentVolumes.cs:55` (`checked(surface - target)`) ahora se alcanza desde `Validate`.** Con huella y una cota cercana a `int.MinValue`, desborda y lanza en vez de rechazar. Motivo: con un área normal, el talud de esa cota no aterriza y el encargo no llega a tener tramos; hace falta un área sin borde, es decir, el mapa entero. Ninguna herramienta manda eso. No lo he reproducido.

## Comprobado y correcto
- **Determinismo y orden:** partes en el orden del comando; celdas de la huella ordenadas por índice (`TargetSurface`, `WithLines`); sustratos en `SortedDictionary` por número; todo son enteros. Cada lista lleva su recuento, así que dos evaluaciones distintas no dan los mismos bytes por concatenación.
- **Misma función en los dos lados:** la captura evalúa con el mismo `WorkOrderValidation` (`CaptureEarthworksReader.cs`), y su previsión de acopios comparte cálculo con la del estado. Que ambas huellas coincidan sobre una captura real lo prueba la 093b (su primer criterio).
- **Encargo no construible:** no tiene tramos, así que no se piden volúmenes de celdas fuera del mapa. La huella manda sobre el motivo, como en caminos. Los solapes entre partes de un lote salen de las celdas, que sí están en la huella.
- **Códec:** la huella va al final, con validez y valor. Las versiones 1 a 5 se leen sin huella. Un byte de validez que no sea 0 o 1 lanza `InvalidDataException`. Con validez 0 el valor se ignora, igual que en `BuildRoadCodecs`.
- **Tests:** el commit `test(...)` va antes que el `feat(...)`, con firmas que compilan y fallo por aserción. Cubren los ocho criterios.
- **Fusión:** `git merge-tree` con `main` no da conflictos.

## Qué invalida la huella
| Cambio entre la vista y la aplicación | ¿Rechaza? | Valoración |
|---|---|---|
| Cota de una celda que altera trabajo, volúmenes o taludes | Sí | Correcto |
| Sustrato o roca de lo que se corta | Sí | Correcto: el trabajo no lo distingue y el volumen sí |
| Solo si la tierra lleva suelo o no, con el mismo sustrato | No | Correcto: el coste que ve el jugador tampoco lo separa (`TerraformingPlanEvaluator.AddCosts`) |
| Muro ajeno, otro encargo o edificio que afecta al encargo | Sí | Correcto: cambia el motivo o las celdas |
| Terreno fuera del encargo, sin efecto en él | No | Correcto |
| Agua del momento | No | Correcto: la validación no la lee (regla 14) |
| Sitio libre en los acopios | No | Ver decisión 1 |
| Acopio nuevo dentro del encargo (tramo de vaciado) | No | Correcto hoy: vaciar cuesta 0 y la vista no lo muestra. Si vaciar pasa a costar trabajo, entrará en la huella solo |

## Las dos decisiones aplicadas
1. **Acopios fuera de la huella: de acuerdo.** Depende de las existencias, que la regla 4 excluye. La resta es exacta: usa la misma previsión que se sumó a los cortes. Consecuencia: el trabajo real puede diferir del visto en las horas de preparar acopios, sin aviso. Además, la comparación de la vista (`PlanEvaluation`) sí las cuenta, así que esa revalidación puede frenar por lo que el dueño acepta. La ficha ya lo dice y lo deja para otra historia.
2. **Huella opcional: de acuerdo.** ADR-0003 (pautas) la exige a «todo comando del jugador que nace de una vista previa», no a los mods ni al modo de validación. Consecuencia: si la herramienta olvida la huella, nada lo detecta en el dueño. **Hoy es así**, porque `CommandOf` aún no la envía. La 093b lo cubre con el parámetro obligatorio y un criterio sobre el comando enviado.

## Para la principal
- La rama sola no cambia nada para el jugador: TD-462 sigue abierta hasta integrar la 093b.
- Las dos decisiones siguen marcadas `[PREGUNTA]` en la ficha, pendientes del usuario.
