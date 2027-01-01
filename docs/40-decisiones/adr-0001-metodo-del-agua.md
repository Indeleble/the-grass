---
titulo: ADR-0001 — Método del agua
sistema: transversal
estado: aprobado
fecha: 2026-11-29
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/agua-nucleo.md, docs/30-investigacion/sintesis-agua.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/30-investigacion/spike-agua-optimizacion-tormenta.md, docs/30-investigacion/spike-agua-cfl-local-acequias.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md]
sustituye: nada
origen: sesión en paralelo adr-agua (sin usuario delante); recoge las decisiones del usuario del 2026-11-29 sobre la síntesis del agua
---

# ADR-0001 — Método del agua

## Resumen
El agua superficial de todo el mapa se calcula con una sola rejilla 2D explícita de 2 m en la GPU (paquete P1 de la síntesis), con una gemela en CPU obligatoria para las pruebas. Este ADR fija el método, sus renuncias y cómo encaja un cálculo en GPU con la regla de que `src/Simulation` no referencia Godot.

## Fecha de la decisión
2026-11-29 (decisiones del usuario sobre `sintesis-agua.md`, sección 4). Segunda ronda del mismo día (el usuario acepta las recomendadas): D13 = A1 con el adaptador `TheGrass.WaterGpu`, y D14–D16.

## Última verificación
2026-11-29, frente a Godot 4.7.2 mono (prototipos de los spikes S-4, S-5 y S-7) y a la especificación aprobada de hidrología.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-agua-001 | Agua simulada en todo el mapa; método, orden fijo y nivel de detalle | D1: una sola rejilla 2D explícita de 2 m, sin red 1D ni zonas. Orden fijo: el de los núcleos por subpaso (`agua-nucleo.md` §3) |
| TR-agua-002 | Resolución del agua frente a la del terreno, con área de celda | D1: la misma rejilla que el terreno; celda de 2 m, `A_celda` = 4 m² |
| TR-agua-003 | CPU o GPU, con referencia en CPU para tests y soak | D2 y D10: GPU con compute obligatoria; gemela en CPU en `src/Simulation` |
| TR-agua-004 | Activación dispersa por zonas, coherente con lo que leen otros sistemas | Activación por trozos de 16×16 celdas dentro del solver; lo que leen los demás es la publicación con retardo (D5), igual en GPU y en la gemela |
| TR-agua-005 | Publicación del estado | Parcial: resumen por trozo en cada paso y lámina completa asíncrona (D5; `agua-nucleo.md` §9). Bandas de caminos y cadencias: ADR de publicación |
| TR-agua-007 | Determinismo del agua | D4, D5 y D11: enteros de 0,1 L, subpasos fijados con el resumen del paso k − R, despacho directo, tolerancia entre máquinas |
| TR-agua-008 | Guardado del estado del agua | Parcial: qué estado hay que guardar para continuar igual (D13, punto 5). Formato: ADR de guardado |
| TR-agua-009 | Presupuesto de coste por tick | D6 y sección Rendimiento: 4 ms de GPU por fotograma a 60 fps; lo que no cabe pierde tiempo real |
| TR-agua-010 | Asentamiento dentro de los 60 s de generación | D12: no explícito y, si cabe, unos días de G |
| TR-determinismo-001 | Mundo determinista por semilla | D11 y D13: mismo hash en la misma máquina y con el mismo solver; nada del resultado depende del reloj ni del reparto en fotogramas |
| TR-mapa-001 | Rejilla compartida agua/terreno; 4 a 8 km | D1 y D9: rejilla única de 2 m; 4 km de referencia, 8 km perdiendo tiempo real |
| TR-terra-005 | Rango y precisión de la altura | No lo decide: el solver recibe la cota efectiva por celda. Formato: ADR de rejilla |
| Premisa `CLAUDE.md`, Arquitectura | `src/Simulation` en C# puro, sin Godot | D13 |
| Premisa: agua en todo el mapa (síntesis §1) | 2D en todo el mapa, mismo método a cualquier velocidad | D1 |
| TR-agua-011 | Obstáculos dinámicos de cota elevada | D3 |
| TR-agua-012 | Canales más finos que la celda | D7 |
| TR-agua-013 | Paso del agua repartido en fotogramas con resultado idéntico | D6 y D14 |
| TR-agua-014 | GPU obligatoria; solver fuera de `Simulation` con gemela en CPU | D2, D10 y D13 |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono |
| Ensamblado | Simulation (contrato, planificador de subpasos, gemela) y un adaptador de GPU fuera de Simulation (D13) |
| Capa | Núcleo |
| APIs de Godot usadas | Solo en el adaptador: `RenderingServer.GetRenderingDevice()` (dispositivo principal), sombreadores de cómputo en GLSL, listas de cómputo con despacho directo, `BufferGetDataAsync`, buffers de almacenamiento |
| Verificación | Sin verificar con Context7 en esta sesión. Medido con prototipos en 4.7.2: S-4 (render a la vez, lectura asíncrona), S-5 y S-7 |
| Qué probar antes de dar por buena la decisión | (1) El reparto de un paso en varios fotogramas da el mismo hash que sin repartir (sin medir; horas). (2) Una biblioteca de clases que referencia GodotSharp y compila sus sombreadores desde texto, si se elige A1 en D13. (3) Un fabricante de GPU distinto (AMD o Intel): que funcione y que quede dentro de la tolerancia |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | Ninguno (es el primer ADR; no hay ADR aprobados ni manifiesto de control) |
| Permite | ADR de tiempo y presupuesto; ADR de publicación del agua; ADR de guardado; ADR de rejilla y altura del terreno; ADR de canales finos (tras la especificación `agua/obras-hidraulicas`) |
| Bloquea | Todas las épicas del agua y las de los sistemas que leen la lámina |
| Nota de orden | La síntesis (§6) proponía nueve ADR. Este reúne el 1 (método), el 2 (determinismo y unidades), el 4 (tormenta), el 5 (obstáculos) y el 7 (asentamiento), y fija del 3, el 6, el 8 y el 9 solo lo que el método necesita |

