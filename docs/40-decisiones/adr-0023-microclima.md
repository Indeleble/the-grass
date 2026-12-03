---
titulo: ADR-0023 — Microclima: resolución, radios grandes y foto diaria
sistema: transversal
estado: aprobado
fecha: 2026-12-03
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/rendimiento.md, docs/20-arquitectura/rejilla-del-terreno.md, docs/20-arquitectura/agua-nucleo.md, docs/30-investigacion/spike-bucle-entidades.md, docs/10-sistemas/mundo/clima/especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md, docs/10-sistemas/colonos/necesidades/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0013-humedad-y-acuifero.md]
sustituye: nada
origen: sesión en paralelo adr-avisos-microclima (sin usuario delante); lo no decidido lleva la recomendada aplicada y marcada [PREGUNTA]
---

# ADR-0023 — Microclima: resolución, radios grandes y foto diaria

## Resumen
Fija en qué rejilla se calcula el microclima de `mundo/clima`, cómo se obtienen las medias en radios, cómo se guarda y se lee la foto diaria y cómo entrega clima la lluvia de una tormenta paso a paso. Recomendada: celda de microclima de 8 m (4 × 4 celdas del terreno), medias en disco con sumas por filas, el radio del valle sobre la rejilla de trozos (32 m), foto en `double` guardada con la partida y hietograma como fracción acumulada entera por paso.

## Fecha de la decisión
2026-12-03 (decisión del usuario).

## Última verificación
2026-12-03, frente a `mundo/clima` (aprobada: reglas 4, 10 a 17, F2, F6 a F9, Pendiente de arquitectura), el spike `spike-bucle-entidades` (M2) y los ADR 0001 (D6, D8, D14), 0002 (D2, D5, D6, D11), 0004 (D3, D5, D6, D9), 0005, 0008, 0010, 0012 (D1) y 0013 (D2, D4, D9). No usa APIs de Godot.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-clima-003 | Resolución del microclima, medias en `radio_microclima_m`, `radio_relieve_m` y `radio_valle_m` con reflejo impar, núcleo equivalente con tolerancia para el valle, recálculo de F6 tras terraformar | D1 (celda de 8 m), D2 (entradas agregadas), D3 (discos y nivel de trozos, tolerancia), D4 (capa de relieve y su recálculo) |
| TR-clima-007 | Hietograma de 1–3 h, nunca entero en un paso, entregado a hidrología por paso | D7 |
| TR-clima-004 (con ADR-0002 D5 y D6) | Coste de la foto diaria en el paso que cierra el día | D5 y «Rendimiento»: presupuesto dentro de los 50 ms del cierre |
| TR-clima-005 (resto) | Si la foto se guarda o se recalcula | D6: se guarda |
| Premisa: simulación determinista | Mismo resultado con 1 y con N hilos | D2 y D5: sumas enteras, fórmula por celda sin reducciones |

No cubre: TR-clima-006 (render de lluvia, escarcha, viento y polvo: ADR-0019); el humo y el polvo locales (fuera del MVP, regla 20 de clima).

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica (solo `Simulation`) |
| Ensamblado | `Simulation` (sistema `clima`) |
| Capa | Núcleo |
| APIs de Godot usadas | Ninguna |
| Verificación | Sin APIs de motor que verificar |
| Qué probar antes de dar por buena la decisión | Coste de la foto en el equipo de referencia (criterios 5 y 6) |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0001 (entrada de lluvia, D8, D14), ADR-0002 (fase 5, cierre en paralelo, hash), ADR-0004 (`double`, `DetMath`, reparto entero), ADR-0005 (azar por clave), ADR-0006 (las rejillas no son tablas de entidades), ADR-0008 (rejilla, trozos de 16 × 16, versión por trozo), ADR-0010 (objeto inmutable diario), ADR-0012 (guardado), ADR-0013 (foto de H, pasada de tormenta, lluvia pendiente). Todos aprobados |
| Permite | ADR-0019 (clima en pantalla) |
| Bloquea | Historias de clima (microclima y tormentas); las de tormenta del agua (necesitan D7); viabilidad de vegetación y cultivos; el calor mínimo de necesidades |
| Nota de orden | D7 se puede implementar antes que D1 a D6 |

