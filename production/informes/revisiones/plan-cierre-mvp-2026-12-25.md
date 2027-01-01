# Plan para cerrar las historias `Implementada` del MVP (2026-12-25)

Sesión `r772-plan-cierre`, contra `main` en `d886375b`. Solo lectura: sin `dotnet`, sin partida y sin subagentes. Los archivo:línea son de ese commit.

## Resumen
| Grupo | Historias |
|---|---|
| A. Cerrables ya | 33 (2 de ellas, tras medir el punto del día 1; 3 son de fuera del MVP) |
| B. Solo falta el usuario o una medida | 21 |
| C. Necesitan arreglo antes | 33 |
| **Total `Implementada`** | **87** |

- **El recuento oficial (70) se queda corto.** `cerrar-lote.ps1:88` y `contar-historias.ps1:18` no ven 17 fichas cuya línea de estado empieza por «Épica». Esas 17 pasan `comprobar-historia.ps1`, pero el script no las puede cerrar hasta arreglarlo (T0).
- **Filtro sin modelo:** las 70 que ve `cerrar-lote.ps1` salen completas. La batería del 2026-12-25 (PASS, `f39cc591`) sigue al día.
- **«Completa» no quiere decir sin errores:** los scripts no miran los criterios sin marcar ni los hallazgos abiertos.

**Regla aplicada:** un error abierto en lo que hace la historia impide cerrarla. Una deuda con historia `Lista` o disparador concreto no la impide (criterio del usuario del 2026-12-24). Por eso TD-497 (partir el evaluador, herramientas 090), TD-467 (075) y TD-481 (076) no bloquean por sí solas.

## A. Cerrables ya (sin captura ni arreglo)
Falta el sí del usuario a esta lista. Las que llevan * no las ve el script: van tras T0.

| Épica | Historias |
|---|---|
| herramientas-de-trazado (20) | 036*, 042, 043, 044, 050, 057*, 061, 065a, 065b, 071, 072, 073, 086, 087, 087a, 088a, 088b0, 088b2, 088d0, 093 |
| caminos (1) | 030* |
| render (3) | 023b-0, 037-3, 038* |
| terraformación (2) | 043*, 044* |
| hidrología (1) | 049* |
| publicación a la vista (1) | 018 |
| fuera del MVP: guardar y cargar (3) | hidrología 048*, montaje 036*, rejilla 013 |
| **caminos, con condición (2)** | 033*, 036*: su ficha deja el soak a la principal y no hay registro. Basta el punto del día 1 a las 12:00 (`b8dd4e089ab7259d`) si el hash no cambia |

- **065b:** el usuario ya revisó su captura el 2026-12-21 (`caminosmal5.png`); la línea de estado aún dice «pendiente».
- **Fichas por limpiar al cerrar:** muchas tienen criterios cumplidos sin marcar (033, 036, 066, 088a, 088b0, 044).

## B. Solo falta que el usuario mire o pruebe, o una medida
### B1. Ya las vio y dijo «todo bien»: solo falta un sí con la lista delante
- herramientas **045** y **082** (`decisiones-2026-12-23-capturas.md`).
- render **028b-2**: colores aceptados el 20 y el 22 de diciembre. Falta aceptar que CA-3 y CA-4 no se pueden capturar. La línea oscura del borde se mira en B4.

### B2. Una partida de caminos (unos minutos, con el reloj en marcha)
| Historia | Qué mirar |
|---|---|
| 017a | La barra de abajo no tapa nada; la herramienta elegida se ve pulsada; «Plano pendiente» lleva icono y texto |
| 018a-2 | Azul liso, rojo con aspas y gris con puntos, cada uno con su texto |
| 018b-2c | Con «Descartar» abierto, ni Espacio, ni 1-5, ni WASD, ni el borde de la pantalla hacen nada; Esc lo cierra |
| 027b | Con el puntero sobre el reloj, la rueda sigue haciendo zoom |
| 040, 070 | Zigzag, cruce y T con rama curva: sin puntas, huecos ni muescas; igual en el plano y construido |
| 067 | Ochos, lazos con cuerdas y rejilla: no desaparece ningún trozo |
| 062, 059 | Camino de más de 600 m con clics rápidos: sin tirones ni parpadeo |
| 094, 095, 107 | Salir con Esc: no queda plano. Abrir Terreno: el plano de caminos se ve tenue y «pendiente». Colores como antes |

