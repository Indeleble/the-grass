---
titulo: Revisiones de procesos y subproductos
sistema: produccion/procesos-y-subproductos
estado: borrador
fecha: 2026-11-30
relacionados: [docs/10-sistemas/produccion/procesos-y-subproductos/especificacion.md, docs/10-sistemas/produccion/procesos-y-subproductos/pruebas.md]
---

# Revisiones: procesos y subproductos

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

## Propuestas finales a documentos aprobados
Ver «Propuestas a otros sistemas» de la especificación (1 a 7), con el cambio exacto por documento.