## Contexto
### Problema
La especificación pide una foto diaria «por sitio» con medias en radios de 30, 200 y 1.000 m, calculada en la fase 5 del paso que cierra el día. SP-2 midió que una sola media por celda de 2 m cuesta ~30 ms en un hilo, y el cierre entero tiene 50 ms. Además, las historias de tormenta del agua necesitan saber cuánta lluvia entra en cada paso.

### Restricciones (técnicas, de rendimiento, de las premisas)
- Cierre del día: 50 ms de simulación más 10 ms de publicación (decisión del usuario, 2026-12-02). El cierre no se trocea en varios pasos (ADR-0002 D6, P1) y la foto va en la fase 5, paralelizada.
- Reales en `double` con `DetMath`; sin `float`, sin `System.Numerics.Vector` (ADR-0004 D5, D6). Las reducciones de `double` van en orden de partición (D9).
- Lo derivable no se guarda solo si es función pura del estado guardado y de la semilla (ADR-0012 D1).
- La foto de H llega asíncrona y ya está disponible en el cierre (ADR-0013 D2). Los estados diarios de hidrología (Con agua, Inundado) son del paso diferido: en el cierre se leen los del día anterior (ADR-0002 D5).
- La lluvia entra en la subfase 2a (ADR-0002 D3); con α = 0,85 nunca entera en un paso (ADR-0001 D8). La infiltración de la tormenta se hace al empezar y el exceso se vierte según el hietograma, con reparto entero y tablas Q16 en la GPU (ADR-0013 D4, D5).
- Clima no anuncia nada: hidrología solo ve la tormenta el día en que cae (regla 17).
- La especificación admite la rejilla gruesa y un núcleo equivalente para el valle, con tolerancia declarada aquí; y pide ± 1e-6 en sus fórmulas.
- Las rejillas no son tablas de entidades: son arrays por índice de celda (ADR-0006, ADR-0008).
- Las medias en radios son operaciones sobre la rejilla, no geometría compartida con las herramientas: este ADR no añade nada a ADR-0016.

### Spike
`docs/30-investigacion/spike-bucle-entidades.md` (SP-2, M2): foto del clima con 4 M celdas y un radio (tabla de sumas), 29–34 ms en un hilo y 6–7 ms con 24; es la mayor parte del cierre con 10⁵ plantas. Deja abierta la rejilla gruesa («una de 8 m costaría ~1/16, no medido»). No hay medida de la foto completa (cinco medias y las fórmulas): los costes de este ADR son estimaciones (**E**) y se miden en la primera historia.

## Decisión
**Decidida por el usuario el 2026-12-03:** D1 a D8 con las recomendadas (D1: 8 m en el MVP, a revisar hacia 4 o 2 m más adelante).

### D1. Celda de microclima de 8 m
- `lado_microclima_celdas` = **4** (8 m): 16 celdas de microclima por trozo. Mapa de 4 km: 512 × 512 = 262.144 celdas; de 8 km: 1.024 × 1.024.
- Parámetro técnico en `data/mundo/clima`, validado (divisor de 16), guardado con la partida; un mod no lo cambia en una partida empezada (como `paso_mundo_s`).
- **La celda de microclima es la unidad de la foto.** Las fórmulas F6 a F9 se aplican exactas (± 1e-6) sobre las entradas de la celda (D2). «Por sitio» en la especificación pasa a ser «el valor de la celda de microclima del sitio».
- **Lectura:** el sitio (x, y) lee la celda (x / 4, y / 4), sin interpolar. La presentación puede interpolar para dibujar; la simulación, no.

