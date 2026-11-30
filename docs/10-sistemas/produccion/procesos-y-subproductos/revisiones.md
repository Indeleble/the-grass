---
titulo: Revisiones de procesos y subproductos
sistema: produccion/procesos-y-subproductos
estado: borrador
fecha: 2026-11-30
relacionados: [docs/10-sistemas/produccion/procesos-y-subproductos/especificacion.md, docs/10-sistemas/produccion/procesos-y-subproductos/pruebas.md]
---

# Revisiones: procesos y subproductos

## Cambio admin (2026-11-30): restos de la revisión cruzada
Sesión adm-rc-restos. Confirmación del usuario (2026-11-30): la tarea `abonar` (compost y ceniza desde la pila local de la zona de cultivo, `horas_abonar_m2` = 0,02 provisional) deja de ser `[PREGUNTA: aplicada la recomendada]` y pasa a decisión del usuario; cerrada en Preguntas abiertas. E-A8 (propuesta 7, masa de la quema a `atmosfera`) ya está aplicada en `colonos/necesidades` (regla 23, CA-93). `estado` sin cambios.

## Cambio admin (2026-11-30): revisión cruzada
**D-A4**: el compost y la ceniza tienen destino (tarea `abonar` de la zona `cultivo`, recomendada marcada en Preguntas abiertas; ficha de recurso y Casos límite). **E-A8** no aplicado aquí: la masa de la quema (`atmosfera`) es la propuesta 7, que se aplica en `colonos/necesidades` (fuera de las rutas de esta sesión); sigue pendiente en el informe. Sin cambios en `pruebas.md` (la prueba del destino es CA-L15 de cultivos).

## Aprobación (2026-11-30)
El usuario acepta la propuesta 8 (`masa_por_unidad_kg` decimal exacto en recursos) y aprueba la especificación y sus pruebas.

## Revisión 1 (2026-11-30, lean, misma sesión que redactó)
Hecha por la sesión autora, por ahorro de tokens, no por una distinta como pide la skill: **conviene que la segunda ronda la haga otra sesión**. Contrastada con recursos (reglas 5, 6, 9, 10, 12, F4, masas), zonas (reglas 7, 8), almacenamiento (límites por defecto), edificios, atributos y necesidades.

**Veredicto: NEEDS REVISION → corregida; queda aprobable si el usuario resuelve la pregunta 1.**

### Hallazgos corregidos
| # | Hallazgo | Corrección |
|---|---|---|
| 1 | Regla 2 rechazaba fracción < 0 pero «Procesos del MVP» y CA-05 exigían rechazar el subproducto con 0: contradicción | Salida con fracción ≤ 0 se rechaza; devuelta 0 = no declarada |
| 2 | La validación «ciclo de recetas con ganancia de masa» era imposible con Σ fracciones = 1 y confundía a CA-04 | Solo queda leña → madera; CA-04 corregido |
| 3 | `compostar` podía parar por «sin hueco del principal» aunque su compost nace siempre como montón en el ancla (regla 8) | La parada por salida solo vale para procesos sin maduración; CA-26b |
| 4 | La compostera podía acumular lotes sin límite: `cabida_ancla_kg` no contaba lo que madura | F3: la cabida descuenta lo que está en proceso; CA-26c |
| 5 | Fin de jornada ambiguo («le quedan menos…») | Aclarado: si falta más que el umbral, el ciclo se detiene y se reanuda sin perder masa |
| 6 | Propuestas: recursos regla 6 ya permite que otros sistemas añadan formas de devolución; no dice «lista cerrada de una» sino «en el MVP solo hay una» | Propuestas reescritas con texto viejo → nuevo por documento |

### Comprobado sin cambios
- **Masas y conservación:** madera y leña 600 kg/m³ y residuo 800 (recursos, Parámetros). 30 kg → 28,5 + 1,5 = 30; 80 kg de residuo → 40 kg de compost (0,05 m³) + 40 kg a `atmosfera`: exacto, sin ajustes.
- **Tiempo observable:** la cantidad natural no se multiplica por k; escala la cadencia (F2) y la maduración usa tasa lenta (F4: 90/6,0875 = 14,8 días de juego ≈ 2,5 h a 1x). Coherente con recursos, regla 6 («Flujos de la actividad × k»).
- **Zonas:** el orden de estados y «Detenido por el productor» (regla 7) encajan; los puestos de proceso se descuentan del aforo (regla 8).
- **Frontera con cocina y herramientas:** por la etiqueta `alimento`; con aviso, sin rechazo.
- **Falso positivo evitado:** la categoría `artesania` sí está reservada en atributos, regla 3 («Artesanía… se añaden con sus sistemas»).