- **059, además, una decisión:** CA-3 (2 ms por clic) se cumple con la máquina libre y no con carga. Recomendado: aceptarlo y dejar el coste a la 076.

### B3. Agua (1)
- render **040**: borde de entrada y de salida del río, de cerca, de lejos y a ras de suelo: el agua no sale del terreno.

### B4. Medidas en reposo (sin ninguna otra sesión compilando) y sus capturas
| Historia | Qué falta |
|---|---|
| render 031, 035, 037-1, 037-2 | Una pasada de la sonda del valle. Con carga ya cumplen los 2 ms (p99 1,09 ms con color); 037-2 pide además la vista lejana sin blanco |
| render 036 | La misma medida, y mirar de lejos un pico de +200 m: que no se recorte |

- **Límite de la medida de la 037-2:** la sonda no mide la cadencia real de los mipmaps, porque la bomba del valle los refresca antes (`ValleyFrameProbe.cs:286`). No hay ficha; recomendado: aceptarlo por escrito al medir.

## C. Necesitan arreglo
### Tandas, en orden
| Tanda | Historia que la recoge | Error, comprobado en el código | Desbloquea | Archivos |
|---|---|---|---|---|
| T0 | **sin ficha** (la principal) | El cierre no ve ni sabe reescribir 17 fichas (`cerrar-lote.ps1:88,111`, `contar-historias.ps1:18`) | Todas las * | 2 scripts |
| T1 | herramientas 055 | Enter pulsa el botón enfocado: no está entre las teclas filtradas (`GodotInputAdapter.cs:134-135`) | 018a-1, 081a | 2 |
| T2 | herramientas 105 → 104 | Se envía una zanja distinta de la vista (`TerrainPlanController.cs:349-351`); región vieja al devolver un plano (`RoadToolFeed.cs:95-104`); talud ancho sin capturar (`RoadPlanController.cs:204-220`) | 018b-1b, 018b-2a, 018b-2b-1, 018b-2b-2, 093b | 4, luego 1 |
| T3 | render 023b-2 (en marcha, r770) → 023c | Lo construido no se ve: el sombreador de `main` no tiene caminos | 023b-1 (coste por tesela) | 5, luego 4 |
| T4 | herramientas 068 → 084 → 068b | Tira invertida con dos quiebros cerrados (admitida en `RoadPlanPiecesTests.cs:633-636`); clic suave sin sitio para su curva (`StraightStroke.cs:71`, TD-529) | 038; 039, 058, 077 | 1-2, 2, 5 |
| T5 | herramientas 074 | Los extremos que se unen entre sí no comparten parada (`SectionEnds.cs:151,181`, TD-531) | 069 | 4 |
| T6 | herramientas 079b-3 → 079b → 079 | Anillo con curvas rechazado (`RoadPlanTopology.cs:189-199`); solape falso junto a un cruce | 066, 077 | 2, 2, 4 |
| T7 | herramientas 083 (**Borrador**) | Unirse por fuera a donde empieza una curva da solape; test en `Skip` (`CurveNodeCrossTests.Network.cs:188`) | 078 (tras T6) | por contar |
| T8 | herramientas 056 → 076 (**Borrador**) | El fantasma pasa del presupuesto (2,8-2,9 ms, medido en la 046a) | 046, 046b | 056 por contar; 5 |
| T9 | hidrología 052 → 053 → 054 | Si la GPU falla al empezar un paso, ya ha tomado agua (`GpuWaterSolver.cs:157-161`); avisos que se tragan (TD-426) | obras 002; hidrología 050* | 2, 3, 1-2 |
| T10 | terraformación 050 → 050b → 045b | El muro oblicuo no mide lo que la línea dibujada (`Walls.cs:362`); carga de muros sin validar | 045* | 2, 5, 4-6 |
| T11 | caminos 032 | Se puede dividir un camino pegado a un nodo ajeno (`EditRoadHandlers.cs:297-306`) | caminos 031* | 3 |
| T12 | render 041 | El faldón se crea una sola vez (`ValleyView.cs:211-217`) | 020a | 2 |
| T13 | herramientas 091, 098 (luego 096, 099 a 101) | La zanja usa el espaciado de los caminos (`ValleyView.cs:150`) y se dibuja en escalera | 088b, 088b3, 088c | 4 y 4 |
| T14 | herramientas 106 (**Bloqueada**; r747 ya integrada, espera a la 105) | Sigue el hilo compartido por defecto (`PlanMarkModel.cs:63`, `ThreadPreviewExecutor.cs:279`) | 063 | 4 |
| T15 | render 039b | La línea de visión sigue más allá del borde, a pasos fijos (`LineOfSight.cs:45`) | 039* | 3 |
| T16 | **sin ficha** | El cursor nunca encuentra la superficie del agua (`WaterCeilingMirror.cs:39` devuelve siempre nulo; CA-H026-10) | 026, 038b* | por contar |
| T17 | **sin ficha** (S) | Lista de subherramientas repetida (`ToolPanel.cs:66-70`, `ToolSelector.cs:39`) y parámetro que siempre vale `true` (`ToolSelector.cs:123`) | 017b, 081b | 3 |
| T18 | **sin ficha** | La ladera del arnés visual está sin confirmar (`escenarios.jsonc:109`) y no se afirman clases; con la publicación 018 ya se puede | 064 | 0 de producción |
| T19 | **sin ficha** (documento, con el usuario) | La regla 9 y CA-94a llevan la piedra al acopio más cercano; el código la deja en el de su reserva | terraformación 042* | especificación |