### D2. Entradas agregadas con enteros
Por celda de microclima, sumas enteras de sus 16 sitios (exactas, sin orden que importe):

| Entrada | Origen | Cuándo se recalcula |
|---|---|---|
| Cota media (terreno sin muros) | Rejilla del terreno | Solo en los trozos con versión nueva (D4) |
| Agua visible: número de sitios | Estados de hidrología del último paso diferido (día anterior, ADR-0002 D5) | Cada día |
| Cobertura: suma de la de los sitios sin agua visible | Capa de cobertura de vegetación, con cultivos | Cada día |
| H: suma | Foto de H del cierre (ADR-0013) | Cada día |

- La agregación recorre el mapa por bandas de filas de trozos (ADR-0002 D6). Junto con los discos y las fórmulas, es de lo que más cuesta de la foto («Rendimiento»).
- **Antigüedad del agua visible:** la foto se calcula en el paso p que cierra el día d, y el último paso diferido de hidrología fue el de p anterior + R. El agua visible es, por tanto, la del cierre del día d − 1: un día más vieja que la que pide la regla 10. La cobertura y H sí son las del cierre de d.
- H de la fórmula de `desnudo` es la media de la celda de microclima.

### D3. Medias en radios
- **Disco sobre la rejilla de microclima** para `radio_microclima_m` (cobertura y agua), `radio_ladera_m` y `radio_relieve_m` (cota): entran las celdas cuyo centro dista del centro como mucho el radio (comparación en enteros). Se calcula con sumas acumuladas por fila: un tramo por fila del disco.
  - Cobertura y agua: solo cuentan las celdas dentro del mapa (pregunta 5 de clima).
  - Cota: fuera del mapa, reflejo impar sobre las cotas medias de celda (`z_fuera = 2 × z_borde − z_reflejado`), con un margen del ancho del radio.
- **Nivel de trozos para los radios grandes.** Un radio de 256 m o más se calcula sobre la cota media por trozo (32 m), con el mismo reflejo impar fuera del mapa: disco de trozos alrededor de cada trozo, y el valor de cada celda de microclima se interpola bilinealmente entre los cuatro centros de trozo vecinos, en `double` y en orden fijo. Con los valores propuestos solo `radio_valle_m` (1.000 m) usa este nivel. El umbral (8 trozos de radio) es una constante técnica.
- **Tolerancia declarada (TR-clima-003):** z̄(`radio_valle_m`) calculada así difiere del disco exacto sobre celdas de 2 m en **≤ 0,5 m** en los valles de referencia `[PREGUNTA: sin medir; recomendada 0,5 m, que es ≤ 0,05 °C con los valores propuestos; se confirma con el criterio 3]`. Los criterios de `pruebas.md` que tocan el valle usan esa tolerancia.
- **Suavizado de la ladera:** el relieve suavizado es la media en disco de `radio_ladera_m`; su gradiente, por diferencias centradas a ± 1 celda de microclima. En un plano inclinado da su misma pendiente y orientación, también en el borde. Un radio menor que media celda deja la cota media de la celda.
- **Solana sin trigonometría por celda:** con g el gradiente de la cota suavizada (apunta cuesta arriba; la ladera mira cuesta abajo), `sin(pendiente) = |g| / √(1 + |g|²)` y `cos(orientación − solana) = −(g · u) / |g|`, con u el vector horizontal unitario hacia `orientacion_solana_grados`. F6 se aplica tal cual: `sol = min(1, sin(pendiente) / sin(referencia)) × cos(…)`. `DetMath` solo se usa una vez por foto, para u y para el seno de referencia. Con g = 0, sol = 0.

