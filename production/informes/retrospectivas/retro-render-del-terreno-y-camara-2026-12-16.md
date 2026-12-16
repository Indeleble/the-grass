## Retrospectiva: render del terreno y cámara

Periodo: 2026-12-11 a 2026-12-16 · Generada: 2026-12-16 (sesión r213-retro-render) · Veredicto: **COMPLETE**

La épica **no está cerrada**: esta retrospectiva cubre el tramo hasta el cierre en lote del 2026-12-16.

Datos: épica ENCONTRADA · 28 fichas ENCONTRADAS · evidencias y revisiones ENCONTRADAS en las fichas · `git log` ENCONTRADO · baterías ENCONTRADAS (`production/informes/baterias/`) · retrospectivas anteriores AUSENTES (tendencia NOT ASSESSED). El /scope-check del 2026-12-16 se cita como dato dado; no se ha recalculado.

### Cifras

| Métrica | Plan | Real | Diferencia |
|---|---|---|---|
| Historias | 21 | 28 | +7, +33 % (/scope-check: FAIL) |
| Hechas | 28 | 21 | faltan 7 |
| Implementadas sin cerrar | — | 2 (016, 017) | ambas con revisión CHANGES REQUIRED |
| Listas | — | 4 (019, 020, 022, 023) | |
| Bloqueadas | — | 1 (026) | espera a la 019 y a un permiso |
| Añadidas a mitad | — | caminos 022-023 (D116, 2026-12-14), agua 024-026 (D123, 2026-12-15), además de las particiones 006a/006b y 015a/015b | |
| Divididas / descartadas | — | 2 (006, 015) / ninguna vista | |
| Cerradas con comprobación visual DEFERRED a la 019 | 0 | 12 | 007-014, 018, 021, 024, 025 |
| Bugs abiertos/cerrados | — | NOT ASSESSED — SIN DATOS | no hay informes en `production/informes/bugs/`; los defectos se ven en revisiones y commits `fix` |
| Commits | — | unos 3 por historia de lógica (test, feat, docs); la cola de 016-017 necesitó además 6 o más commits de arreglo y de tests (D125 y subida) | sin total exacto: los prefijos de commit no son uniformes |

### Cumplimiento del flujo

TDD comprobado por orden de commits en `main`. «DEFERRED» = cerrada con la comprobación visual aplazada a la 019.

| Historia | Test antes que la implementación | /revisar-codigo | /soak-test (si tocó la simulación) | Captura (si tocó lo visible) | ≤ 6 archivos |
|---|---|---|---|---|---|
| 001 | Sí (61828b85 → d899582c) | Sí | Tocó; **aplazado**, sin línea base (decisión 2026-12-04) | N/A | Sí (1) |
| 002-005 | Sí, las cuatro | Sí | N/A | N/A | Sí (1 cada una) |
| 006a, 015b | Sí (2565fd7c → 3ff0b8dd; 1fc1e2cc → c0791274) | Sí (bb3d478d, a posteriori) | N/A | N/A | Sin recuento propio |
| 006b, 015a | Sí (6caf1d03 → 2fefa70a; 5ff44feb → af6c74e2) | Sí (bb3d478d, a posteriori) | N/A | N/A | Sí (4 y 4) |
| 007, 008, 009, 010 | Sí | Sí | N/A | DEFERRED | Sí (≤ 2 por commit feat) |
| 011, 012, 014 | Sí | Sí | N/A | DEFERRED | Sí (4-5) |
| 013 | Sí (b361ecea → e084a71f) | Sí | N/A | DEFERRED | Sí (3) |
| 016 | Sí para el aislamiento (93b77a71 → 45132fd5) y D125 (62595b17 → 65790b53); arreglos de Godot 3db0ff57 y d4ba8870 sin test previo visto | **CHANGES REQUIRED** (media celda) | N/A | Parcial: la sesión original no dejó archivo; hay captura del valle de 2000, sin revisar por el usuario | Sí (3 + `project.godot`; addon de terceros aparte) |
| 017 | Sí para la bomba (979806d0 → e75fdb99); **no** para 9717fa3a (desviación anotada, evidencia por medición) | **CHANGES REQUIRED** (p99 con 2.000) | N/A | Hecha, pendiente de revisión del usuario | Al límite (unos 6 con D125) |
| 018 | **Sin commit `test`**: la rama solo tiene `feat` + ficha. Fallo inicial con escena sonda, borrada | Sí, autorrevisión | N/A | DEFERRED; verificada con entrada simulada | Sí (2) |
| 021 | Sí (09a28c5d → edb80b4b) | Sí | Tocó (`src/Simulation/Water`); **sin soak** por encargo de la sesión | DEFERRED | Sí (3) |
| 024 | Sí (58f607a5 → 78f88795) | Sí | N/A | DEFERRED | Sí (5) |
| 025 | Sí (ebcb0c3f → 43010337) | Sí | N/A (datos fuera del hash) | DEFERRED | Sí (4) |
| 019, 020, 022, 023, 026 | — | — | — | — | Sin implementar |