## Contexto
### Problema
Hidrología pide agua superficial en todo el mapa, que responda a la terraformación y a las obras del jugador, con el mismo resultado a cualquier velocidad y hasta 10x. Ocho spikes y dos estudios han medido los métodos posibles (`sintesis-agua.md`). Falta fijar uno, con sus renuncias, y resolver un choque: el único método que cumple corre en la GPU con el `RenderingDevice` de Godot, y `CLAUDE.md` prohíbe que `src/Simulation` referencie Godot.

### Restricciones (técnicas, de rendimiento, de las premisas)
- Agua 2D en todo el mapa, sin zonas declaradas ni red de entidades; el mismo método a cualquier velocidad; cada paso del mundo es atómico (síntesis §1).
- Fidelidad: IoU ≥ 0,9 y error del pico ≤ 5 % frente a la 2D de 0,5 m en el hidrograma; la tormenta se compara con la 2D de 2 m (S2).
- Presupuesto: 4 ms de GPU por fotograma a 60 fps, lectura incluida (= 10x con un paso de 60 s por fotograma); 250 ms de CPU por segundo real con 16 hilos.
- Máquina de referencia: el portátil (i7-13700HX, RTX 4070 Laptop). GPU mínima objetivo: gama media de unos 4 años, solo estimada.
- Determinismo: mismo hash en la misma máquina (hidrología, regla 17, admite tolerancia entre máquinas).
- Edificios = obstáculo de cota elevada (`construccion/edificios`, regla 10). Ríos y cauces son orografía.
- `src/Simulation` sin Godot; balance en `data/`; SimCli y /soak-test corren sin ventana.

### Spike
Síntesis: `docs/30-investigacion/sintesis-agua.md` (claves S-1 a S-8, EA y RR). Cifras de G (2D explícita a 2 m en GPU, valle de 4 km, con el render a la vez; **M** = medido, **E** = estimado):

| Escenario | G, α = 0,7 | G, α = 0,85 |
|---|---|---|
| Estiaje | 0,96 ms · 41x **M** | — |
| Primavera | 2,8–3,9 ms · 10–14x **M** | — |
| Pico | 3,1–4,1 ms · 9,8–12,8x **M** | 3,69 ms (−9 %) **M** |
| Tormenta de 20 mm, escorrentía 100 / 25 / 5 % | 145 / 94 / 39,5 ms · 0,28 / 0,43 / 1,0x **M** | 126 / 79 / 32,5 ms **M** |

- Fidelidad: hidrograma IoU 0,929 y pico ≤ 0,2 %; tormenta repartida frente a 2 m ≤ 0,8 %.
- Mismo hash con y sin render, con y sin tope de fps; balance 0.
- Lectura asíncrona con R = 3: 0 esperas; la lámina completa (16 MB) llega en 1 fotograma.
- Gemela en CPU: 1,0x / 0,27x / 0,23x / 0,01–0,05x; mismo hash con 1–16 hilos. Equivale a G con lluvia y obstáculos (volumen ≤ 1,5e-7, IoU ≥ 0,998).

## Decisión
D1–D16 son decisiones del usuario (2026-11-29; D13–D16 en la segunda ronda).

- **D1. Método.** Paquete P1: una sola rejilla 2D explícita con celda de 2 m, la misma del terreno, en todo el mapa. Sin celda de cálculo de 8 m, sin refinado y sin red 1D.
- **D2. GPU obligatoria.** El juego exige una GPU con compute (Vulkan). El solver corre en el `RenderingDevice` principal, con **núcleo fusionado** y **despacho directo**. No se usa el despacho indirecto.
- **D3. Obras finas a 2 m.** Muros en cualquier orientación, bancales con y sin pretil y filas de edificios se resuelven a la resolución de la celda. Los **edificios son obstáculos de cota elevada**: el agua los rodea o pasa por encima; sin aberturas.
- **D4. Unidades.** El agua de una celda es un entero en unidades de 0,1 L. Lo que sale de una celda es exactamente lo que entra en la vecina: balance 0.
- **D5. Lectura asíncrona con retardo fijo.** La CPU lee de la GPU un resumen por trozo en cada paso, sin bloquear. El paso k usa el resumen del paso k − R, con **R = 3 en datos**. Si una lectura no ha llegado cuando toca, se espera: nunca se usa otro resumen.
- **D6. Tormenta en pantalla.** Excepción a S1 **solo para el agua**: los subpasos de un paso del mundo se reparten en varios fotogramas para mantener 60 fps. El paso sigue siendo atómico para el mundo y su resultado es idéntico al de no repartirlo. Mientras dura, se pierde tiempo real (tormenta fuerte a ~0,25–0,4x).
- **D7. Acequias de 0,5–1 m.** Son un **canal en las caras de la celda** (ancho y cota de la zanja por cara), sin bajar la celda.
- **D8. Tormenta de diseño y α.** La lluvia de una tormenta se reparte en 1–3 h (hietograma, de `mundo/clima`); nunca cae entera en un paso. La duración es variable y cambiará según avance la partida y el clima regional; de momento, 1–3 h (usuario, 2026-11-29). El método debe admitir otras duraciones sin cambiar: lo que cambia es el coste de la tormenta. El factor de seguridad del paso de tiempo es **α = 0,85 en datos**.
- **D9. Tamaño de mapa.** El presupuesto se dimensiona para 4 km. El mapa de 8 km se admite perdiendo tiempo real (pico ~5–6x **E**, tormenta ~0,06x **E**).
- **D10. Gemela en CPU obligatoria.** La misma aritmética, en C# puro, para los tests, SimCli y /soak-test. No es un modo de juego.
- **D11. Determinismo.** Mismo hash en la misma máquina y con el mismo solver. Entre máquinas, y entre G y la gemela, tolerancia (no se adopta el núcleo de coma fija).
- **D12. Asentamiento.** Al generar: el método no explícito y después unos días de G (con su número en datos), si cabe en los 60 s. Si no cabe, solo el no explícito.
- **Aceptado como renuncia:** el meandro cerrado (a 2 m, IoU 0,70 y pico +36 % frente a 0,5 m) y la tormenta fuerte a velocidad alta. **Descartados:** los embalses automáticos (B).