### D4. Capa de relieve y recálculo tras terraformar
- Los términos que solo dependen de la cota (tpi_loc, tpi_valle, expo, sol) forman la **capa de relieve**, derivada: no entra en el hash ni en el guardado y solo la lee la foto.
- Clima recuerda la versión de cada trozo del terreno (ADR-0008 D7) con la que la calculó. Al hacer la foto: reagrega la cota de los trozos cambiados; recalcula los términos de disco en las celdas a menos de su radio de un trozo cambiado; y recalcula entero el nivel de trozos (es barato).
- **Test «incremental = completo»:** tras ediciones al azar, la capa es igual bit a bit a la calculada desde cero. Tras cargar se calcula desde cero.
- Así la foto siguiente a una obra ya la refleja (clima, F6), y un día sin obras no paga nada por el relieve.

### D5. Foto diaria
- **Cuándo:** fase 5 del paso que cierra el día, después de los sorteos (regla 15); y al terminar el asentamiento (regla 16).
- **Qué guarda:** cuatro valores `double` por celda: T_min, T_max, HR y viento a ras de suelo. Helada y Calor se derivan al leer comparando con sus umbrales. `[PREGUNTA]` Recomendada: el viento a la altura de un rotor no se calcula ni se guarda hasta que exista `energia/mecanica` (Alpha); entonces se añade a la foto.
- **Cómo:** por bandas de filas de trozos; cada celda se calcula con sus entradas y la capa de relieve, sin sumar nada entre celdas. El resultado no depende del número de hilos.
- **Presupuesto (dentro de los 50 ms del cierre), equipo de referencia, 4 km:** foto completa **≤ 6 ms** con el cierre en paralelo y **≤ 15 ms** en un hilo. En 8 km, ≤ 20 ms en paralelo, provisional. Si no se cumple, primera salida: que vegetación y el agua mantengan las sumas por celda de microclima al cambiar sus capas (mismo resultado, por ser sumas enteras); segunda: `lado_microclima_celdas` = 8.
- **Publicación:** la foto es un objeto inmutable diario (ADR-0010, categoría B): se publica por referencia, sin copia. Presupuesto: ≤ 0,1 ms de los 10 ms de publicación.

### D6. Guardado y hash
- La foto **es estado**: entra en el hash y en la sección de `clima`. No es función pura del estado guardado, porque la cobertura, el agua y el relieve cambian durante el día y la foto es de cómo estaban al cerrar el anterior.
- Tamaño: 8,4 MB a 4 km y 33,6 MB a 8 km antes de comprimir.
- Con ella, la sección de `clima` lleva lo de TR-clima-005 (cota de referencia, tipo de año, anomalía) y las tormentas de la estación con su paso de inicio y su duración (D7).

### D7. Hietograma y entrega de la lluvia
- **Tormenta:** día, lámina total (entero en la unidad mínima de lámina, ADR-0004), duración en pasos y paso de inicio dentro del día.
- **Duración:** sorteo por clave, uniforme en minutos enteros entre el mínimo y el máximo de `duracion_tormenta_h`, ambos incluidos; con `paso_mundo_s` = 60 (ADR-0002), un minuto es un paso (60 a 180 pasos).
- **Inicio:** `[PREGUNTA: la franja horaria es de diseño futuro]` Recomendada: sorteo por clave, uniforme entre los pasos que dejan la tormenta entera dentro de su día (en el día 1, parcial, desde su primer paso). Propósito de azar propio (`clima.tormenta_inicio`), para no desplazar los sorteos de F2.
- **Forma:** lista de pesos enteros en `data/` (`hietograma_pesos`), que se estira sobre la duración. `[PREGUNTA]` Recomendada: uniforme (un solo peso) en el MVP, que es la forma con la que se midieron los presupuestos de ADR-0001; una forma con pico se prueba midiendo antes el coste del agua.
- **Fracción acumulada entera:** para el paso j de la tormenta (1…D), `F(j)` = fracción acumulada en Q16, creciente, con F(0) = 0 y F(D) = 65.536 exactos. La lluvia del paso es `⌊L × F(j) / 65.536⌋ − ⌊L × F(j − 1) / 65.536⌋`: la suma de los pasos es L por construcción (ADR-0004 D3).
- **Entrega:** `agua.entradas` (subfase 2a) pide a clima la lluvia del paso k. Clima responde con una función pura de su estado y de k: sin tormenta, nada; con tormenta, la lámina total, `F(j − 1)` y `F(j)`, y la marca de primer paso. Con eso el núcleo hace la pasada de infiltración en el primer paso y vierte el exceso de cada celda con la misma F (ADR-0013 D4). Fuera del día de la tormenta, clima no entrega nada de ella (regla 17).
- **Validación de datos:** duración mínima ≥ 1 h con α > 0,7 (ADR-0001); ningún paso lleva más de la mitad de la lámina; pesos enteros positivos.
- **Día de tormenta:** la marca `tormenta` de F7 y F8 vale para el día entero, empiece cuando empiece la lluvia.

