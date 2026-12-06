# Impacto del cambio de diseño: sexo, orientación y nombres de los colonos

Origen: `colonos/ciclo-de-vida` (especificación aprobada), cambio decidido por el usuario el 2026-12-05 (quinta ronda) y 2026-12-06 (sexta ronda), en `production/informes/decisiones-2026-12-05.md`. Entrada de `/propagate-design-change`: `<especificación> --propuesta`.
El texto antiguo → nuevo de cada sección, la compatibilidad, los criterios de prueba y el inventario con Grep están en la propuesta [`propuesta-sexo-y-orientacion-2026-12-06.md`](../../../docs/10-sistemas/colonos/ciclo-de-vida/propuesta-sexo-y-orientacion-2026-12-06.md) (no se repiten aquí). Este informe clasifica el impacto y deja lo que hay que aplicar en modo admin.

## Resumen del cambio
- Los colonos tienen sexo (mujer u hombre) y orientación (heterosexual, homosexual, bisexual), sorteados al nacer por clave, guardados en la ficha. Solo gesta la mujer; `puede_gestar` y `prob_gestante` desaparecen.
- Parejas de cualquier tipo compatible por orientación; solo concibe la de mujer y hombre, y la edad de **los dos** cuenta (`fertilidad_hombre_por_edad`, nueva).
- Nombres en tres listas (mujer, hombre, neutra); heterosexual, la de su sexo; homosexual y bisexual, la neutra.
- Los textos concuerdan por el sexo del colono (ADR-0027). El panel muestra el sexo, no la orientación.

## Revisados
Denominador (Grep sobre `docs/`, `production/`, `data/`, `src/` y `tests/`, hecho en la propuesta): especificaciones 4 afectadas de 36; pruebas 3; ADR 5 revisados (1 aprobado con nota, 1 sin cambio, 2 borradores ya actualizados, 1 sin relación); requisitos TR 1; `data/`, `src/` y `tests/`: 0 (ciclo de vida no tiene código ni datos); historias: 7 enlazan la especificación, ninguna cambia de alcance.

### 🔴 Probablemente obsoleto (cambia lo que decidían)
| Documento | Qué suponía | Acción |
|---|---|---|
| `colonos/ciclo-de-vida/especificacion.md` | «Sin sexo ni género en las reglas», `puede_gestar` con `prob_gestante` (reglas 1, 12, 13, 15, 16, 17, 24, 25; F5 y F6; casos 10, 16, 19; parámetros; preguntas 5, 11 y 19) | Aplicar la propuesta en modo admin (secciones del documento) |
| `colonos/ciclo-de-vida/pruebas.md` | CA-01, 02, 21–30, 32, 55, 57, 59, 63, 67 y 82 con gestante | Reescribir; retirar CA-82; añadir CA-84 a CA-94 |
| `partida/inicio-y-fin/especificacion.md` | Regla 8: «la marca `puede_gestar` la sortea ciclo de vida con `prob_gestante`»; caso 6: ≈ 1/4096 fundadores sin gestante; parámetros de otros sistemas | Sustituir por sexo y orientación; cifra del caso 6 ≈ 1/1140 (pesos 90/5/5) |
| `partida/inicio-y-fin/pruebas.md` | CA-23 con doce fundadores sin `puede_gestar` | Doce fundadores del mismo sexo |

### ⚠️ Revisar
| Documento | Motivo | Acción |
|---|---|---|
| `interfaz/capas-de-informacion/panel-del-colono.md` (regla 6, caso 20, dependencias) y `pruebas-panel-del-colono.md` (CP-12) | El panel muestra el sexo (S5) | Añadir el sexo a Identidad y un criterio nuevo |
| `docs/20-arquitectura/requisitos-tecnicos.md`, TR-ciclo-001 | Enunciado «muerte, pareja, concepción, nombre y especie» | Añadir sexo y orientación (la principal; sigue resuelto) |
| `adr-0005-azar-determinista.md` (aprobado) | Propósitos `gestante`/`nombre`, `prob_gestante`, «lo derivable no se guarda» | Nota posterior: entran `sexo` y `orientacion`; sexo, orientación y nombre se guardan (S4) |
| `docs/20-arquitectura/glosario-de-identificadores.md` | Términos nuevos | Añadir sexo, mujer, hombre, orientación y los parámetros (la principal, tras la aprobación) |
| Épica de ciclo de vida | Sin crear | Nace con el cambio |
| Historias con texto sobre colonos | Dependen de la especificación nueva | Quedan bloqueadas hasta aplicar el cambio |

### ✅ Sigue valiendo
`atributos-y-habilidades`, `necesidades`, `ocio`, `trabajo`, `interfaz/avisos` (el texto concuerda por sexo, el catálogo no cambia), ADR-0012, `descripcion-del-juego.md` (no nombra sexo ni orientación: lo decide el usuario) y las historias de azar, entidades y estado de la partida que enlazan la especificación (se reaprueba, el alcance no cambia). ADR-0026 y ADR-0027 son borradores y ya recogen el cambio.

## Consecuencias que el usuario ha aceptado (a recordar en la aplicación)
- Un nombre de la lista neutra revela que el colono no es heterosexual.
- Un colono puede quedarse sin pareja toda la vida; una pareja del mismo sexo no tiene hijos.
- La probabilidad de arranque sin ninguna pareja con hijos pasa de 1/4096 a ≈ 1/1140 (la edad del hombre casi no la cambia). La natalidad media es parecida pero varía más: **CA-55 y CA-57 y el soak se repiten** y la calibración se reescribe con sus cifras.
- Una pareja con un hombre de más de 50 años concibe cada vez menos y deja de hacerlo a los 65 con los valores propuestos (pregunta 12).

## Preguntas que siguen abiertas (dos, con la recomendada aplicada)
11. Condición 4 de la regla 15: ninguno de los dos sorteado para morir ese día / solo la mujer.
12. Valores de `fertilidad_hombre_por_edad`: 16→0; 18→1; 50→1; 65→0 / la misma tabla que la mujer / otros.

## Resolución (fase 5)
- **Especificaciones aprobadas y ADR-0005: opción A.** El cambio queda redactado en la propuesta, listo para aplicar en una sesión admin (`ciclo-de-vida`, `inicio-y-fin`, `panel-del-colono`, sus pruebas y la nota de ADR-0005). No se aplica sin la aprobación del usuario.
- **`data/`:** no hay nada que cambiar hoy; los valores y las listas de nombres llegan con la primera historia de datos de ciclo de vida.
- **Historias:** las que citan `puede_gestar` o los nombres de colono se marcan para `/story-readiness` al aplicar.
- **Tests:** los casos a reescribir están en la propuesta, sección «Criterios de aceptación y casos de prueba».
- **Revisión técnica:** no se lanzó `technical-director` (sin subagentes por defecto, ahorro de tokens); el único ADR aprobado afectado es ADR-0005 y solo con nota posterior.