- **D14. Presupuesto de agua por fotograma al repartir la tormenta: 10 ms, en datos.** Medido en S-9: tormenta de diseño en todo el mapa a 0,65x (1,0x con un 25 % del mapa) manteniendo 60 fps; con 4 ms bajaría a 0,19x. El regulador necesita un aviso previo cuando la lluvia acumulada activa todo el mapa (sin él, un fotograma de ~50 ms).
- **D15. Sin optimizaciones de núcleo por ahora.** Ninguna de las medidas en S-9 (`pack`, `shm`, `const`) gana ≥ 5 % en el pico; `pack` (−2,9 % en el pico, −6,7 % en la tormenta) se vuelve a mirar al implementar.
- **D16. Se guardan los caudales por cara** además de la lámina, para que cargar continúe con el mismo hash. El formato es del ADR de guardado.

### D13. Encaje con `src/Simulation` sin Godot
**Decisión del usuario (2026-11-29): alternativa A1**, con el adaptador en `src/WaterGpu` (ensamblado `TheGrass.WaterGpu`; la carpeta se crea con la primera historia del agua). Las alternativas están en «Alternativas consideradas», punto crítico. Con A1:

1. **`src/Simulation` define el contrato y toda la regla de juego del agua**: el estado (`WaterState`), el solver como interfaz (`IWaterSolver`), el planificador de subpasos (de qué resumen salen y cuántos son), la entrada de cada paso (cotas cambiadas, lluvia, extracciones y aportes, en orden estable) y la publicación a los demás sistemas. No referencia Godot.
2. **La gemela (`CpuWaterSolver`) vive en `src/Simulation`.** La usan los tests, SimCli y /soak-test. Emula el mismo retardo R.
3. **El solver de GPU (`GpuWaterSolver`) vive en un ensamblado adaptador nuevo, fuera de `src/Simulation`.** Es el único que referencia Godot además de `src/Game`. Solo implementa `IWaterSolver`: no contiene reglas, parámetros ni decisiones. `src/Game` lo crea al arrancar y se lo inyecta a la simulación.
4. **Dueño del estado.** El estado del agua es de la simulación. El solver guarda la copia de trabajo (en la GPU, o en memoria en la gemela) y nadie más la toca. Los demás sistemas solo leen lo que la simulación publica: el resumen del paso k − R y la última lámina completa recibida, con su número de paso. La vista puede leer las texturas del solver de GPU para dibujar, sin modificarlas.
5. **Guardado.** Se guarda en una frontera de paso. La simulación pide al solver el estado completo (lectura bloqueante, admitida al guardar) y añade los R resúmenes pendientes, para que tras cargar los subpasos sean los mismos. Al cargar, lo sube al solver. El formato del estado es el mismo con los dos solvers.
6. **Determinismo.** El número de subpasos lo calcula la simulación en CPU a partir del resumen k − R; el solver ejecuta exactamente esos. Las entradas del paso se ordenan en la simulación. El reparto en fotogramas lo decide quien llama y no cambia el resultado. El hash del estado se calcula sobre el estado exportado.

### Diagrama
```
src/Game (Godot) ──crea──▶ GpuWaterSolver (adaptador, Godot RenderingDevice)
     │                              │ implementa
     │ comandos                     ▼
     ▼                        IWaterSolver ◀──implementa── CpuWaterSolver (gemela)
src/Simulation ──────────────────▲                              ▲
  fase 1 comandos → cotas        │ BeginStep / Advance          │
  fases 2-3 extracciones/aportes │ resumen k−R, lámina          │
  fase 4 agua ───────────────────┘                              │
  fase 5 instantánea → otros sistemas        tests · SimCli · /soak-test
```

### Interfaces
Internas de `src/Simulation` (no son ModApi). Los nombres son una propuesta; el detalle está en `agua-nucleo.md`.

```csharp
namespace TheGrass.Simulation.Water;

public interface IWaterSolver : IDisposable
{
    // Full upload: new game or load.
    void Load(WaterState state);

    // Starts world step k with a substep count already fixed by the simulation.
    void BeginStep(long step, WaterStepInput input, int substeps);

    // Runs at most maxSubsteps of the current step; returns how many remain.
    int Advance(int maxSubsteps);

    // Per-chunk summary of a finished step; false while the readback is in flight.
    bool TryTakeSummary(long step, out WaterChunkSummary summary);
    WaterChunkSummary WaitSummary(long step); // blocking fallback, keeps determinism

    // Full sheet, asynchronous.
    void RequestSheet(long step);
    bool TryTakeSheet(out WaterSheet sheet);

    // Blocking; only at a step boundary (save, hash).
    WaterState ExportState();
}

public static class WaterSubstepPlanner
{
    public static int Plan(WaterChunkSummary laggedSummary, WaterSolverParameters parameters);
}
```

Los mods no ven el solver. Actúan con comandos (terraformar, construir) y leen la publicación por la ModApi, cuando exista.