### D8. Humo y polvo
Fuera del MVP (clima, regla 20). Cuando se especifiquen, serán capas más sobre la misma rejilla y la misma foto; este ADR no decide su modelo. El polvo de la presentación lee el viento a ras de suelo de la foto.

### Diagrama
```
fase 3 (cierre): hidrología · suelo · vegetación · cultivos        foto de H (ADR-0013)
                         │ cobertura            │ estados d−1            │
fase 5: clima ── sorteos del día ── agregación a 8 m (sumas enteras, por bandas)
                                        │
        capa de relieve (derivada; solo trozos cambiados) ──► F6–F9 por celda ──► foto (double ×4)
                                                                                   │ hash, guardado
                              lectores: vegetación, cultivos, necesidades ◄────────┤
                              vista: objeto inmutable por referencia (ADR-0010) ◄──┘

subfase 2a de cada paso: agua.entradas ◄── clima.RainForStep(k): L, F(j−1), F(j), primer paso
```

### Interfaces
Internas, sin versión; nombres orientativos.
```csharp
public readonly record struct MicroclimateSample(double TMinC, double TMaxC, double HumidityPct, double GroundWindMs);

public interface IMicroclimate            // today's snapshot; constant during the day
{
    MicroclimateSample At(int cellIndex);             // nearest microclimate cell
    bool IsFrost(int cellIndex);
    bool IsHeat(int cellIndex);
}

public readonly record struct StormStep(long TotalDepth, int CumulativeBeforeQ16, int CumulativeAfterQ16, bool IsFirstStep);

public interface IRainSource
{
    bool TryGetStormStep(long step, out StormStep storm);   // pure function of climate state and step
}
```

### Pautas de implementación
- El microclima **debe** calcularse en la rejilla de `lado_microclima_celdas`; **no debe nunca** calcularse por celda de 2 m ni interpolarse en la simulación.
- Las entradas agregadas **deben** ser sumas enteras. **No debe** usarse una suma de `double` que cruce particiones.
- La foto **debe** calcularse entera en la fase 5 del paso que cierra el día. **No debe nunca** repartirse entre pasos ni adelantarse a un hilo con entradas sin cerrar.
- La foto **debe** entrar en el hash y en el guardado; la capa de relieve, **no**, y **debe** tener su test «incremental = completo».
- Ningún lector **debe** leer la capa de relieve; solo la foto.
- La trigonometría **no debe** evaluarse por celda; lo que haga falta va por `DetMath`.
- La lluvia de un paso **debe** salir de la fracción acumulada entera; **no debe nunca** calcularse como lámina × fracción en `double`.
- Clima **no debe nunca** entregar a otro sistema una tormenta de un día que no es el actual.
- `lado_microclima_celdas`, `hietograma_pesos` y los presupuestos **deben** estar en `data/`.