Batería completa de referencia: 2026-12-16 sobre `41d9ed06`, PASS (Presentation 1462/1462, Simulation 8909/8909). Ningún registro de `production/informes/baterias/` incluye un soak.

### Lo que fue bien (con datos)

- **Separar la lógica de Godot rindió.** Cámara, picking, gestos y la bomba de subidas viven en `src/Presentation` y entraron con TDD, casi todas en commits de 1 a 5 archivos. Incluso en la 017 el reparto se sacó a `TerrainUploadPump` para poder probarlo.
- **Velocidad en lo acotado.** 001-005 el 11; 007-012, 014 y 021 el 13, con historias en serie sobre `CameraRig.cs` previstas en la épica.
- **Medir en Godot encontró lo que los tests no veían:** regiones resubidas en cada fotograma (p99 16,71 ms → 1,99 ms con 2048, 9717fa3a), el mapa real de 2.000 rechazado (D125, 65790b53) y el terreno corrido 1 m.
- **El cierre en lote funcionó:** 16 historias cerradas el 16 en dos commits (3da7ad10, 8d967370), citando la batería registrada en vez de repetirla por historia.

### Lo que fue mal (impacto medible; causas del sistema)

- **La integración real quedó al final.** La 019 (escena del valle, L) recoge la verificación visual de 12 historias cerradas y además varios puntos de revisión (MouseFilter y recorrido de controles de la 018; contrato de `UploadSnapshot` y p99 de la 017; recorte por altura de la 016). Un fallo de integración ahora reabre trabajo ya `Hecha`.
- **Se probó con tamaños cómodos, no con el del juego.** La subida se hizo y midió sobre 2048; el valle real tiene 2.000 celdas. Coste: dos sesiones de arreglo (r206, r207), un test que fijaba la regla contraria retirado y un p99 de 2,55-3,92 ms frente a un límite de 2.
- **Un supuesto del ADR sobre el tercero no se comprobó antes.** ADR-0017 D2 supone que se puede desplazar el nodo de Terrain3D; la 1.1.0 ignora su `position`. Se descubrió después de construir 016 y 017, y deja el terreno 1 m corrido respecto a muestreador, cámara, caminos y agua.
- **`src/Game` no tiene dónde dejar un test.** La 018 no tiene commit `test`, la sonda se borró, y 9717fa3a no tiene test que falle antes. Una regresión ahí solo se ve a mano.
- **El alcance creció 33 % sin replanificar la salida.** Caminos (D116) y agua (D123) entraron en una épica cuyo cuello de botella, la 019, seguía sin empezar; las nuevas visibles (023, 026) también dependen de ella.
- **Evidencia desigual.** La 016 se integró sin cifras propias ni archivo de captura, y la revisión de 006a, 006b, 015a, 015b y 016 se escribió a posteriori. La cabecera de la épica sigue diciendo «5 hechas, 18 implementadas sin cerrar».

### Bloqueos

| Bloqueo | Duración | Cómo se resolvió | Cómo evitarlo |
|---|---|---|---|
| 011 esperaba a la 014 (serie sobre `CameraRig.cs`) | Horas (13 de diciembre) | Reordenando: 014 y luego 011 | Bien gestionado; la serie ya estaba declarada |
| Mapa de 2.000 no divisible en regiones | 16 de diciembre, dos sesiones | D125: rejilla de 2048 con margen | Criterio de aceptación con el mapa real desde la primera historia del adaptador |
| Media celda (016) | **Abierto** | Sin resolver; pide historia y elegir vía | Spike corto de la API del tercero antes de aprobar lo que el ADR supone |
| p99 de subida con 2.000 (017) | **Abierto** | Sin resolver; remedir en la 019 | Presupuestos medidos con el tamaño de producción |
| 026 espera a la 019 y a permiso | **Abierto** | — | Pedir los permisos de la cadena junto con las fichas |