### Pautas de implementación
- `src/Simulation` **no debe nunca** referenciar Godot ni el adaptador de GPU. El test de arquitectura lo comprueba.
- El adaptador de GPU **solo** implementa `IWaterSolver`. **No debe nunca** leer `data/`, decidir subpasos, ordenar entradas ni contener valores de balance: todo le llega por la interfaz.
- Toda cantidad de agua **debe** ser un entero de 0,1 L. Lo que una cara quita a una celda **debe** ser el mismo entero que da a la otra.
- Los subpasos del paso k **deben** salir solo del resumen del paso k − R y de los parámetros. **No deben nunca** depender del reloj, de los fps ni de cuándo llegó una lectura.
- Si el resumen k − R no ha llegado, **se espera** (`WaitSummary`). **No se usa nunca** un resumen más viejo o más nuevo.
- **No se usa** despacho indirecto. Las listas de trozos activos tienen capacidad fija y no pueden desbordar.
- El reparto de un paso en fotogramas **no debe** cambiar la secuencia de núcleos ni sus argumentos. Los comandos que llegan a mitad de un paso entran en la fase 1 del siguiente.
- Ningún sistema **debe** leer el estado de trabajo del solver. Solo la publicación, con su número de paso.
- R, α, el tamaño de trozo, la cadencia de activación, el presupuesto por fotograma y los días de G del asentamiento **deben** estar en `data/`.
- Todo cambio del núcleo **debe** hacerse a la vez en la gemela y en la GPU, y pasar las pruebas de equivalencia.
- La gemela **debe** dar el mismo hash con cualquier número de hilos.
- Con α > 0,7, la lluvia de una tormenta **no debe** caer entera en un paso. La validación de datos rechaza un hietograma de menos de 1 h con α > 0,7.

## Alternativas consideradas
### Del método
#### Alternativa 1: P2 — rl8, subrejilla de 8 m con refinado automático a 2 m
- Descripción: cálculo a 8 m sobre el relieve de 2 m; refina sola las celdas gruesas partidas por una barrera de ≥ 0,10 m.
- Pros: tormenta del 100 % a 1,8–2,8x **E**; pico 16–25x **E**.
- Contras: todas sus cifras son estimaciones sin reloj ni GPU; fallan los bancales sin pretil; lámina fina y secado peores (IoU tras la bajada 0,38–0,56); tormenta de golpe +130 %; el coste sube con las hectáreas de bancales (+68 % en el pico con 20 ha); complejidad media-alta.
- Por qué no se eligió: no cumple todas las obras finas y habría que construirla en GPU para saber si rinde.

#### Alternativa 2: P3 — sg8s, 8 m con los obstáculos llevados a la cara
- Pros: tormenta 2,4–3,7x **E**; pico 28–41x **E**.
- Contras: muro diagonal con fuga del 66,6 %; bancal con pretil IoU 0,22; fila interior +56 %; todo estimado.
- Por qué no se eligió: las obras finas no retienen el agua.

#### Alternativa 3: P4 — P1 más CFL local por caras (D) en los pasos de ≥ 200 subpasos
- Pros: tormenta del 100 % a 84 ms (0,47x **M**, −42 %); el pico no cambia (mismo hash).
- Contras: mientras está activo, la llanura retiene +51 % de agua tras la bajada y falla la tormenta de golpe; sin medir en la gemela; tres núcleos más; un umbral que depende del mapa.
- Por qué no se eligió: complejidad alta para una mejora que no hace caber la tormenta. Se puede añadir después sobre P1 sin cambiar de método.

#### Descartadas con datos
- 8 m agregada en GPU: tormenta a 22–38x **M**, pero hidrograma con IoU 0,847. No cumple.
- M, multirresolución 8/2 m en CPU: 0,34x en el pico **M**.
- Agua 2 m solo en CPU: 0,23x en el pico **M**. Por eso la GPU es obligatoria.
- Embalses automáticos (B): ×1,00 en dos spikes; el CFL lo fija agua que corre.
- Paso local por trozos (L): ahorra ×2,4 de trabajo en la tormenta y cuesta +10–12 % en el cauce.
- Bloqueo temporal: +9–11 %. Trozo de 8×8: no ahorra tiempo.
- 1D compuesta: IoU 0,86 y frente 10–17 % tarde; excluida por la premisa.
- Subrejilla semiimplícita tipo 3Di: única vía conocida a la tormenta a ≥ 10x (~13–40x **E**), sin medir y de desarrollo alto.

### De las demás decisiones
- **Acequia tallada en la celda:** lleva el caudal como un canal de 2 m; llega un 40–80 % más tarde y almacena 1,4–1,8 veces más. Sin zanja, no llega. El canal de cara: error ≤ 1,3 %, retraso de 0–3 min.
- **Tormenta en pantalla:** (a) aceptar ~6–7 fps durante la tormenta (fotogramas de 147–170 ms); (c) además P4. Elegida (b), repartir.
- **Tormenta en un solo paso con α = 0,7:** cumple también la tormenta de golpe, pero es menos realista (los picos repartidos son un 13–77 % menores) y renuncia al −9 % del pico.
- **Meandro cerrado:** (b) medir la 0,25 m; (c) que la generación no los cree. Elegida (a), aceptarlo: afecta igual a todos los paquetes y a 1 m aún da +18 %.
- **Núcleo de coma fija para igualar máquinas:** +20–50 % **E** sobre un pico sin margen.
- **Asentamiento solo no explícito:** 0,61 s, pero retiene un 12–19 % menos en las depresiones desconectadas.
- **Obstáculo por bits (muro infinito):** lo rechaza la regla 10 de edificios; no medido.

### Punto crítico: el agua en GPU y `src/Simulation` sin Godot
#### A1 (recomendada): interfaz en Simulation, gemela en Simulation, GPU en un ensamblado adaptador nuevo
- Descripción: la de D13. El adaptador es una biblioteca aparte que referencia Godot y `Simulation`.
- Pros: la regla de `CLAUDE.md` se cumple al pie de la letra; `src/Game` sigue siendo solo presentación; la dependencia es explícita y se puede comprobar con un test; SimCli y /soak-test corren sin Godot; el mismo patrón sirve si otro sistema necesita la GPU.
- Contras: un ensamblado y una carpeta nuevos (hay que aprobarlos); una biblioteca que referencia GodotSharp sin ser el proyecto de Godot está sin probar; el juego y las pruebas ejecutan solvers distintos, iguales solo dentro de la tolerancia.