## Alternativas consideradas
### Alternativa 1: por celda del terreno (2 m)
- Pros: la letra de la especificación; sin tolerancia.
- Contras: 4,2 M celdas; ~30 ms por cada media en un hilo (SP-2) y hay cinco; 134 MB de foto a 4 km.
- Por qué no se eligió: no cabe en los 50 ms del cierre.

### Alternativa 2 (recomendada): 8 m
- La de «Decisión». Un radio de 30 m son casi 4 celdas: un bosquecillo sigue refrescando su entorno.

### Alternativa 3: 16 m
- Pros: foto 4 veces menor (2,1 MB).
- Contras: 30 m son menos de 2 celdas; el coste apenas baja, porque domina la agregación de las capas finas.
- Por qué no se eligió: pierde detalle sin ganar tiempo. Queda como segunda salida de D5.

### Alternativa 4: 32 m (un valor por trozo)
- Contras: `radio_microclima_m` = 30 m deja de significar nada; una huerta y el erial de al lado comparten valor.

### Alternativa 5: todas las medias con tabla de sumas (ventana cuadrada)
- Pros: coste constante por celda con cualquier radio.
- Contras: un cuadrado no es el radio de la especificación; habría que declarar tolerancia en las cinco medias.
- Por qué no se eligió: los discos con sumas por fila caben y son exactos sobre la rejilla.

### Alternativa 6: no guardar la foto y recalcularla al cargar
- Contras: la cobertura, el agua y el relieve han cambiado desde el cierre; el resultado sería otro. Habría que guardar las entradas agregadas y la capa de relieve, que ocupan lo mismo.

### Alternativa 7: foto en enteros de centésima de grado
- Pros: 2 bytes por valor.
- Contras: no cumple ± 1e-6 de los criterios de clima.

### Alternativa 8: clima escribe la lluvia en la entrada del agua
- Contras: un sistema escribiría la entrada de otro; la consulta por paso es función pura y no necesita estado.

## Consecuencias
### Positivas
- La foto pasa de más de 100 ms (estimado, por celda) a unos pocos ms.
- Resultado igual con 1 y con N hilos sin reducciones de `double`.
- Un día sin obras no recalcula el relieve.
- El agua tiene un contrato de lluvia exacto y compatible con la GPU.

### Negativas (costes aceptados)
- El microclima tiene saltos de 8 m; dos sitios de la misma celda comparten valor, aunque uno esté regado y otro no (H es la media).
- La especificación y sus criterios cambian «por sitio» por «por celda de microclima» (Propagaciones).
- El valle lleva tolerancia.
- 8,4 MB más de guardado y de hash a 4 km.
- El agua visible de la foto va un día por detrás de la cobertura y de H (consecuencia de ADR-0002 D5, D2).

## Riesgos
- La agregación de las capas finas cuesta más de lo estimado → primera salida de D5 (sumas mantenidas por sus dueños).
- Un día con obras por todo el mapa recalcula todos los discos de relieve (~15–25 ms en un hilo, **E**) → va en paralelo; se mide (criterio 6).
- La tolerancia del valle no se cumple en algún valle → bajar el umbral del nivel de trozos o calcular el valle en la rejilla de 8 m solo donde tpi_loc ≤ 0.
- Un `radio_relieve_m` de 256 m o más pasa al nivel de trozos y cambia de precisión → la validación de datos lo avisa.
- La forma con pico del hietograma dobla la intensidad máxima → más subpasos de agua; por eso el MVP es uniforme.
- Nota de C#: una foto nueva de 8 MB cada día acaba en el montón de objetos grandes → reserva de tres búferes reutilizados (el actual, el anterior que aún retiene la vista y el que se escribe).
- Los 8 km multiplican por 4 todo → presupuesto provisional; se mide antes de ofrecer ese tamaño.