### Estimación

Las fichas registran talla (S/M/L), pero no tiempo ni esfuerzo real: la desviación cuantitativa es `NOT ASSESSED — SIN DATOS`. Cualitativamente:

| Historia | Estimado | Real | Desviación | Causa probable |
|---|---|---|---|---|
| 016 | L | Sigue abierta tras r206 | Por encima | Supuestos sobre Terrain3D (regiones enteras, `position`) |
| 017 | M | Sigue abierta tras r207 | Por encima | Medida y diseño hechos con 2048 |
| 018 | S | Una sesión, 2 archivos | Dentro | Alcance acotado; verificación manual |
| 019 | L | Sin empezar | Riesgo de quedarse corta | Acumula lo aplazado de 12 historias |

### Deuda técnica

`TODO`/`FIXME`/`HACK` en `src/**/*.cs`: **0** ahora. Antes: sin medición previa; tendencia NOT ASSESSED. La deuda real está escrita en las revisiones con disparador: color por sustrato en ediciones (017), orden por inserción en `TakeChunksOf` (017), recorte por altura de Terrain3D (016), Intro con doble acción y nombres de tecla (018).

### Acciones anteriores

NOT ASSESSED — SIN DATOS (no hay retrospectiva anterior).

### Acciones para la siguiente épica

| # | Acción | Responsable | Prioridad | Cuándo |
|---|---|---|---|---|
| 1 | Primera historia visible = una «bala trazadora»: escena mínima con datos reales de punta a punta, antes de la lógica fina. | producer (ficha), usuario (orden) | Alta | Al crear las historias |
| 2 | Poner un tope a las historias cerradas con visual DEFERRED (propuesta: 5); al llegar, lo siguiente que se lanza es la historia que las verifica. Para esta épica: la 019 antes que 022, 023 o 020. | Principal; usuario aprueba el tope | Alta | Ya, en el próximo `/repartir` |
| 3 | Sacar la media celda a historia propia, con un spike de ≤ 1 sesión que elija la vía y, si cambia ADR-0017 D2, su aprobación. | technical-director, usuario | Alta | Antes de cerrar 016 y antes de 023 y 026 |
| 4 | Todo criterio de rendimiento o de tamaño se escribe con el dato de producción (aquí, mapa de 2.000) y con protocolo de medida (pasadas, build, control). El p99 de la 017 se remide en la 019. | producer, qa-tester | Alta | Al escribir fichas; la medida, en la 019 |
| 5 | Si un ADR supone algo de una dependencia de terceros, comprobarlo con un spike antes de partir en historias. | technical-director | Media | Fase de ADR |
| 6 | Decidir cómo se prueba `src/Game` (proyecto de tests con Godot headless o arnés de escenas versionado). Es carpeta nueva: pide permiso. | technical-director propone, usuario decide | Media | Antes de la siguiente historia de Integración en `src/Game` |
| 7 | Si entra alcance nuevo en una épica con más de 20 % de crecimiento, pasar `/scope-check` antes de fichar y proponer épica aparte. | Principal, usuario | Media | En cada decisión de alcance |
| 8 | Fijar la línea base del soak y pasarlo sobre lo que tocó la simulación sin él (001 y 021), dejando su registro en `production/informes/baterias/`. | Principal | Media | Con la próxima batería completa |

### Mejoras del proceso (propuestas; no aplicadas)

1. `tools/comprobar-historia.ps1` o `integrar.ps1` podría avisar cuando una historia de Integración no tiene commit `test(...)` ni desviación anotada, y cuando una de Visual o Integración cita capturas que no existen como archivo.
2. `tools/contar-historias.ps1` podría contar también las `Hecha` con visual DEFERRED, para que la acción 2 no dependa de la memoria.
3. La cabecera de recuento de cada épica debería generarla el cierre en lote: la de esta quedó desfasada el mismo día.

### Resumen

La parte sin Godot fue bien: rápida, con TDD y en historias pequeñas. La parte que toca el motor se integró tarde y con tamaños de prueba, y ahí están los dos problemas abiertos (media celda y p99) y 12 cierres sin verificar en pantalla. Lo más importante para la siguiente épica es ver pronto el resultado real en el juego y no seguir cerrando contra una escena que todavía no existe.