#### A2: lo mismo, con el solver de GPU dentro de `src/Game`
- Pros: sin ensamblado nuevo; los sombreadores son recursos normales del proyecto de Godot.
- Contras: `src/Game` deja de ser «solo presentación»: guardaría la copia de trabajo de un estado de la simulación. Pide cambiar la redacción de `CLAUDE.md`.
- Por qué no se recomienda: desdibuja la frontera que más protege el proyecto. Es la salida si A1 falla al probarla.

#### B: excepción a la regla — `src/Simulation` usa el `RenderingDevice`
- Pros: lo más directo; un solo sitio para el agua.
- Contras: rompe una regla no negociable; SimCli, los tests y el soak necesitarían Godot, que sin ventana no ofrece el dispositivo de render; abre la puerta a más excepciones.
- Por qué no se recomienda: contradice `CLAUDE.md` sin ganar nada frente a A1.

#### C: GPU sin Godot — una biblioteca de Vulkan o de cómputo en C# dentro de Simulation
- Pros: `Simulation` sigue sin Godot y sería dueña del cálculo.
- Contras: dependencia nueva; un segundo dispositivo de GPU al lado del de Godot. En S-4, la variante con dispositivo local dio 9,7x y bloqueó la CPU, frente al dispositivo principal, que comparte el fotograma sin esperas. La vista necesitaría copiar la lámina. Sin medir con esa biblioteca.
- Por qué no se recomienda: el spike midió que compartir el dispositivo del render es lo que hace caber el pico.

#### D: el agua entera en `src/Game`
- Contras: el agua es regla de juego (inunda, riega, corta caminos). Fuera de la simulación no habría tests, soak ni determinismo.
- Por qué no se recomienda: contradice la arquitectura.

## Consecuencias
### Positivas
- El método más fiel y el único medido con reloj y con el render a la vez. Todas las obras finas funcionan a 2 m sin trucos.
- Complejidad baja: el prototipo de GPU existe y la gemela también.
- Balance exacto y resultado independiente de la velocidad, de los fps y del reparto en fotogramas.
- Los obstáculos cuestan ~0 (≤ 0,1 ms con hasta 10 000 celdas) y son exactos.
- P4 queda disponible como mejora posterior.

### Negativas (costes aceptados)
- **La tormenta fuerte no cabe:** 0,28x con el 100 % de escorrentía. Con D6 hay 60 fps y el mundo va a ~0,25–0,4x: 2 h de mundo duran ~18 s reales, frente a ~2 s a 10x (**E**).
- **Margen nulo en el pico** en la máquina de referencia (3,1–4,1 ms). En la GPU mínima, por debajo de 10x (RTX 3060 ~8–12x, RX 6600 ~5,5–8x, **E**): se pierde tiempo real en las crecidas.
- **Sin GPU con compute no se juega.**
- **Los demás sistemas ven el agua con R pasos de retardo.** En la tormenta, R = 3 sube el pico de la primera cara un 4,9 % frente a la 2D de 2 m, en el límite del criterio.
- **El juego y las pruebas no dan el mismo hash:** G y la gemela coinciden dentro de la tolerancia, no bit a bit. Una repetición solo es exacta en la misma máquina y con el mismo solver.
- **La tormenta de golpe queda fuera** con α = 0,85 (error del pico 11,0 %): `clima` tiene que repartir siempre la lluvia.
- **Meandro cerrado** poco fiel. **Mapa de 8 km** lento.
- Las depresiones desconectadas solo se llenan al generar si los días de G incluyen lluvia.

## Riesgos
- Determinismo y funcionamiento entre fabricantes de GPU sin medir. No se mide antes de aprobar: la máquina de referencia es solo este portátil (decisión del usuario S10) y la tolerancia ya está admitida.
- El reparto en fotogramas: medido en S-9, mismo hash y balance 0 en 12 pasadas, 60 fps (p95 ≤ 16,9 ms).
- Con obstáculos, G y la gemela bajan a IoU 0,95 con α = 0,85, causa sin aislar (S-9 y diagnóstico agua-obstaculos): con el obstáculo activo la IoU es 0,9998; la caída aparece solo en el transitorio tras retirarlo, y coincide con 69 pasos de subpasos distintos (sospecha: el máximo que fija los subpasos se desfasa tras editar la cota). Se aísla en la primera historia del agua, al reescribir la gemela con TDD.
- El reloj de la GPU cambia con la carga (1080–2475 MHz) y mueve el coste hasta un 30 % → todo presupuesto en ms fija la carga a la que se mide (ADR de tiempo y presupuesto).
- Tirones de ~450 ms del sistema, ajenos al juego: se aceptan en la máquina de referencia (S10).
- La gemela es lenta (0,23x en el pico): un /soak-test largo a 4 km puede durar horas (**E**, cuenta propia) → ver preguntas abiertas.
- Los días de G del asentamiento no caben en 60 s con la gemela → el objetivo de 60 s se aplica al juego, no a SimCli.
- Las láminas finas cerca del umbral amplifican la diferencia entre `pow` (GPU) y `Cbrt` (CPU) → las pruebas de equivalencia comparan con tolerancia y vigilan la bajada.
- La biblioteca adaptadora con GodotSharp puede no ser viable → A2 como salida.
- El canal de cara en diagonal no corrige el largo de la zanja en las celdas de esquina (retraso de hasta 9 min con 1 m) → medirlo con la especificación de obras hidráulicas.

## Rendimiento
- GPU (medido, 4 km, α = 0,7 salvo indicación): estiaje 0,96 ms; primavera 2,8–3,9 ms; pico 3,1–4,1 ms (3,69 con α = 0,85); tormenta 126 / 79 / 32,5 ms por paso con α = 0,85. El pico es ~70 % cálculo y ~30 % despachos.
- Fotograma completo en el pico: 4,7–6,1 ms de GPU con escena ligera y 8,5 ms con escena pesada, de 16,7.
- CPU del juego: planificar subpasos y preparar entradas; sin esperas con R = 3.
- Gemela (16 hilos, presupuesto de 250 ms/s): 1,0x / 0,27x / 0,23x; tormenta 0,01–0,05x.
- Memoria: la lámina completa son 16 MB a 4 km. Memoria de GPU del solver: ~130–160 MB a 4 km y ~4 veces más a 8 km (**E**, cuenta propia; `agua-nucleo.md` §2).
- Carga: asentamiento no explícito 0,61 s; un día de G en estiaje ~1,4 s (**E**).
- Guardado: lámina y caudales por cara, ~48 MB sin comprimir a 4 km (**E**, cuenta propia). El formato es del ADR de guardado.