Tras su arreglo, siguen pidiendo captura del usuario: 017b (panel con datos), 018a-1, 018b-1b, 018b-2a, 018b-2b-2, 020a, 026 (y su medida de GPU), 046b (y su medida), 064, 081a, 081b y 088c (agua entrando en la zanja, y su medida).

### Qué puede ir a la vez (máximo dos compilando)
| Oleada | Sesión 1 | Sesión 2 |
|---|---|---|
| 1 | T2 (105, 104) | T5 (074) |
| 2 | T1 (055) y T17 | T4 (068, 084 y 068b) |
| 3 | T3 (acabar r770, luego 023c) | T6 (079b-3, 079b, 079), en la rama r691 |
| 4 | T12 y T13, en serie | T9 (052, 053, 054) |
| 5 | T14 y T15 | T10, después T11 |
| 6 | T16 | T8, después T7 |

- **T0, T18 y T19** no comparten archivos de producción con nadie: van cuando convenga.
- **En serie por `ValleyView.cs`:** T3, T12 y T13. Hoy lo tiene reclamado r770.
- **En serie por `RoadPlanController.cs`:** T2, T6 (079) y T14. **Por `SectionEnds.cs`:** T5 y T6. **Por `StraightStroke.cs`:** T4 y T8.
- **`RoadPlanEvaluator.cs` lo tiene reclamado r691.** Si la 068 lo necesita, T4 espera a T6.
- **079b:** ya no espera decisión (la unión sigue la curva, 2026-12-24), pero su ficha nueva y la 079b-3 solo están en `sesion/r691-079b`.

## D. Historias antiguas sin revisión independiente
**Ninguna.** Las 87 tienen una. Las anteriores a la norma están en estos informes de `production/informes/revisiones/`:
- 017a, 017b, 027b y 036 de herramientas: `2026-12-19-herramientas-revision-independiente.md`.
- 018a-1: `retro-interfaz-2026-12-20.md:63` (con defectos: es T1).
- render 028b-2, 031, 035, 037-1 y 037-2: `2026-12-19-render-subida-revision-independiente.md`.
- El resto tiene su `previa-*`, todas APROBADA y con 0 abiertos.

## Para la principal
- **Registro atrasado:** `hallazgos-abiertos.md` da por abiertos hallazgos que su previa ya cerró: los de la 039 (r458), 040 (r473), 057, 059 y el 14 de r322 (teclado con el diálogo, hoy en `DialogInputGuard.cs`).
- **Fichas por escribir:** T16, T17 y T18. Por contar o completar: 056, 076 y 083.
- `[PREGUNTA: aplicada la recomendada]` Los errores que solo se notan en casos raros (T9, T11, T15) también impiden cerrar, porque el usuario pidió cerrar sin errores. Si los acepta con su historia `Lista`, pasan a cerrables 039, hidrología 050, obras 002 y caminos 031.
- **Lo que no he comprobado:** ningún error se ha reproducido ejecutando; están leídos en el código o en su ficha.