## Rendimiento
Estimaciones (**E**) salvo lo que se cita de SP-2 (**M**); equipo de referencia, 4 km.
- Referencia medida: una media por celda de 2 m, 29–34 ms en un hilo (**M**).
- Agregación diaria (tres capas de 4,2 M celdas, sumas enteras): ~5 ms en un hilo, ~1,5 ms en paralelo.
- Discos de cobertura y agua (7 tramos por celda): ~3 ms en un hilo.
- Fórmulas por celda (262.144 × ~15 ns): ~4 ms en un hilo.
- Relieve: 0 sin obras; local con obras; nivel de trozos < 1 ms.
- **Presupuesto:** ≤ 6 ms en paralelo, ≤ 15 ms en un hilo, de los 50 ms del cierre. Publicación ≤ 0,1 ms de los 10 ms.
- Memoria: foto 8,4 MB × 3 búferes; entradas y relieve ~8 MB.
- Guardado: 8,4 MB antes de comprimir.
- Lluvia: una consulta por paso, despreciable.

## Determinismo y mods
- Sumas enteras, discos con comparación entera, fórmulas en `double` con orden fijo y `DetMath`: mismo hash con cualquier número de hilos y, por ADR-0004, entre equipos.
- La foto entra en el hash. La capa de relieve es derivada.
- Sorteos nuevos por clave: duración e inicio de la tormenta, con propósitos propios (ADR-0005).
- Un mod de datos cambia radios y pesos antes de empezar la partida; `lado_microclima_celdas` no cambia en una partida empezada.

## Migración
No hay código que migrar. `StateVersion` de `clima` empieza en 1; añadir el viento de rotor la sube.

## Criterios de validación
1. **Fórmulas:** los ejemplos de F6 a F9 de la especificación, con entradas de celda, dentro de ± 1e-6.
2. **Hilos:** misma foto bit a bit con 1 y con N hilos.
3. **Tolerancia del valle:** en tres semillas, |z̄_valle − disco exacto a 2 m| ≤ 0,5 m en todas las celdas. Se informa además de la diferencia de T_min y T_max frente al cálculo por sitio de 2 m (sin umbral: es un dato para el usuario).
4. **Relieve incremental = completo**, también con ediciones en el borde del mapa; plano inclinado: pendiente y orientación exactas, sin hondonadas falsas en el borde.
5. **Coste:** foto ≤ 6 ms en paralelo y ≤ 15 ms en un hilo a 4 km, con vegetación y agua reales.
6. **Coste con obras en todo el mapa:** dentro del presupuesto en paralelo, o se documenta el exceso.
7. **Continuidad:** guardar a mitad de un día con tala y obras hechas ese día; al cargar, misma foto y mismo hash N días después.
8. **Hietograma:** para toda lámina y duración válidas, la suma de los pasos es L exacta; ningún paso lleva toda la lámina; la tormenta cabe en su día; mismo resultado a cualquier velocidad.
9. **Sin anuncios:** `IRainSource` no devuelve nada de una tormenta fuera de su día.
10. **Agua:** el coste de los pasos de tormenta con el hietograma uniforme queda dentro de ADR-0001 D14 (se mide con las historias de tormenta).

## Propagaciones
Para la sesión principal; este ADR no edita nada más.
- **Registro TR:** TR-clima-003 y TR-clima-007 → ADR-0023; TR-clima-005, la foto se guarda (resuelto).
- **`mundo/clima`** (`/propagate-design-change`): «por sitio» → «por celda de microclima» (regla 10, F6 a F9); H de `desnudo` es la media de la celda; agua visible del último paso diferido; núcleos de D3 y tolerancia del valle; inicio y forma de la tormenta (regla 4, caso límite de la duración); parámetros nuevos `lado_microclima_celdas` y `hietograma_pesos`. Su `pruebas.md`: tolerancia del valle y criterios por celda.
- **`agua/hidrologia`:** la lluvia del paso se pide a clima en 2a (total, fracción acumulada antes y después, primer paso).
- **`ecologia/vegetacion`, `colonos/necesidades`, cultivos:** leen la celda de microclima del sitio.
- **`rendimiento.md`:** reparto de los 50 ms del cierre con 6 ms para clima; **`rejilla-del-terreno.md`:** fila de microclima con 8 m y 8,4 MB.
- **`agua-nucleo.md`:** contrato de lluvia de D7.
- **ADR-0012 (nota posterior):** la foto del microclima se guarda (no es derivable).
- **ADR-0013 y ADR-0001 (nota posterior):** el hietograma llega como fracción acumulada Q16.
- **ADR-0019 (pendiente):** recibe la foto por referencia y puede interpolarla.