## Determinismo y mods
- Misma semilla, mismos comandos, misma máquina y mismo solver → mismo hash, a cualquier velocidad y con cualquier reparto en fotogramas.
- Entre máquinas, y entre GPU y gemela: tolerancia (volumen ≤ 1,5e-7 e IoU ≥ 0,998 medidos entre G y la gemela).
- El agua no usa números aleatorios dentro del solver. Si hidrología necesita su flujo aleatorio (TR-agua-007), vive en la simulación y entra por `WaterStepInput`.
- Mods: no acceden al solver ni al adaptador. Un mod de código actúa con comandos; uno de datos cambia parámetros, y el guardado registra los mods y sus versiones.

## Migración
No hay código en `src/`. Los prototipos de los spikes son desechables: el núcleo y la gemela se reescriben con TDD a partir de `agua-nucleo.md`, usando los prototipos como referencia de resultados.

## Criterios de validación
- La gemela cumple la fidelidad: hidrograma con IoU ≥ 0,9 y pico ≤ 5 % frente a la 2D de 0,5 m; tormenta repartida en 1 y 3 h con pico ≤ 5 % frente a la 2D de 2 m.
- Balance exactamente 0 en todos los escenarios, con ediciones de cota, lluvia, extracciones y canales.
- GPU frente a gemela dentro de la tolerancia (usuario, 2026-11-29): IoU ≥ 0,997 en hidrograma y lluvia; IoU ≥ 0,99 con obstáculo activo; el transitorio tras retirar un obstáculo se informa aparte, sin umbral, hasta aislar su causa. Canales: misma tolerancia que el hidrograma.
- Mismo hash: con y sin render, con 1 y con N fotogramas por paso, antes y después de guardar y cargar, y con 1–16 hilos en la gemela.
- Mediana del pico ≤ 4 ms de GPU en la máquina de referencia con el render; 60 fps durante la tormenta de diseño.
- /soak-test con semilla fija sin regresiones del hash de la gemela.

## Revisión de esta sesión
Sin subagentes (regla de ahorro de la sesión). Revisión propia:
- **Godot y C#:** la interfaz no expone tipos de Godot; las API del adaptador son las de los prototipos medidos. Sin verificar con Context7. Falta probar la biblioteca adaptadora (A1).
- **Arquitectura:** cumple `src/Simulation` sin Godot y `data/`. Pide una carpeta y un ensamblado nuevos, que `CLAUDE.md` obliga a preguntar.
- **Sincronía con las especificaciones:** NOT ASSESSED. Solo se leyó «Pendiente de arquitectura» de hidrología; los nombres de las interfaces son nuevos y no se compararon con las demás especificaciones.
- Conviene pasar el ADR por `technical-director` y `godot-csharp-specialist` antes de aprobarlo, y `/architecture-review` en otra sesión.

## Preguntas abiertas
1. Cerrada (usuario, 2026-11-29): A1.
2. Cerrada (usuario, 2026-11-29): `src/WaterGpu`, ensamblado `TheGrass.WaterGpu`.
3. Cerrada (usuario, 2026-11-29): sí, D16.
4. **[PREGUNTA]** (el usuario aceptó la recomendada, pero no la hay: se decide al medir la gemela reescrita) /soak-test largo con la gemela a 4 km: puede durar horas. Opciones: soak con mapa menor; soak corto con la gemela y largo con la GPU en una máquina con ventana; aceptar la duración. Sin recomendación hasta medir la gemela reescrita.
5. **[PREGUNTA: aplicada la recomendada]** Extracciones mayores que el agua disponible: el núcleo recorta a lo que hay y la cantidad real vuelve con el resumen, R pasos después. Hay que contrastarlo con la regla 12 de hidrología (saldo de agua retirada), que esta sesión no leyó.
6. **[PREGUNTA]** Días de G en el asentamiento y si llevan lluvia: sin medir (horas). Valor en datos; la validación comprueba los 60 s. Se fija al implementar el asentamiento, midiendo.
7. Cerrada: no se mide en otras máquinas (S10, solo este portátil).
8. Cerrada (usuario, 2026-11-29): tolerancia por escenario en «Criterios de validación»; la causa del transitorio se aísla en la primera historia del agua.
9. Fuera de este ADR: formato de la altura (TR-terra-005), contrato con la vista (TR-agua-006), bandas de caminos y cadencias (TR-agua-005), formato del guardado (TR-agua-008), humedad y acuífero (parte de TR-agua-009; dirección del usuario, 2026-11-29: la opción más optimizada, previsiblemente en la GPU junto al agua, a confirmar en su ADR), fenómenos lentos (síntesis §4, decisión 12).

