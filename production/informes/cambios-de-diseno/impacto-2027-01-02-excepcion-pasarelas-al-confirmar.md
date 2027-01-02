# Impacto: excepción de las pasarelas al comparar el coste (regla 4)

> 2027-01-02. Origen: `interfaz/herramientas-de-trazado`, regla 4 (revalidación). Decisión del usuario, 2027-01-02 (aceptada en la revisión de caminos 046). Aplicado en modo admin con su OK.

## Cambio
Se añade la excepción tras «el coste necesario (trabajo y material)»: el trabajo de tierra de las celdas a las que pueden llegar los dos extremos de una pasarela se muestra, pero no cuenta al comparar.

## Afectados
| Documento | Estado |
|---|---|
| `herramientas-de-trazado/especificacion.md`, regla 4 | Aplicado |
| `herramientas-de-trazado/pruebas.md`, CA-15 (b) | Aplicado |
| ADR-0016 («Confirmar» y «La huella») | Sigue valiendo: dice «coste necesario» y remite a la regla 4; no se toca |
| Código y tests | Ya lo cumplen (caminos 046, integrada) |
| `data/` | Sin cambios |

Ligado: la tierra compartida se cobra dos veces; se corrige cuando haya colonos (`production/epics/pasarelas.md`, fila PA5).