## Revisión previa (sin subagentes, por las reglas de la sesión)
- **Lente de C# y separación de capas:** solo `Simulation`; sin `float` ni vectores; nota menor en Riesgos (montón de objetos grandes). Sin bloqueos.
- **Lente de arquitectura:** cubre TR-clima-003 y 007 y cierra el resto de 004 y 005. No contradice ningún ADR aprobado: respeta la fase 5 y el cierre sin trocear (0002), `double` (0004), la regla de lo derivable (0012) y la lluvia pendiente (0013). Veredicto propio: CONCERNS, porque todos los costes son estimados y la tolerancia del valle está sin medir. No sustituye a `/architecture-review`.
- **Sincronía con las especificaciones:** nombres de parámetros y fórmulas iguales a los de clima. Diferencias: la unidad de la foto (celda de microclima), dos parámetros nuevos y un propósito de azar nuevo (en Propagaciones).

## Recomendación
Aprobar D1 a D8 con las recomendadas. Implementar D7 primero (desbloquea las tormentas del agua) y medir los criterios 3, 5 y 6 en la primera historia del microclima antes de que vegetación dependa de él.

## Decisión del usuario
**2026-12-03.** El usuario confirma D1 a D8 con las recomendadas (preguntas 1–10), con un matiz en D1: **8 m para el MVP, y más adelante hay que valorar bajar la celda del microclima a 4 m o incluso a 2 m** (medir coste y lectura visual; el presupuesto de la foto se revisa entonces). Aprobado el 2026-12-03. Los criterios 3, 5 y 6 (costes y tolerancia de 0,5 m) se miden en la primera historia del microclima. Las `[PREGUNTA]` que quedan en el cuerpo remiten a estas decisiones, ya cerradas.

## Preguntas abiertas
1. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D1: ¿celda de microclima de 8 m, que pasa a ser la unidad de la foto y de sus criterios? Recomendada: sí.
2. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D3: ¿discos exactos en la rejilla de 8 m y, para radios de 256 m o más, nivel de trozos con interpolación? Recomendada: sí.
3. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D3: tolerancia de z̄(`radio_valle_m`) frente al disco exacto. Recomendada: 0,5 m, a confirmar midiendo.
4. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D5: ¿el viento a la altura de un rotor se deja fuera de la foto hasta `energia/mecanica`? Recomendada: sí.
5. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D5: presupuesto de la foto dentro del cierre. Recomendada: 6 ms en paralelo y 15 ms en un hilo a 4 km.
6. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D6: ¿la foto se guarda y entra en el hash (8,4 MB a 4 km)? Recomendada: sí.
7. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D7: forma del hietograma. Recomendada: uniforme en el MVP, con los pesos en `data/`.
8. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D7: inicio de la tormenta. Recomendada: sorteo uniforme entre los pasos que la dejan entera dentro de su día; la franja horaria sigue siendo diseño futuro.
9. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D7: ¿duración sorteada en minutos enteros entre el mínimo y el máximo de `duracion_tormenta_h`? Recomendada: sí.
10. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D2: ¿se acepta que el agua visible de la foto sea la del cierre del día d − 1, un día más vieja que la cobertura y H (consecuencia de ADR-0002 D5)? Recomendada: sí.