## Notas posteriores
- **2026-11-30 (conflicto C1, admin; sin cambiar ninguna decisión ni texto anterior).** La numeración de fases del agua de este ADR («fase 4» para el agua, «fase 5» para la instantánea) se reinterpreta según ADR-0002: el agua es un proceso por paso de la fase 2 de `partida/tiempo`, dividida en subfases (entradas, agua, publicación). En `partida/tiempo` la fase 4 son los suscriptores externos y la 5 el reloj y el clima. Fuente: `docs/20-arquitectura/vision-general.md`, conflicto C1.
- **2026-12-01 (decisión del usuario, admin; sin cambiar ninguna decisión ni texto anterior).** R pasa de 3 a 8 pasos (D5 y las menciones de «R = 3»). Es un parámetro técnico en `data/`, no de diseño, y no cambia el método (lectura asíncrona con retardo fijo). Motivo: con el render en el dispositivo principal, R = 3 pierde un 25 % del tiempo real a 50x; R = 8, un 0,07 %. Fuente: `docs/30-investigacion/spike-humedad-acuifero-b.md` (SP-7b). Efecto: los demás sistemas ven el agua con 8 pasos de retardo; el efecto sobre el pico de la tormenta (4,9 % con R = 3) se revalida en la primera historia del agua.
- **2026-12-02 (revisión de arquitectura, conflicto 1; decisión del usuario, admin; sin cambiar ninguna decisión ni texto anterior).** El caudal por cara del estado del agua (`flow`, `float32`; D13, D16 y `agua-nucleo.md` §2) es la **única exención** a la prohibición de `float` en `Simulation` de ADR-0004: vale solo como almacén del estado del agua, y el test de arquitectura la admite por lista nominal y cerrada de tipos. La gemela calcula en `double` con `DetMath` y redondea al guardar. Ver la nota de la misma fecha en ADR-0004.
- **2026-12-02 (revisión de arquitectura, conflicto 2; decisión del usuario, admin).** Redacción única del alcance del hash, que precisa D11 sin cambiarla: (1) con `CpuWaterSolver` (la gemela), el objetivo es el **mismo hash en todos los equipos** para toda la partida, pendiente de medir (P11 de ADR-0002); (2) con el solver de GPU, el mismo hash solo **en la misma máquina y con el mismo solver durante toda la partida**; entre máquinas y entre GPU y gemela sigue la tolerancia de D11; (3) SimCli y los tests usan el solver de CPU.
- **2026-12-02 (revisión de arquitectura, texto residual; admin).** Donde «Compatibilidad con el motor» dice «Sin verificar con Context7 en esta sesión»: las APIs del adaptador se verificaron con Context7 el 2026-12-02 en la revisión de arquitectura (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`, «Motor y C#»), con tres salvedades: M1, el `RenderingDevice` principal puede exigir `RenderingServer.CallOnRenderThread` según el modelo de hilos de render, cuyo valor por defecto en 4.7.2 está sin verificar; M2, el hilo en que llega la retrollamada de `BufferGetDataAsync` no está documentado y el tamaño del búfer de transferencia es un ajuste de proyecto por fijar y medir; M3, los sombreadores de cómputo exigen Forward+ o Mobile (confirmado) y el driver por defecto en Windows está sin verificar: conviene fijarlo en el proyecto.
- **2026-12-03 (admin, propagación de ADR-0023, aprobado el 2026-12-03; sin cambiar ninguna decisión ni texto anterior).** El hietograma de la tormenta (D6) llega al núcleo desde `mundo/clima` como **fracción acumulada entera en Q16**: en la subfase 2a, `agua.entradas` pide la lluvia del paso k y recibe la lámina total, la fracción antes y después del paso y la marca de primer paso. La forma (pesos en `data/`, uniforme en el MVP), el paso de inicio y la duración en minutos enteros son de clima (ADR-0023 D7).
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** La exención de `float32` de la nota del 2026-12-02 (conflicto 1) se **amplía** al **caudal de canal** y al **caudal del enlace de conducto** (ADR-0020 D9, pregunta 5), solo como almacén del estado del agua y **dentro de los tipos ya exentos** (`WaterState`), sin tipos nuevos en la lista nominal. Los dos entran en el hash por sus bits y en el guardado (D16). La gemela calcula en `double` con `DetMath` y redondea al guardar.
- **2026-12-04 (admin, decisión del usuario; spikes S-7f y S-7g; sin cambiar el texto anterior).** El núcleo local-inercial tiene dos inestabilidades en agua quieta y honda. Se adopta el remedio validado en S-7g (PARCIAL, una sola máquina).
  1. **Courant 2D:** el planificador de superficie usa `α_sup = α · factor_cfl_2d` (`factor_cfl_2d` = **0,8**, en `data/`; α sigue en 0,85). El del canal (cadena 1D) no cambia.
  2. **Ciclo límite:** los movimientos enteros con resto sostienen una oscilación que vacía depósitos, charcos y vaguadas. El caudal **de superficie** lleva la difusión θ de de Almeida et al. (2012), con `theta_difusion` = **0,9** en `data/` y numerador `θ·q + (1 − θ)·(q_ant + q_sig)/2 − g·h·Δt·S` (caudales viejos de las caras vecinas en la misma dirección; en el borde, el propio). Se aplica en todas las caras de superficie mojadas, sin lámina mínima (`th_h` no se usa), y no en el canal.
  - Balance 0 y mismo hash (gemela con 1 y N hilos; GPU entre pasadas, 8 km incluido).
  - **Coste aceptado:** +13 a +24 % de subpasos donde manda el agua de superficie (S-7f; S-7g mide +22 a +29 % en la tormenta y el hidrograma de S-4) y +4,4 % por subpaso con 2.000 acequias a 4 km (S-7f); a 8 km θ no encarece el subpaso (−0,8 a −4,5 %), así que **cada paso cuesta +17 a +28 %** (S-7g).
  - **Validación:** la tormenta de S-4 (20 mm en un paso) se valida frente a la **2D de 0,5 m en coma flotante**, con la IoU y el volumen como criterio y el pico como dato, **no** frente a la gemela de 2 m con enteros (`int` de S-4), que pierde el 57 % del agua por ese ciclo límite. Con el remedio: IoU 0,93 a 1 h y volumen −11 % (sin remedio, −56 %). [PREGUNTA] Las tormentas repartidas en 1 y 3 h de «Criterios de validación» (pico ≤ 5 % frente a la 2D de 2 m) no se midieron con el remedio (S-7g): falta decidir si pasan también a la referencia de 0,5 m.
  - **Hidrograma:** pico y llegada no cambian; se acepta la **IoU 0,86 en la meseta** (el criterio era ≥ 0,9); tras la recesión mejora de 0,43 a 0,78.
- **2026-12-04 (admin, decisión del usuario; sin cambiar el texto anterior).** Responde a la [PREGUNTA] de la nota anterior: las tormentas repartidas en 1 y 3 h **se dejan frente a la 2D de 2 m** («Criterios de validación», pico ≤ 5 %) y la referencia se revisa al programar el agua, cuando se midan con el remedio.
- **2026-12-07 (admin, decisiones del usuario R3 y R6 tras SP-8; sin cambiar ninguna decisión ni texto anterior).** (1) El portátil (i7-13700HX, RTX 4070 Laptop) es la máquina de referencia **provisional** (R3): los presupuestos con sus cifras quedan provisionales hasta tener otro equipo. (2) SP-8 (`docs/30-investigacion/spike-render.md`) midió que **el agua decide la GPU mínima**: con el render greybox (≈ 1,2 ms) sumado a las cifras de SP-7b y de este ADR, el agua es el 83 % de la GPU con lluvia y el 91 % en tormenta, y la escalera de degradación del render solo ahorra 0,24 ms (el solver no se ejecutó en el mismo fotograma: se sumó). (3) R6 sustituye a la estimación «gama media de unos 4 años»: la GPU mínima será menor que la estimada por SP-8 (≥ 0,75 veces la RTX 4070 Laptop) y se aceptan 30 fps en ella; el modelo concreto está sin fijar (ADR-0017 P13, borrador).
- **2026-12-07 (admin; sin cambiar el texto anterior).** ADR-0017 está **aprobado** (2026-12-07) y la GPU mínima queda fijada por R10: nivel de una GTX 1660 (≈ 0,45 veces la RTX 4070 Laptop) con ≥ 30 fps en todo; estimación por proporción publicada, sin medir (ADR-0017 D11).
- **2026-12-07 (admin; ADR-0017 D12 y P14, aprobado el 2026-12-07; sin cambiar el texto anterior).** El resumen por trozo (`WaterChunkSummary`, D5) lleva además la **cota máxima de la superficie del agua del trozo**, en entero de 0,1 mm como el resto del resumen. Hasta ahora solo llevaba la lámina máxima (`maxDepth`, `agua-nucleo.md` §2), que no da la cota de superficie. La publicación la entrega a la cámara como columna de forma A (nota de la misma fecha en ADR-0010).
- **2026-12-07 (admin; `revision-arquitectura-2026-12-07.md`, H1, y decisión del usuario R16; sin cambiar ninguna decisión ni texto anterior).** El presupuesto del agua por fotograma (D14: 4 ms, 10 en tormenta) **escala con el fps objetivo del equipo**, y se acepta que el agua vaya más lenta en equipos débiles. Cuánto se define en la primera historia de agua, con una tabla de velocidad del agua por escalón de GPU (nota de la misma fecha en ADR-0017 D11). Donde «Negativas» llama GPU mínima a la RTX 3060 / RX 6600: desde R10 es la recomendada, y la mínima es del nivel de una GTX 1660.
- **2026-12-12 (admin, decisión del usuario D12; historia hidrología 031; sin cambiar el texto anterior).** `factor_cfl_2d` (`cfl_surface_factor`) pasa de 0,8 a **0,7**. Con la difusión θ = 0,9, el límite de Courant en 2D es √(θ/2) = 0,671 y α_sup = 0,85 × 0,8 = 0,68 lo superaba: una lámina irregular en llano no se calmaba en mapas de 32 × 32 celdas o más. Con 0,7, α_sup = 0,595. Coste: +13 a +15 % de subpasos frente al 0,8 en todas las profundidades; el coste de cada subpaso no cambia. Las cifras de coste y de validación de la nota del 2026-12-04 se midieron con 0,8.
- **2026-12-14 (admin, decisión del usuario D71; historia hidrología 029e; sin cambiar el texto anterior).** Sin tarjeta gráfica capaz de calcular el agua, el juego **arranca y avisa** (en principio), en lugar de no poder jugarse (D2 y, en «Negativas», «Sin GPU con compute no se juega»). [PREGUNTA] Cuál es el requisito mínimo de tarjeta gráfica. [PREGUNTA] Con qué solver sigue la partida tras el aviso. Fuente: `production/informes/decisiones-2026-12-12.md`, D71.
- **2026-12-14 (admin, decisión del usuario D80; historia hidrología 029e; sin cambiar el texto anterior).** Responde a la segunda [PREGUNTA] de la nota anterior: sin tarjeta gráfica capaz, el juego **arranca, avisa y calcula el agua con el procesador** (la gemela en CPU de D10 y D13). Esto contradice D2 («GPU obligatoria», «El juego exige una GPU con compute»), que decía negarse, y la consecuencia «Sin GPU con compute no se juega»; también lo que dice de la GPU el requisito TR-agua-014. D2 sigue describiendo el camino normal. Coste conocido: el agua en CPU es mucho más lenta que en GPU (0,23x en el pico, «Alternativas»; D90 pide perfilar y optimizar la gemela), así que en ese equipo se pierde tiempo real; los resultados quedan dentro de la tolerancia GPU–gemela de «Determinismo y mods». La primera [PREGUNTA] (requisito mínimo de tarjeta gráfica) sigue abierta. Fuente: `production/informes/decisiones-2026-12-12.md`, D80.
- **2026-12-29 (admin, con permiso del usuario; `docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md`; sin cambiar el texto anterior).** En D7, donde dice acequias «de 0,5–1 m», léase **de 0,2–1 m de ancho y de hondo**, elegidos por el jugador. La forma (canal en las caras, sin bajar la celda) no cambia. El detalle está en la nota de la misma fecha de ADR-0020. Por debajo de 0,5 m no hay medida todavía: la hace la historia 034 de obras hidráulicas, y si 0,2 m falla, el mínimo sube a 0,3 m tras preguntar al usuario.