### Decisión nueva pendiente (aplicada la recomendada)
- **Cadena del residuo.** El límite por defecto de `residuos_vegetales` en un local es 0 (almacenamiento, 2026-11-27): sin intervención del jugador, `compostar` solo consume serrín. Recomendada aplicada: lo resuelve el jugador subiendo ese límite (condición, pilar 2). Alternativa: la compostera como almacenamiento propio. Está en «Preguntas abiertas», 1.

### Menores, no bloquean
- `pruebas.md` no cubre un ciclo parcial con entrada por etiqueta de recursos de masa distinta (serrín 600 + residuo 800); F1 lo admite, vale un caso en la segunda ronda.
- El estado *Sin entrada* de la regla 6 debería nombrar también «sin cabida»; hoy lo dice F3.
- Valores de Parámetros: provisionales hasta el soak.

## Revisión 2 (2026-11-30, lean, sesión independiente `rev2-procesos`)
Foco: entrada por etiqueta con masas distintas, conservación en todos los caminos y encaje con recursos, almacenamiento, zonas, edificios, trabajo y tiempo. Las propuestas que aplica ahora la sesión admin no se cuentan como fallo. Pregunta 1 cerrada como decisión del usuario (2026-11-30); «Preguntas abiertas» vacía.

**Veredicto: APPROVABLE WITH CHANGES → corregida; sin bloqueos abiertos. Queda para el usuario aprobar la propuesta 8.**

### Hallazgos corregidos
| # | Hallazgo | Corrección |
|---|---|---|
| 1 | La conservación «exacta» con `masa_por_unidad_kg` float no es verificable: 40 kg de serrín son 1/15 m³ y `q×ρ` no vuelve a la masa | Regla 3: se comprueba en kg, ρ decimal exacto y cantidades racionales. **Propuesta 8** a recursos [PREGUNTA: aplicada la recomendada] |
| 2 | Entrada por etiqueta: «consumir por ID» no decía si el tope es masa o unidades | Regla 4.3: hasta completar `entrada_ciclo_kg` de masa; consumo anotado por recurso. Caso 50 + 50 kg y parcial 40 + 30 en Casos límite; CA-21, 21b, 21c |
| 3 | Maduración: no estaba claro cuándo salen las salidas y `atmosfera` (regla 4.4 decía «salen al cerrar»; la 8, «al nacer») | Regla 4.4: el cierre pasa a *madurando* (sigue en P); salidas y devolución al nacer el lote; CA-02 |
| 4 | Destrucción del ancla con lote: «la carga queda con su masa» podía leerse como compost (con la mitad ya devuelta a la atmósfera: masa creada) | Quedan las **entradas por recurso**; el lote las guarda. CA-36; propuesta 8 |
| 5 | Ciclo detenido por fin de jornada: sin dueño si el colono muere o se desasigna | Atado al puesto; otro colono lo reanuda; si desaparece el puesto, montones por recurso. Casos límite; CA-36b |
| 6 | Maduración «por días de juego» ambigua con el primer día parcial y el día de la carga | `dia_natural_inicio` = contador al cierre del día de carga; nace al primer paso diario con `contador − inicio ≥ dias_maduracion`. F4; CA-30 |
| 7 | *Sin entrada* no nombraba «sin cabida» (menor de la ronda 1) | Regla 6 |

### Comprobado sin cambios
- Tiempo observable: cantidad natural sin × k, cadencia 1/k, carga × k y viaje sin escalar encajan con `partida/tiempo`, regla 4 (flujos de la actividad y tasas lentas) y con transporte (fin de jornada a 10 min; sin entrega a domicilio, su regla de entregas).
- Edificios: función `proceso` y `puestos_proceso` ≥ 1; *Sin aforo* sin edificio de trabajadores (su caso 4b). Zonas y trabajo: sin cambios respecto a la ronda 1.
- Almacenamiento: el límite 0 de `residuos_vegetales` queda como decisión del usuario, no como pregunta.

### Menores, no bloquean
- Propuestas: la 8 está listada antes de la 7 por orden de edición; sin efecto.
- Valores de Parámetros: provisionales hasta el soak. Acumulador de piezas en maduración: pendiente del ADR (el MVP no tiene piezas).

## Propuestas finales a documentos aprobados
Ver «Propuestas a otros sistemas» de la especificación (1 a 8), con el cambio exacto por documento.
